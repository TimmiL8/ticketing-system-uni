using System.Text.Json.Serialization;

namespace TicketingSystem.Services.DTOs;

/// <summary>Майданчик зі статистикою, яку повертає API.</summary>
public sealed class VenueResponseDto
{
    [JsonPropertyName("venue_id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("city")]
    public string City { get; init; } = string.Empty;

    [JsonPropertyName("seats")]
    public int Seats { get; init; }

    [JsonPropertyName("events_count")]
    public int EventsCount { get; init; }

    [JsonPropertyName("upcoming_events")]
    public int UpcomingEvents { get; init; }

    [JsonPropertyName("tickets_sold")]
    public int TicketsSold { get; init; }

    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; init; }
}
