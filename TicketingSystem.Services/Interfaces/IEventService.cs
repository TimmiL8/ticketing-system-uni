using TicketingSystem.Domain.Enums;
using TicketingSystem.Services.DTOs;

namespace TicketingSystem.Services.Interfaces;

/// <summary>
/// Операції сервісного шару із заходами. Повертає лише DTO – доменні сутності назовні не виходять.
/// </summary>
public interface IEventService
{
    /// <summary>Пошук за назвою без урахування регістру; порожній запит повертає всі заходи.</summary>
    Task<List<EventResponseDto>> SearchEventsAsync(string? query);

    /// <summary>Деталі заходу або null, якщо його не знайдено.</summary>
    Task<EventResponseDto?> GetEventDetailsAsync(Guid id);

    /// <summary>Квитки заходу або null, якщо захід не знайдено.</summary>
    Task<List<TicketResponseDto>?> GetTicketsAsync(Guid eventId);

    Task<EventResponseDto> CreateEventAsync(CreateEventDto dto);

    /// <summary>Повне оновлення редагованих полів. null, якщо захід не знайдено.</summary>
    Task<EventResponseDto?> UpdateEventAsync(Guid id, UpdateEventDto dto);

    /// <summary>Переводить захід у бажаний стан. false, якщо захід не знайдено.</summary>
    Task<bool> SetEventStatusAsync(Guid id, EventStatus target);

    /// <summary>Видаляє захід. false, якщо захід не знайдено.</summary>
    Task<bool> DeleteEventAsync(Guid id);

    Task<TicketResponseDto> SellTicketAsync(Guid eventId, PurchaseTicketDto dto);
}
