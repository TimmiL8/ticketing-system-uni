using TicketingSystem.Domain.Enums;

namespace TicketingSystem.Services.Contracts;

/// <summary>
/// Модель часткового оновлення (тіло PATCH /api/events/{id}/status).
/// Передається бажаний стан; допустимі значення перевіряє SetEventStatusRequestValidator.
/// </summary>
public sealed class SetEventStatusRequest
{
    /// <summary>Бажаний стан: OnSale, Cancelled або Completed.</summary>
    /// <example>Cancelled</example>
    public EventStatus? Status { get; init; }
}
