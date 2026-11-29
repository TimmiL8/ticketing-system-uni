using System.Text.Json.Serialization;
using TicketingSystem.Domain.Enums;

namespace TicketingSystem.Services.DTOs;

/// <summary>
/// Дані про захід, які система повертає зовнішньому клієнту.
/// </summary>
public class EventResponseDto
{
    [JsonPropertyName("event_id")]
    public Guid Id { get; set; }

    [JsonPropertyName("display_name")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EventCategory Category { get; set; }

    [JsonPropertyName("venue_id")]
    public int VenueId { get; set; }

    [JsonPropertyName("venue")]
    public string Venue { get; set; } = string.Empty;

    [JsonPropertyName("starts_at")]
    public DateTime StartsAt { get; set; }

    [JsonPropertyName("status")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EventStatus Status { get; set; }

    [JsonPropertyName("capacity")]
    public int Capacity { get; set; }

    [JsonPropertyName("last_updated")]
    public DateTime LastUpdated { get; set; }

    [JsonPropertyName("tickets_sold")]
    public int TicketsSold { get; set; }

    [JsonPropertyName("tickets_left")]
    public int TicketsLeft { get; set; }
}
