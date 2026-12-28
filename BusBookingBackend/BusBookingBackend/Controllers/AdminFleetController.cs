using BusBookingBackend.DTOs.Search;
using BusBookingBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusBookingBackend.Controllers;

// Everything here is for admins only. A customer or a visitor gets 401 or 403.
[ApiController]
[Route("api/admin/fleet")]
[Authorize(Roles = "Admin")]
public class AdminFleetController(IBusService busService) : ControllerBase
{
    [HttpGet("buses")]
    public Task<IActionResult> GetBuses() =>
        Run(async () => Ok(await busService.GetBusesAsync()));

    [HttpGet("trips")]
    public Task<IActionResult> GetTrips() =>
        Run(async () => Ok(await busService.GetTripsAsync()));

    [HttpPost("buses")]
    public Task<IActionResult> AddBus(CreateBusDto dto) =>
        Run(async () => Ok(new { busId = await busService.AddBusAsync(dto) }));

    [HttpPost("trips")]
    public Task<IActionResult> AddTrip(CreateTripDto dto) =>
        Run(async () => Ok(new { tripId = await busService.AddTripAsync(dto) }));

    [HttpDelete("buses/{id:int}")]
    public Task<IActionResult> DeleteBus(int id) =>
        Run(async () =>
        {
            await busService.DeleteBusAsync(id);
            return Ok(new { message = "Bus deleted." });
        });

    [HttpDelete("trips/{id:int}")]
    public Task<IActionResult> DeleteTrip(int id) =>
        Run(async () =>
        {
            await busService.DeleteTripAsync(id);
            return Ok(new { message = "Trip deleted." });
        });

    // Turns service exceptions into clean JSON errors until the shared ExceptionMiddleware exists.
    private static async Task<IActionResult> Run(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (ArgumentException ex) { return new BadRequestObjectResult(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return new NotFoundObjectResult(new { message = ex.Message }); }
    }
}