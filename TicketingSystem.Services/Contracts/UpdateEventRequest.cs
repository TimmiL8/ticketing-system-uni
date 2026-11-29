using TicketingSystem.Domain.Enums;

namespace TicketingSystem.Services.Contracts;

/// <summary>
/// Модель повного оновлення заходу (тіло PUT /api/events/{id}).
/// Правила перевірки – у UpdateEventRequestValidator.
/// </summary>
public sealed class UpdateEventRequest
{
    /// <summary>Нова назва заходу.</summary>
    public string Title { get; init; } = string.Empty;

    /// <summary>Ідентифікатор майданчика.</summary>
    public int VenueId { get; init; }

    /// <summary>Тип заходу.</summary>
    public EventCategory? Category { get; init; }

    /// <summary>Дата й час початку.</summary>
    public DateTime? StartsAt { get; init; }

    /// <summary>Нова ціна вільних квитків, грн.</summary>
    public decimal BasePrice { get; init; }
}
