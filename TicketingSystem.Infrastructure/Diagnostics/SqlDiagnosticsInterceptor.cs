using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;

namespace TicketingSystem.Infrastructure.Diagnostics;

/// <summary>
/// Перехоплювач команд EF Core для аналізу продуктивності: рахує виконані SQL-команди
/// і записує попередження про запити, довші за поріг (Database:SlowQueryThresholdMs).
/// </summary>
public sealed class SqlDiagnosticsInterceptor : DbCommandInterceptor
{
    private readonly ILogger<SqlDiagnosticsInterceptor> _logger;
    private readonly TimeSpan _threshold;

    public SqlDiagnosticsInterceptor(ILogger<SqlDiagnosticsInterceptor> logger, TimeSpan threshold)
    {
        _logger = logger;
        _threshold = threshold;
    }

    public override DbDataReader ReaderExecuted(DbCommand command, CommandExecutedEventData eventData, DbDataReader result)
    {
        Track(command, eventData);
        return result;
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
        DbDataReader result, CancellationToken cancellationToken = default)
    {
        Track(command, eventData);
        return ValueTask.FromResult(result);
    }

    public override int NonQueryExecuted(DbCommand command, CommandExecutedEventData eventData, int result)
    {
        Track(command, eventData);
        return result;
    }

    public override ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
        int result, CancellationToken cancellationToken = default)
    {
        Track(command, eventData);
        return ValueTask.FromResult(result);
    }

    public override object? ScalarExecuted(DbCommand command, CommandExecutedEventData eventData, object? result)
    {
        Track(command, eventData);
        return result;
    }

    public override ValueTask<object?> ScalarExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
        object? result, CancellationToken cancellationToken = default)
    {
        Track(command, eventData);
        return ValueTask.FromResult(result);
    }

    private void Track(DbCommand command, CommandExecutedEventData eventData)
    {
        SqlCommandCounter.Add(eventData.Duration);
        if (eventData.Duration >= _threshold)
        {
            // Значення параметрів не записуються: лише текст команди з іменами параметрів
            _logger.LogWarning("Повільний SQL-запит: {ElapsedMs} мс (поріг {ThresholdMs} мс)\n{Sql}",
                Math.Round(eventData.Duration.TotalMilliseconds, 1), _threshold.TotalMilliseconds, command.CommandText);
        }
    }
}
