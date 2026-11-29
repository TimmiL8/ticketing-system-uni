using TicketingSystem.Domain.Entities;
using TicketingSystem.Domain.Interfaces;
using TicketingSystem.Domain.ReadModels;
using TicketingSystem.Services.Contracts;
using TicketingSystem.Services.DTOs;
using TicketingSystem.Services.Exceptions;
using TicketingSystem.Services.Interfaces;

namespace TicketingSystem.Services.Services;

/// <summary>
/// Бізнес-логіка майданчиків. Унікальність пари «назва + місто» і заборону видаляти
/// майданчик із заходами гарантує база даних (UNIQUE та FOREIGN KEY ... RESTRICT).
/// </summary>
public sealed class VenueService : IVenueService
{
    private readonly IVenueRepository _venues;
    private readonly TimeProvider _clock;

    public VenueService(IVenueRepository venues, TimeProvider clock)
    {
        _venues = venues;
        _clock = clock;
    }

    private DateTime Now => _clock.GetLocalNow().DateTime;

    public async Task<List<VenueResponseDto>> GetAllAsync() =>
        (await _venues.GetStatisticsAsync(Now)).Select(Map).ToList();

    public async Task<VenueResponseDto?> GetAsync(int id)
    {
        var stats = await _venues.GetStatisticsAsync(id, Now);
        return stats is null ? null : Map(stats);
    }

    public async Task<VenueResponseDto> CreateAsync(VenueRequest request)
    {
        var venue = new Venue(request.Name, request.City, request.Seats);
        await _venues.AddAsync(venue);
        return (await GetAsync(venue.Id))!;
    }

    public async Task<VenueResponseDto?> UpdateAsync(int id, VenueRequest request)
    {
        var venue = await _venues.GetByIdAsync(id);
        if (venue is null) return null;

        int maxCapacity = await _venues.GetMaxEventCapacityAsync(id);
        if (request.Seats < maxCapacity)
            throw new BusinessRuleException(
                $"На майданчику є захід на {maxCapacity} місць, тому місткість не може бути меншою.");

        venue.Update(request.Name, request.City, request.Seats);
        await _venues.UpdateAsync(venue);
        return await GetAsync(id);
    }

    public Task<bool> DeleteAsync(int id) => _venues.DeleteAsync(id);

    private static VenueResponseDto Map(VenueStatistics v) => new()
    {
        Id = v.Id,
        Name = v.Name,
        City = v.City,
        Seats = v.Seats,
        CreatedAt = v.CreatedAt,
        EventsCount = v.EventsCount,
        UpcomingEvents = v.UpcomingEvents,
        TicketsSold = v.TicketsSold
    };
}
