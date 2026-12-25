using BusBookingBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace BusBookingBackend.Controllers;

[ApiController]
[Route("api/trips")]
public class TripsController : ControllerBase
{
    private readonly IBusService _busService;
    public TripsController(IBusService busService) => _busService = busService;

    // GET api/trips/search                        -> every upcoming bus
    // GET api/trips/search?source=Chennai         -> only the source
    // GET api/trips/search?source=Chennai&destination=Bangalore&date=2026-12-25
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string? source,
                                            [FromQuery] string? destination,
                                            [FromQuery] DateTime? date)
        => Ok(await _busService.SearchAsync(source, destination, date));

    [HttpGet("sources")]
    public async Task<IActionResult> GetSources()
        => Ok(await _busService.GetSourcesAsync());

    // GET api/trips/destinations?source=Chennai
    [HttpGet("destinations")]
    public async Task<IActionResult> GetDestinations([FromQuery] string? source)
        => Ok(await _busService.GetDestinationsAsync(source));

    [HttpGet("locations")]
    public async Task<IActionResult> GetLocations()
        => Ok(await _busService.GetLocationsAsync());

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetails(int id)
        => Ok(await _busService.GetTripDetailsAsync(id));
}