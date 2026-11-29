using TicketingSystem.Domain.Enums;

namespace TicketingSystem.Services.Contracts;

/// <summary>
/// Модель запиту на створення заходу (тіло POST /api/events).
/// Правила перевірки винесено в окремий клас CreateEventRequestValidator.
/// </summary>
public sealed class CreateEventRequest
{
    /// <summary>Назва заходу (5–150 символів).</summary>
    /// <example>Kalush Orchestra. Тур 2027</example>
    public string Title { get; init; } = string.Empty;

    /// <summary>Ідентифікатор майданчика (GET /api/venues).</summary>
    /// <example>1</example>
    public int VenueId { get; init; }

    /// <summary>Тип заходу.</summary>
    public EventCategory Category { get; init; } = EventCategory.Concert;

    /// <summary>Дата й час початку: у майбутньому, не далі ніж через 2 роки.</summary>
    /// <example>2027-03-15T19:30:00</example>
    public DateTime? StartsAt { get; init; }

    /// <summary>Кількість місць (1–100000).</summary>
    /// <example>30</example>
    public int Capacity { get; init; }

    /// <summary>Базова ціна квитка, грн (0–100000).</summary>
    /// <example>900</example>
    public decimal BasePrice { get; init; }
}
