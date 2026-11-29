using TicketingSystem.Domain.Enums;

namespace TicketingSystem.Services.DTOs;

/// <summary>Дані для повного оновлення заходу, які контролер передає сервісу.</summary>
public sealed class UpdateEventDto
{
    public string Title { get; init; } = string.Empty;
    public int VenueId { get; init; }
    public EventCategory Category { get; init; }
    public DateTime StartsAt { get; init; }
    public decimal BasePrice { get; init; }
}
