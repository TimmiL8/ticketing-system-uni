using TicketingSystem.Domain.Entities;
using TicketingSystem.Domain.ReadModels;

namespace TicketingSystem.Domain.Interfaces;

/// <summary>
/// Контракт сховища заходів. Описує, ЩО потрібно системі,
/// але не визначає, ДЕ і ЯК дані зберігаються.
/// </summary>
public interface IEventRepository
{
    /// <summary>Усі заходи разом із майданчиком і квитками (лише для читання).</summary>
    Task<IReadOnlyList<Event>> GetAllAsync();

    /// <summary>Список заходів з кількістю квитків; search – частина назви без урахування регістру.</summary>
    Task<IReadOnlyList<EventSummary>> GetSummariesAsync(string? search);

    Task<EventSummary?> GetSummaryAsync(Guid id);

    /// <summary>Захід для зміни: відстежується контекстом разом з майданчиком і квитками.</summary>
    Task<Event?> GetByIdAsync(Guid id);

    /// <summary>Захід на тому самому майданчику в інтервалі (from; to), крім скасованих і exceptId.</summary>
    Task<EventSummary?> FindVenueConflictAsync(int venueId, DateTime from, DateTime to, Guid? exceptId);

    Task AddAsync(Event ev);

    Task UpdateAsync(Event ev);

    /// <summary>Видаляє захід (квитки – каскадно). false, якщо заходу немає.</summary>
    Task<bool> DeleteAsync(Guid id);
}
