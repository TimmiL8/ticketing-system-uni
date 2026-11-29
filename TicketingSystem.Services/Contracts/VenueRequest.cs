namespace TicketingSystem.Services.Contracts;

/// <summary>
/// Дані майданчика (тіло POST /api/venues і PUT /api/venues/{id}).
/// Правила перевірки – у VenueRequestValidator.
/// </summary>
public sealed class VenueRequest
{
    /// <summary>Назва майданчика (2–150 символів).</summary>
    /// <example>Палац «Україна»</example>
    public string Name { get; init; } = string.Empty;

    /// <summary>Місто (2–100 символів).</summary>
    /// <example>Київ</example>
    public string City { get; init; } = string.Empty;

    /// <summary>Місткість майданчика (1–100000).</summary>
    /// <example>3700</example>
    public int Seats { get; init; }
}
