using TicketingSystem.Domain.Entities;
using TicketingSystem.Domain.Enums;
using TicketingSystem.Domain.Interfaces;
using TicketingSystem.Domain.ReadModels;
using TicketingSystem.Services.DTOs;
using TicketingSystem.Services.Exceptions;
using TicketingSystem.Services.Interfaces;

namespace TicketingSystem.Services.Services;

/// <summary>
/// Бізнес-логіка системи продажу квитків. Працює зі сховищем лише через репозиторії,
/// а клієнтам повертає DTO. Поточний час отримує з TimeProvider, щоб правила можна було перевірити.
/// </summary>
public class EventService : IEventService
{
    /// <summary>Мінімальний інтервал між заходами на одному майданчику.</summary>
    public static readonly TimeSpan VenueGap = TimeSpan.FromHours(3);

    /// <summary>Продаж відкривається одразу, якщо до заходу менше ніж стільки днів.</summary>
    public const int AutoOpenSalesDays = 180;

    /// <summary>За скільки до початку закривається продаж.</summary>
    public static readonly TimeSpan SalesCloseBefore = TimeSpan.FromHours(1);

    private readonly IEventRepository _events;
    private readonly IVenueRepository _venues;
    private readonly TimeProvider _clock;

    public EventService(IEventRepository events, IVenueRepository venues, TimeProvider clock)
    {
        _events = events;
        _venues = venues;
        _clock = clock;
    }

    private DateTime Now => _clock.GetLocalNow().DateTime;

    public async Task<List<EventResponseDto>> SearchEventsAsync(string? query) =>
        (await _events.GetSummariesAsync(query)).Select(MapToDto).ToList();   // збігів немає – порожній список

    public async Task<EventResponseDto?> GetEventDetailsAsync(Guid id)
    {
        var summary = await _events.GetSummaryAsync(id);
        return summary is null ? null : MapToDto(summary);
    }

    public async Task<List<TicketResponseDto>?> GetTicketsAsync(Guid eventId)
    {
        var ev = await _events.GetByIdAsync(eventId);
        return ev?.Tickets.Select(MapToDto).ToList();
    }

    public async Task<EventResponseDto> CreateEventAsync(CreateEventDto dto)
    {
        Validate(dto);
        var venue = await GetVenueAsync(dto.VenueId, dto.Capacity);

        // Правило 1: на одному майданчику між заходами має бути щонайменше 3 години
        await EnsureVenueFreeAsync(venue.Id, dto.StartsAt!.Value);

        var ev = new Event(dto.Title, venue, dto.Category, dto.StartsAt!.Value, dto.Capacity, dto.BasePrice);

        // Правило 2: продаж відкривається автоматично, якщо до заходу менше 180 днів
        if ((ev.StartsAt - Now).TotalDays < AutoOpenSalesDays)
            ev.OpenSales();

        await _events.AddAsync(ev);
        return MapToDto(ev);
    }

    public async Task<EventResponseDto?> UpdateEventAsync(Guid id, UpdateEventDto dto)
    {
        var ev = await _events.GetByIdAsync(id);
        if (ev is null) return null;

        var venue = await GetVenueAsync(dto.VenueId, ev.Capacity);
        // Правило 1 діє і при зміні: майданчик не має бути зайнятий іншим заходом
        await EnsureVenueFreeAsync(venue.Id, dto.StartsAt, exceptId: id);

        try { ev.UpdateDetails(dto.Title, venue, dto.Category, dto.StartsAt, dto.BasePrice); }
        catch (InvalidOperationException ex) { throw new BusinessRuleException(ex.Message, ex); }

        await _events.UpdateAsync(ev);
        return MapToDto(ev);
    }

    public async Task<bool> SetEventStatusAsync(Guid id, EventStatus target)
    {
        var ev = await _events.GetByIdAsync(id);
        if (ev is null) return false;
        if (ev.CurrentStatus == target) return true;   // бажаний стан уже встановлено

        try
        {
            switch (target)
            {
                case EventStatus.OnSale: ev.OpenSales(); break;
                case EventStatus.Cancelled: ev.Cancel(); break;
                case EventStatus.Completed: ev.Complete(); break;
                default:
                    throw new BusinessRuleException(
                        $"Стан {target} встановлюється системою автоматично і не може бути заданий вручну.");
            }
        }
        catch (InvalidOperationException ex) { throw new BusinessRuleException(ex.Message, ex); }

        await _events.UpdateAsync(ev);
        return true;
    }

