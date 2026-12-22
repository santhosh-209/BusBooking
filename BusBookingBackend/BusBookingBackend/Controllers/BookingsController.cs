using System.Security.Claims;
using BusBookingBackend.DTOs;
using BusBookingBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusBookingBackend.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize]
public class BookingsController(IBookingService bookings) : ControllerBase
{
    // The user id always comes from the token, never from the request body.
    private int? CurrentUserId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    [HttpPost]
    public async Task<IActionResult> Book(CreateBookingDto dto)
    {
        if (CurrentUserId is not int userId) return Unauthorized();
        var result = await bookings.BookTicketAsync(userId, dto);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        if (CurrentUserId is not int userId) return Unauthorized();
        return Ok(await bookings.CancelTicketAsync(userId, id));
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMine()
    {
        if (CurrentUserId is not int userId) return Unauthorized();
        return Ok(await bookings.GetMyBookingsAsync(userId));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (CurrentUserId is not int userId) return Unauthorized();
        return Ok(await bookings.GetBookingAsync(userId, id));
    }
}
