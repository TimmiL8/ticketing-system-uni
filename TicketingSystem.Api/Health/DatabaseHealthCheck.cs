using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using TicketingSystem.Infrastructure.Data;

namespace TicketingSystem.Api.Health;

/// <summary>
/// Перевірка готовності: чи доступна база даних і чи застосовано всі міграції.
/// Опис результату не містить рядка підключення чи тексту винятку.
/// </summary>
public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly TicketingDbContext _db;
    private readonly ILogger<DatabaseHealthCheck> _logger;

    public DatabaseHealthCheck(TicketingDbContext db, ILogger<DatabaseHealthCheck> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            if (!await _db.Database.CanConnectAsync(ct))
            {
                _logger.LogWarning("Перевірка готовності: база даних недоступна");
                return HealthCheckResult.Unhealthy("База даних недоступна.");
            }

            var pending = (await _db.Database.GetPendingMigrationsAsync(ct)).Count();
            if (pending > 0)
                return HealthCheckResult.Unhealthy($"Не застосовано міграцій: {pending}.");

            return HealthCheckResult.Healthy("База даних доступна, схема актуальна.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Перевірка готовності: помилка звернення до бази даних");
            return HealthCheckResult.Unhealthy("Помилка звернення до бази даних.");
        }
    }
}