    public async Task<bool> DeleteEventAsync(Guid id)
    {
        var ev = await _events.GetSummaryAsync(id);
        if (ev is null) return false;

        // Правило 5: не можна видалити захід, на який продано квитки, поки його не скасовано
        if (ev.TicketsSold > 0 && ev.Status is not (EventStatus.Cancelled or EventStatus.Completed))
            throw new BusinessRuleException(
                $"На захід продано квитків: {ev.TicketsSold}. Спочатку скасуйте його (PATCH .../status), щоб повернути кошти.");

        return await _events.DeleteAsync(id);
    }

    public async Task<TicketResponseDto> SellTicketAsync(Guid eventId, PurchaseTicketDto dto)
    {
        Validate(dto);
        var ev = await _events.GetByIdAsync(eventId) ?? throw new EventNotFoundException(eventId);

        // Правило 3: продаж закривається за годину до початку заходу
        if (Now > ev.StartsAt - SalesCloseBefore)
            throw new BusinessRuleException(
                $"Продаж закрито: до початку заходу менше {SalesCloseBefore.TotalMinutes:0} хв.");

        Ticket ticket;
        try { ticket = ev.SellTicket(dto.SeatNumber, dto.Email); }
        catch (InvalidOperationException ex) { throw new BusinessRuleException(ex.Message, ex); }

        await _events.UpdateAsync(ev);
        return MapToDto(ticket);
    }

    /// <summary>Майданчик має існувати і вміщувати потрібну кількість місць.</summary>
    private async Task<Venue> GetVenueAsync(int venueId, int capacity)
    {
        var venue = await _venues.GetByIdAsync(venueId)
                    ?? throw new ValidationFailedException("VenueId", $"Майданчика з Id {venueId} не існує.");
        if (capacity > venue.Seats)
            throw new ValidationFailedException("Capacity",
                $"Майданчик «{venue.Name}» вміщує лише {venue.Seats} місць.");
        return venue;
    }

    /// <summary>Перевірка виконується одним SQL-запитом за індексом (VenueId, StartsAt).</summary>
    private async Task EnsureVenueFreeAsync(int venueId, DateTime startsAt, Guid? exceptId = null)
    {
        var conflict = await _events.FindVenueConflictAsync(venueId, startsAt - VenueGap, startsAt + VenueGap, exceptId);
        if (conflict is not null)
            throw new BusinessRuleException(
                $"Майданчик «{conflict.VenueName}» зайнятий: «{conflict.Title}» о {conflict.StartsAt:dd.MM.yyyy HH:mm}. " +
                $"Між заходами має бути щонайменше {VenueGap.TotalHours:0} год.");
    }

    private static void Validate(object dto)
    {
        var errors = DtoValidator.Validate(dto);
        if (errors.Count > 0)
            throw new ValidationFailedException(errors
                .GroupBy(e => e.MemberNames.FirstOrDefault() ?? "")
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage ?? "").ToArray()));
    }

    // ---------- Мапінг на DTO зібрано в одному місці ----------

    private static EventResponseDto MapToDto(Event ev) => new()
    {
        Id = ev.Id,
        Title = ev.Title,
        Category = ev.Category,
        VenueId = ev.VenueId,
        Venue = ev.Venue.DisplayName,
        StartsAt = ev.StartsAt,
        Status = ev.CurrentStatus,
        Capacity = ev.Capacity,
        LastUpdated = ev.LastUpdated,
        TicketsSold = ev.TicketsSold,
        TicketsLeft = ev.TicketsLeft
    };

    private static EventResponseDto MapToDto(EventSummary s) => new()
    {
        Id = s.Id,
        Title = s.Title,
        Category = s.Category,
        VenueId = s.VenueId,
        Venue = $"{s.VenueName}, {s.VenueCity}",
        StartsAt = s.StartsAt,
        Status = s.Status,
        Capacity = s.Capacity,
        LastUpdated = s.LastUpdated,
        TicketsSold = s.TicketsSold,
        TicketsLeft = s.TicketsLeft
    };

    private static TicketResponseDto MapToDto(Ticket t) => new()
    {
        EventId = t.EventId,
        SeatNumber = t.SeatNumber,
        Price = t.Price,
        Status = t.Status,
        IssuedAt = t.IssuedAt
    };
}
