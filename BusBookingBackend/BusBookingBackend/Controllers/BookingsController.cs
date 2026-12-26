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
    private int? CurrentUserId
    {
        get
        {
            var value = User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? User.FindFirstValue("sub")
                     ?? User.FindFirstValue("userId")
                     ?? User.FindFirstValue("id");
            return int.TryParse(value, out var id) ? id : null;
        }
    }

    [HttpPost]
    public async Task<IActionResult> Book(CreateBookingDto dto)
    {
        if (CurrentUserId is not int userId) return Unauthorized();
        return await Run(async () =>
        {
            var result = await bookings.BookTicketAsync(userId, dto);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        });
    }

    [HttpPut("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        if (CurrentUserId is not int userId) return Unauthorized();
        return await Run(async () => Ok(await bookings.CancelTicketAsync(userId, id)));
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
        return await Run(async () => Ok(await bookings.GetBookingAsync(userId, id)));
    }

    // Turns the service's exceptions into 400 and 404 responses with a readable message.
    private static async Task<IActionResult> Run(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (ArgumentException ex)
        {
            return new BadRequestObjectResult(new { message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return new NotFoundObjectResult(new { message = ex.Message });
        }
    }
}