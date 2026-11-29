namespace TicketingSystem.Domain.Entities;

/// <summary>
/// Майданчик (місце проведення заходів). Винесений в окрему таблицю, щоб назва й місто
/// зберігалися один раз, а заходи посилалися на майданчик за ключем VenueId.
/// </summary>
public class Venue
{
    private readonly List<Event> _events = new();

    /// <summary>Первинний ключ; значення генерує база даних (AUTOINCREMENT).</summary>
    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;

    /// <summary>Місткість майданчика: жоден захід не може мати більше місць.</summary>
    public int Seats { get; private set; }

    /// <summary>Час створення запису в UTC.</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Заходи на майданчику (лише для читання ззовні).</summary>
    public IReadOnlyCollection<Event> Events => _events;

    public string DisplayName => $"{Name}, {City}";

    public Venue(string name, string city, int seats)
    {
        Apply(name, city, seats);
        CreatedAt = DateTime.UtcNow;
    }

    private Venue() { }

    public void Update(string name, string city, int seats) => Apply(name, city, seats);

    private void Apply(string name, string city, int seats)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Назва майданчика не може бути порожньою.", nameof(name));
        if (string.IsNullOrWhiteSpace(city))
            throw new ArgumentException("Місто не може бути порожнім.", nameof(city));
        if (seats <= 0)
            throw new ArgumentOutOfRangeException(nameof(seats), "Місткість має бути додатною.");
        Name = name.Trim();
        City = city.Trim();
        Seats = seats;
    }
}
