using TicketingSystem.Services.Contracts;
using TicketingSystem.Services.DTOs;

namespace TicketingSystem.Services.Interfaces;

/// <summary>Операції сервісного шару з майданчиками.</summary>
public interface IVenueService
{
    Task<List<VenueResponseDto>> GetAllAsync();

    Task<VenueResponseDto?> GetAsync(int id);

    Task<VenueResponseDto> CreateAsync(VenueRequest request);

    /// <summary>null, якщо майданчик не знайдено.</summary>
    Task<VenueResponseDto?> UpdateAsync(int id, VenueRequest request);

    /// <summary>false, якщо майданчик не знайдено.</summary>
    Task<bool> DeleteAsync(int id);
}
