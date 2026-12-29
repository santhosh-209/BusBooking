using BusBookingBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace BusBookingBackend.Controllers;

// TEMPORARY: for testing the email setup only. Delete this file before you commit.
[ApiController]
[Route("api/email-test")]
public class EmailTestController(IEmailService email) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Send([FromQuery] string to)
    {
        try
        {
            await email.SendEmailAsync(to, "BusBooking test", "If you can read this, email works.");
            return Ok(new { message = "Sent. Check the inbox and the spam folder." });
        }
        catch (Exception ex)
        {
            return BadRequest(new
            {
                error = ex.GetType().Name,
                message = ex.Message,
                inner = ex.InnerException?.Message
            });
        }
    }
}
