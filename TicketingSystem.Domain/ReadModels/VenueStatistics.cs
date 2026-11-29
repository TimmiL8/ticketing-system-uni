namespace TicketingSystem.Domain.ReadModels;

/// <summary>Майданчик разом зі статистикою, порахованою в базі даних (COUNT у підзапитах).</summary>
public sealed record VenueStatistics(
    int Id,
    string Name,
    string City,
    int Seats,
    DateTime CreatedAt,
    int EventsCount,
    int UpcomingEvents,
    int TicketsSold);
