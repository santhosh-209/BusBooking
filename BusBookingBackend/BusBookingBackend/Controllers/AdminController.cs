using BusBookingBackend.DTOs.Search;

using BusBookingBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusBookingBackEnd.Controllers;

[ApiController]
[Route("api/admin")]
// [Authorize(Roles = "Admin")]  // enable after Santhosh's JWT is merged
public class AdminController : ControllerBase
{
    private readonly IBusService _busService;
    public AdminController(IBusService busService) => _busService = busService;

    [HttpPost("buses")]
    public async Task<IActionResult> AddBus(CreateBusDto dto)
        => Ok(new { busId = await _busService.AddBusAsync(dto) });

    [HttpPost("trips")]
    public async Task<IActionResult> AddTrip(CreateTripDto dto)
        => Ok(new { tripId = await _busService.AddTripAsync(dto) });
}