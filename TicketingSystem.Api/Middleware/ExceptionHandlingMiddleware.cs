using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TicketingSystem.Services.Exceptions;

namespace TicketingSystem.Api.Middleware;

/// <summary>
/// Централізована обробка винятків. Очікувані винятки сервісного шару
/// перетворюються на 404 / 400 / 409, порушення обмежень бази даних – на 409,
/// а будь-який непередбачений виняток – на 500.
/// Клієнт отримує Problem Details без технічних подробиць,
/// а повний виняток зі стеком записується до журналу сервера.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                _logger.LogError(exception, "Виняток після початку відповіді на {Method} {Path}",
                    context.Request.Method, context.Request.Path);
                throw;
            }

            var problem = Map(exception, context);
            context.Response.Clear();
            context.Response.StatusCode = problem.Status!.Value;
            problem.Instance = context.Request.Path;
            problem.Extensions["traceId"] = context.TraceIdentifier;
            await context.Response.WriteAsJsonAsync(problem, problem.GetType(),
                options: null, contentType: "application/problem+json");
        }
    }

    /// <summary>Зрозумілий клієнту опис порушеного обмеження без SQL і назв таблиць (коди SQLSTATE класу 23).</summary>
    private static string DescribeConstraint(PostgresException pg) => pg.SqlState switch
    {
        PostgresErrorCodes.ForeignKeyViolation => "Запис пов'язаний з іншими даними (обмеження зовнішнього ключа).",
        PostgresErrorCodes.UniqueViolation => "Запис з такими унікальними значеннями вже існує.",
        PostgresErrorCodes.CheckViolation => "Значення не відповідає обмеженням бази даних.",
        PostgresErrorCodes.NotNullViolation => "Не заповнено обов'язкове поле.",
        _ => "Зміни суперечать обмеженням бази даних."
    };

    private ProblemDetails Map(Exception exception, HttpContext context)
    {
        switch (exception)
        {
            case ResourceNotFoundException notFound:
                _logger.LogWarning("{Message} ({Method} {Path})",
                    notFound.Message, context.Request.Method, context.Request.Path);
                return new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Ресурс не знайдено.",
                    Detail = notFound.Message
                };

            case ValidationFailedException validation:
                _logger.LogWarning("Дані не пройшли перевірку в сервісному шарі: {Fields}",
                    string.Join(", ", validation.Errors.Keys));
                return new ValidationProblemDetails(validation.Errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Запит не пройшов перевірку."
                };

            case BusinessRuleException rule:
                _logger.LogWarning("Порушено бізнес-правило: {Rule} ({Method} {Path})",
                    rule.Message, context.Request.Method, context.Request.Path);
                return new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Операція суперечить поточному стану ресурсу.",
                    Detail = rule.Message
                };

            // SQLSTATE 23xxx: база даних відхилила зміни, які порушують її обмеження
            case DbUpdateException { InnerException: PostgresException pg } when pg.SqlState.StartsWith("23"):
                _logger.LogWarning("База даних відхилила зміни ({Method} {Path}): {SqlState} {Constraint} {DbMessage}",
                    context.Request.Method, context.Request.Path, pg.SqlState, pg.ConstraintName, pg.MessageText);
                return new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Порушено обмеження цілісності даних.",
                    Detail = DescribeConstraint(pg)
                };

            default:
                _logger.LogError(exception, "Необроблений виняток під час обробки запиту {Method} {Path}, traceId {TraceId}",
                    context.Request.Method, context.Request.Path, context.TraceIdentifier);
                return new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Сталася внутрішня помилка сервера.",
                    Detail = "Не вдалося обробити запит. Спробуйте пізніше або зверніться до підтримки, вказавши traceId."
                };
        }
    }
}
