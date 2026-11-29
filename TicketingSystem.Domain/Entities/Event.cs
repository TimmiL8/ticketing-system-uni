using TicketingSystem.Domain.Enums;

namespace TicketingSystem.Domain.Entities;

/// <summary>
/// Захід (аналог GreenhouseDevice). Відображається на таблицю Events. Властивості змінюються лише всередині класу
/// (private set), а стан – тільки через бізнес-операції OpenSales, SellTicket, Cancel, Complete.
/// </summary>
public class Event
{
    private readonly List<Ticket> _tickets = new();

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Title { get; private set; } = string.Empty;
    public int VenueId { get; private set; }
    public Venue Venue { get; private set; } = null!;
    public EventCategory Category { get; private set; }
    public DateTime StartsAt { get; private set; }
    public int Capacity { get; private set; }
    public decimal BasePrice { get; private set; }
    public EventStatus CurrentStatus { get; private set; }
    public DateTime LastUpdated { get; private set; }

    /// <summary>Квитки доступні лише для читання ззовні.</summary>
    public IReadOnlyList<Ticket> Tickets => _tickets;

    public int TicketsSold => _tickets.Count(t => t.Status is TicketStatus.Sold or TicketStatus.Used);
    public int TicketsLeft => _tickets.Count(t => t.Status == TicketStatus.Available);

    public Event(string title, Venue venue, EventCategory category, DateTime startsAt, int capacity, decimal basePrice)
    {
        ArgumentNullException.ThrowIfNull(venue);
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Назва заходу не може бути порожньою.", nameof(title));
        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Кількість місць має бути додатною.");
        if (capacity > venue.Seats)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Кількість місць перевищує місткість майданчика.");
        if (basePrice < 0)
            throw new ArgumentOutOfRangeException(nameof(basePrice), "Ціна не може бути від'ємною.");

        Title = title.Trim();
        Venue = venue;
        VenueId = venue.Id;
        Category = category;
        StartsAt = startsAt;
        Capacity = capacity;
        BasePrice = basePrice;
        CurrentStatus = EventStatus.Draft;   // новий захід завжди є чернеткою
        LastUpdated = DateTime.UtcNow;
    }

    private Event() { }

    /// <summary>Відкриває продаж: створює вільний квиток на кожне місце.</summary>
    public void OpenSales()
    {
        if (CurrentStatus != EventStatus.Draft)
            throw new InvalidOperationException($"Відкрити продаж можна лише для чернетки (поточний стан: {CurrentStatus}).");

        var now = DateTime.UtcNow;
        for (int i = 0; i < Capacity; i++)
            _tickets.Add(new Ticket(i + 1, Id, SeatName(i), BasePrice, now));

        CurrentStatus = EventStatus.OnSale;
        LastUpdated = now;
    }

    /// <summary>Продаж квитка на конкретне місце.</summary>
    public Ticket SellTicket(string seatNumber, string email)
    {
        if (CurrentStatus != EventStatus.OnSale)
            throw new InvalidOperationException($"Продаж квитків на цей захід неможливий (стан: {CurrentStatus}).");

        var ticket = _tickets.FirstOrDefault(t => t.SeatNumber == seatNumber)
                     ?? throw new InvalidOperationException($"Місця {seatNumber} немає в залі.");
        if (ticket.Status != TicketStatus.Available)
            throw new InvalidOperationException($"Місце {seatNumber} уже зайняте.");

        ticket.MarkSold(email, DateTime.UtcNow);
        LastUpdated = ticket.IssuedAt;

        if (_tickets.All(t => t.Status != TicketStatus.Available))
            CurrentStatus = EventStatus.SoldOut;

        return ticket;
    }

    /// <summary>Скасування заходу: кошти за продані квитки повертаються.</summary>
    public void Cancel()
    {
        if (CurrentStatus == EventStatus.Completed)
            throw new InvalidOperationException("Захід уже відбувся, його не можна скасувати.");

        foreach (var t in _tickets)
            t.Refund();
        CurrentStatus = EventStatus.Cancelled;
        LastUpdated = DateTime.UtcNow;
    }

    /// <summary>
    /// Зміна основних даних заходу (повне оновлення редагованих полів).
    /// Кількість місць не змінюється, бо від неї залежать уже створені квитки;
    /// нова ціна застосовується лише до вільних квитків.
    /// </summary>
    public void UpdateDetails(string title, Venue venue, EventCategory category, DateTime startsAt, decimal basePrice)
    {
        ArgumentNullException.ThrowIfNull(venue);
        if (CurrentStatus is EventStatus.Cancelled or EventStatus.Completed)
            throw new InvalidOperationException($"Захід у стані {CurrentStatus} змінювати не можна.");
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Назва заходу не може бути порожньою.", nameof(title));
        if (Capacity > venue.Seats)
            throw new InvalidOperationException(
                $"Захід на {Capacity} місць не вміщується на майданчику «{venue.Name}» ({venue.Seats} місць).");
        if (basePrice < 0)
            throw new ArgumentOutOfRangeException(nameof(basePrice), "Ціна не може бути від'ємною.");

        Title = title.Trim();
        Venue = venue;
        VenueId = venue.Id;
        Category = category;
        StartsAt = startsAt;
        BasePrice = basePrice;
        foreach (var t in _tickets.Where(t => t.Status == TicketStatus.Available))
            t.ChangePrice(basePrice);
        LastUpdated = DateTime.UtcNow;
    }

    /// <summary>Позначення заходу як завершеного.</summary>
    public void Complete()
    {
        if (CurrentStatus == EventStatus.Cancelled)
            throw new InvalidOperationException("Скасований захід не може бути завершеним.");
        CurrentStatus = EventStatus.Completed;
        LastUpdated = DateTime.UtcNow;
    }

    private static string SeatName(int index)
    {
        int row = index / 10, seat = index % 10 + 1;
        string rowName = row < 26 ? ((char)('A' + row)).ToString() : $"R{row + 1}";
        return $"{rowName}-{seat}";
    }
}
