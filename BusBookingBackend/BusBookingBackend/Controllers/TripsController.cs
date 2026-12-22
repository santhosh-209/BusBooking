using BusBookingBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace BusBookingBackend.Controllers;

[ApiController]
[Route("api/trips")]
public class TripsController : ControllerBase
{
    private readonly IBusService _busService;
    public TripsController(IBusService busService) => _busService = busService;

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string source, [FromQuery] string destination, [FromQuery] DateTime date)
        => Ok(await _busService.SearchAsync(source, destination, date));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetails(int id)
        => Ok(await _busService.GetTripDetailsAsync(id));
}