using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace TicketingSystem.Api.Security;

/// <summary>
/// Захист адміністративних операцій (зміна стану, видалення) ключем у заголовку X-Api-Key.
/// Значення ключа береться з конфігурації Security:AdminApiKey і НЕ зберігається в коді:
/// локально – у user-secrets, у контейнері та хмарі – у змінних середовища / секретах платформи.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class AdminKeyAttribute : Attribute, IAsyncAuthorizationFilter
{
    public const string HeaderName = "X-Api-Key";

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var services = context.HttpContext.RequestServices;
        var expected = services.GetRequiredService<IConfiguration>()["Security:AdminApiKey"];
        var logger = services.GetRequiredService<ILogger<AdminKeyAttribute>>();

        if (string.IsNullOrWhiteSpace(expected))
        {
            logger.LogError("Ключ адміністратора Security:AdminApiKey не налаштовано – адміністративні операції заблоковано");
            context.Result = Problem(context, StatusCodes.Status503ServiceUnavailable,
                "Адміністративні операції тимчасово недоступні.");
            return Task.CompletedTask;
        }

        var provided = context.HttpContext.Request.Headers[HeaderName].ToString();
        bool ok = provided.Length > 0 && CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(provided), Encoding.UTF8.GetBytes(expected));
        if (!ok)
        {
            logger.LogWarning("Відхилено адміністративний запит {Method} {Path}: відсутній або невірний ключ",
                context.HttpContext.Request.Method, context.HttpContext.Request.Path);
            context.Result = Problem(context, StatusCodes.Status401Unauthorized,
                $"Потрібен коректний ключ у заголовку {HeaderName}.");
        }
        return Task.CompletedTask;
    }

    private static ObjectResult Problem(AuthorizationFilterContext context, int status, string title) =>
        new(new ProblemDetails
        {
            Status = status,
            Title = title,
            Instance = context.HttpContext.Request.Path,
            Extensions = { ["traceId"] = context.HttpContext.TraceIdentifier }
        })
        {
            StatusCode = status,
            ContentTypes = { "application/problem+json" }
        };
}
