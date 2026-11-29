using TicketingSystem.Domain.Entities;
using TicketingSystem.Domain.ReadModels;

namespace TicketingSystem.Domain.Interfaces;

/// <summary>Контракт сховища майданчиків.</summary>
public interface IVenueRepository
{
    Task<IReadOnlyList<VenueStatistics>> GetStatisticsAsync(DateTime now);

    Task<VenueStatistics?> GetStatisticsAsync(int id, DateTime now);

    /// <summary>Майданчик для зміни або для прив'язки заходу (відстежується контекстом).</summary>
    Task<Venue?> GetByIdAsync(int id);

    /// <summary>Найбільша кількість місць серед заходів майданчика (0, якщо заходів немає).</summary>
    Task<int> GetMaxEventCapacityAsync(int venueId);

    Task AddAsync(Venue venue);

    Task UpdateAsync(Venue venue);

    /// <summary>Видаляє майданчик. false, якщо його немає. Майданчик із заходами видалити не дасть база даних.</summary>
    Task<bool> DeleteAsync(int id);
}
