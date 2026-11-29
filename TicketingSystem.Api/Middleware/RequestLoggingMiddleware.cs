using System.Diagnostics;
using TicketingSystem.Infrastructure.Diagnostics;

namespace TicketingSystem.Api.Middleware;

/// <summary>
/// Структурований журнал HTTP-запитів: метод, шлях, код відповіді, тривалість
/// і кількість SQL-команд, які знадобилися для обробки запиту (ознака проблеми N+1).
/// Тіла запитів, заголовки та рядки запиту не записуються, щоб у журнал
/// не потрапили персональні дані чи ключі доступу.
/// </summary>
public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        using var sql = SqlCommandCounter.Begin();
        var sw = Stopwatch.StartNew();
        await _next(context);
        sw.Stop();

        var path = context.Request.Path;
        var level = path.StartsWithSegments("/health") || path.StartsWithSegments("/swagger")
            ? LogLevel.Debug
            : LogLevel.Information;
        _logger.Log(level, "HTTP {Method} {Path} -> {StatusCode} за {ElapsedMs} мс, SQL-команд: {SqlCommands} ({SqlMs} мс)",
            context.Request.Method, path.Value, context.Response.StatusCode, Math.Round(sw.Elapsed.TotalMilliseconds, 1),
            sql.Commands, Math.Round(sql.TotalMs, 1));
    }
}
