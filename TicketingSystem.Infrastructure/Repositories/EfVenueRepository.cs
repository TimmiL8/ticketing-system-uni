using Microsoft.EntityFrameworkCore;
using TicketingSystem.Domain.Entities;
using TicketingSystem.Domain.Enums;
using TicketingSystem.Domain.Interfaces;
using TicketingSystem.Domain.ReadModels;
using TicketingSystem.Infrastructure.Data;

namespace TicketingSystem.Infrastructure.Repositories;

/// <summary>Реалізація IVenueRepository на EF Core.</summary>
public sealed class EfVenueRepository : IVenueRepository
{
    private readonly TicketingDbContext _context;

    public EfVenueRepository(TicketingDbContext context)
    {
        _context = context;
    }

    /// <summary>Проєкція в VenueStatistics; сортування і фільтр задаються до Select, щоб EF переклав їх у SQL.</summary>
    private static IQueryable<VenueStatistics> ToStatistics(IQueryable<Venue> venues, DateTime now) =>
        venues.Select(v => new VenueStatistics(
            v.Id, v.Name, v.City, v.Seats, v.CreatedAt,
            v.Events.Count(),
            v.Events.Count(e => e.StartsAt > now && e.CurrentStatus != EventStatus.Cancelled),
            v.Events.SelectMany(e => e.Tickets)
                .Count(t => t.Status == TicketStatus.Sold || t.Status == TicketStatus.Used)));

    public async Task<IReadOnlyList<VenueStatistics>> GetStatisticsAsync(DateTime now) =>
        await ToStatistics(_context.Venues.AsNoTracking().OrderBy(v => v.City).ThenBy(v => v.Name), now)
            .ToListAsync();

    public Task<VenueStatistics?> GetStatisticsAsync(int id, DateTime now) =>
        ToStatistics(_context.Venues.AsNoTracking().Where(v => v.Id == id), now).FirstOrDefaultAsync();

    public async Task<Venue?> GetByIdAsync(int id) => await _context.Venues.FindAsync(id);

    public async Task<int> GetMaxEventCapacityAsync(int venueId) =>
        await _context.Events.Where(e => e.VenueId == venueId).MaxAsync(e => (int?)e.Capacity) ?? 0;

    public async Task AddAsync(Venue venue)
    {
        ArgumentNullException.ThrowIfNull(venue);
        await _context.Venues.AddAsync(venue);
        await _context.SaveChangesAsync();   // Id повертає база даних (INSERT ... RETURNING "Id")
    }

    public async Task UpdateAsync(Venue venue)
    {
        ArgumentNullException.ThrowIfNull(venue);
        if (_context.Entry(venue).State == EntityState.Detached)
            _context.Venues.Update(venue);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var venue = await _context.Venues.FindAsync(id);
        if (venue is null) return false;
        // Наявність заходів навмисно не перевіряється тут: зв'язок має ON DELETE RESTRICT,
        // тож база даних сама відхилить видалення (DbUpdateException -> 409 у middleware)
        _context.Venues.Remove(venue);
        await _context.SaveChangesAsync();
        return true;
    }
}
