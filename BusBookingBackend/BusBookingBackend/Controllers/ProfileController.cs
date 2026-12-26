using System.Security.Claims;
using BusBookingBackend.DTOs.Profile;
using BusBookingBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusBookingBackend.Controllers;

[ApiController]
[Route("api/profile")]
[Authorize]
public class ProfileController(IProfileService profile) : ControllerBase
{
    // The account id and role always come from the token, never from the request.
    private int? CurrentId
    {
        get
        {
            var v = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("nameid") ?? User.FindFirstValue("sub");
            return int.TryParse(v, out var id) ? id : null;
        }
    }

    private string CurrentRole => User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role") ?? "User";

    // GET api/profile/me : who is logged in (customer or admin). Used by the navbar.
    [HttpGet("me")]
    public Task<IActionResult> Me() =>
        Run(async id => Ok(await profile.GetMeAsync(id, CurrentRole)));

    // GET api/profile/summary : stats, next trip, recent bookings, top routes (customers only)
    [HttpGet("summary")]
    [Authorize(Roles = "User")]
    public Task<IActionResult> Summary() =>
        Run(async id => Ok(await profile.GetSummaryAsync(id)));

    // PUT api/profile : change the display name
    [HttpPut]
    [Authorize(Roles = "User")]
    public Task<IActionResult> UpdateName(UpdateProfileDto dto) =>
        Run(async id => Ok(await profile.UpdateNameAsync(id, dto.Name)));

    // PUT api/profile/password : change the password
    [HttpPut("password")]
    [Authorize(Roles = "User")]
    public Task<IActionResult> ChangePassword(ChangePasswordDto dto) =>
        Run(async id =>
        {
            await profile.ChangePasswordAsync(id, dto.CurrentPassword, dto.NewPassword);
            return Ok(new { message = "Password changed successfully." });
        });

    // Turns service exceptions into clean JSON errors until the shared ExceptionMiddleware exists.
    private async Task<IActionResult> Run(Func<int, Task<IActionResult>> action)
    {
        if (CurrentId is not int id) return Unauthorized(new { message = "Please log in." });
        try { return await action(id); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }
}