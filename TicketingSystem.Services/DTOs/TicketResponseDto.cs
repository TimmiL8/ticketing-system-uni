using System.Text.Json.Serialization;
using TicketingSystem.Domain.Enums;

namespace TicketingSystem.Services.DTOs;

/// <summary>
/// Дані про квиток, які отримує покупець. Внутрішній long Id не віддається.
/// </summary>
public class TicketResponseDto
{
    [JsonPropertyName("event_id")]
    public Guid EventId { get; set; }

    [JsonPropertyName("seat")]
    public string SeatNumber { get; set; } = string.Empty;

    [JsonPropertyName("price_uah")]
    public decimal Price { get; set; }

    [JsonPropertyName("status")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public TicketStatus Status { get; set; }

    [JsonPropertyName("issued_at")]
    public DateTime IssuedAt { get; set; }
}
