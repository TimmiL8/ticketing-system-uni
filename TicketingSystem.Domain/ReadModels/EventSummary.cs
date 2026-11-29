using TicketingSystem.Domain.Enums;

namespace TicketingSystem.Domain.ReadModels;

/// <summary>
/// Короткі дані про захід для списків. Формуються одним SQL-запитом (проєкцією),
/// без завантаження всіх квитків у пам'ять.
/// </summary>
public sealed record EventSummary(
    Guid Id,
    string Title,
    EventCategory Category,
    int VenueId,
    string VenueName,
    string VenueCity,
    DateTime StartsAt,
    EventStatus Status,
    int Capacity,
    DateTime LastUpdated,
    int TicketsSold,
    int TicketsLeft);
