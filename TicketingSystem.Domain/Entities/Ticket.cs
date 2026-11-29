using TicketingSystem.Domain.Enums;

namespace TicketingSystem.Domain.Entities;

/// <summary>
/// Квиток на одне місце. Створюється та змінюється лише через методи заходу,
/// тому конструктор і методи зміни стану мають модифікатор internal.
/// </summary>
public class Ticket
{
    public long Id { get; private set; }
    public Guid EventId { get; private set; }
    public string SeatNumber { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public TicketStatus Status { get; private set; } = TicketStatus.Available;
    public DateTime IssuedAt { get; private set; }
    public string? HolderEmail { get; private set; }

    internal Ticket(long id, Guid eventId, string seatNumber, decimal price, DateTime issuedAt)
    {
        Id = id;
        EventId = eventId;
        SeatNumber = seatNumber;
        Price = price;
        IssuedAt = issuedAt;
    }

    internal void MarkSold(string email, DateTime when)
    {
        Status = TicketStatus.Sold;
        HolderEmail = email;
        IssuedAt = when;
    }

    internal void ChangePrice(decimal price) => Price = price;

    internal void Refund()
    {
        if (Status == TicketStatus.Sold)
            Status = TicketStatus.Refunded;
    }
}
