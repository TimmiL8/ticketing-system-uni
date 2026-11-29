using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TicketingSystem.Domain.Entities;
using TicketingSystem.Domain.Enums;
using TicketingSystem.Domain.Interfaces;
using TicketingSystem.Domain.ReadModels;
using TicketingSystem.Infrastructure.Data;

namespace TicketingSystem.Infrastructure.Repositories;

/// <summary>
/// Реалізація IEventRepository на EF Core (аналог EfDeviceRepository).
/// Запити для читання не відстежуються контекстом, а списки формуються проєкцією,
/// щоб кількість квитків рахувала база даних, а не застосунок.
/// </summary>
public sealed class EfEventRepository : IEventRepository
{
    private readonly TicketingDbContext _context;

    public EfEventRepository(TicketingDbContext context)
    {
        _context = context;
    }

    /// <summary>Перетворення Event -> EventSummary; EF перекладає його в SELECT з підзапитами COUNT.</summary>
    private static readonly Expression<Func<Event, EventSummary>> ToSummary = e => new EventSummary(
        e.Id, e.Title, e.Category, e.VenueId, e.Venue.Name, e.Venue.City, e.StartsAt, e.CurrentStatus,
        e.Capacity, e.LastUpdated,
        e.Tickets.Count(t => t.Status == TicketStatus.Sold || t.Status == TicketStatus.Used),
        e.Tickets.Count(t => t.Status == TicketStatus.Available));

    public async Task<IReadOnlyList<Event>> GetAllAsync() =>
        await _context.Events
            .AsNoTracking()
            .Include(e => e.Venue)
            .Include(e => e.Tickets)
            .AsSplitQuery()            // окремий запит для квитків замість JOIN з повторенням рядків заходу
            .OrderBy(e => e.StartsAt)
            .ToListAsync();

    public async Task<IReadOnlyList<EventSummary>> GetSummariesAsync(string? search)
    {
        var query = _context.Events.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            string pattern = search.Trim().ToUpperInvariant();
            query = query.Where(e => EF.Property<string>(e, TicketingDbContext.TitleNormalized).Contains(pattern));
        }
        return await query.OrderBy(e => e.StartsAt).Select(ToSummary).ToListAsync();
    }

    public Task<EventSummary?> GetSummaryAsync(Guid id) =>
        _context.Events.AsNoTracking().Where(e => e.Id == id).Select(ToSummary).FirstOrDefaultAsync();

    public Task<Event?> GetByIdAsync(Guid id) =>
        _context.Events
            .Include(e => e.Venue)
            .Include(e => e.Tickets)
            .FirstOrDefaultAsync(e => e.Id == id);

    public Task<EventSummary?> FindVenueConflictAsync(int venueId, DateTime from, DateTime to, Guid? exceptId)
    {
        var query = _context.Events.AsNoTracking()
            .Where(e => e.VenueId == venueId
                        && e.CurrentStatus != EventStatus.Cancelled
                        && e.StartsAt > from && e.StartsAt < to);
        if (exceptId is Guid except)
            query = query.Where(e => e.Id != except);
        return query.OrderBy(e => e.StartsAt).Select(ToSummary).FirstOrDefaultAsync();
    }

    public async Task AddAsync(Event ev)
    {
        ArgumentNullException.ThrowIfNull(ev);
        await _context.Events.AddAsync(ev);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Event ev)
    {
        ArgumentNullException.ThrowIfNull(ev);
        // Сутність, отриману через GetByIdAsync, контекст уже відстежує: в UPDATE потраплять
        // лише змінені колонки. Update() потрібен тільки для від'єднаного об'єкта.
        if (_context.Entry(ev).State == EntityState.Detached)
            _context.Events.Update(ev);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var ev = await _context.Events.FindAsync(id);
        if (ev is null) return false;
        _context.Events.Remove(ev);   // квитки видалить база даних (ON DELETE CASCADE)
        await _context.SaveChangesAsync();
        return true;
    }
}
