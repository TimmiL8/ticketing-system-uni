namespace TicketingSystem.Infrastructure.Diagnostics;

/// <summary>
/// Лічильник SQL-команд у межах однієї операції (HTTP-запиту чи сценарію).
/// Значення передається через AsyncLocal, тому кожен запит рахує лише свої команди.
/// Дозволяє помітити проблему N+1, коли одна операція виконує десятки запитів.
/// </summary>
public static class SqlCommandCounter
{
    private static readonly AsyncLocal<Scope?> Current = new();

    public sealed class Scope : IDisposable
    {
        private readonly Scope? _previous;
        private long _ticks;
        private int _commands;

        internal Scope(Scope? previous) => _previous = previous;

        public int Commands => _commands;
        public double TotalMs => TimeSpan.FromTicks(Interlocked.Read(ref _ticks)).TotalMilliseconds;

        internal void Add(TimeSpan duration)
        {
            Interlocked.Increment(ref _commands);
            Interlocked.Add(ref _ticks, duration.Ticks);
        }

        public void Dispose() => Current.Value = _previous;
    }

    public static Scope Begin()
    {
        var scope = new Scope(Current.Value);
        Current.Value = scope;
        return scope;
    }

    internal static void Add(TimeSpan duration) => Current.Value?.Add(duration);
}
