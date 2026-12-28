using BusBookingBackend.DTOs.Search;

namespace BusBookingBackend.Services;

public interface IBusService
{
    Task<List<TripSearchResultDto>> SearchAsync(string? source, string? destination, DateTime? date);
    Task<TripDetailsDto> GetTripDetailsAsync(int tripId);
    Task<int> AddBusAsync(CreateBusDto dto);
    Task<int> AddTripAsync(CreateTripDto dto);
    Task<List<string>> GetLocationsAsync();
    Task<List<string>> GetSourcesAsync();
    Task<List<string>> GetDestinationsAsync(string? source);

    // admin management
    Task<List<AdminBusDto>> GetBusesAsync();
    Task<List<AdminTripDto>> GetTripsAsync();
    Task DeleteTripAsync(int tripId);
    Task DeleteBusAsync(int busId);
}