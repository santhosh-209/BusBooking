using BusBookingBackend.DTOs.AdminDto;
using BusBookingBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusBookingBackend.Controllers;

[ApiController]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    // ---------- Admin authentication ----------

    [AllowAnonymous]
    [HttpPost("auth/register")]
    public async Task<IActionResult> Register(
        AdminRegisterRequestDto req,
        [FromServices] AdminService adminService)
    {
        var (status, message) = await adminService.RegisterAsync(req);
        return StatusCode(status, new { message });
    }

    [AllowAnonymous]
    [HttpPost("auth/login")]
    public async Task<IActionResult> Login(
        AdminLoginRequestDto req,
        [FromServices] AdminService adminService,
        [FromServices] IConfiguration configuration)
    {
        var tokens = await adminService.LoginAsync(req);

        if (tokens == null)
        {
            return Unauthorized(new { message = "Invalid Email and Password" });
        }

        // Access Token Cookie
        Response.Cookies.Append("accessToken", tokens.Value.Access,
            AuthCookie(DateTimeOffset.UtcNow.AddMinutes(
                configuration.GetValue<int>("Jwt:AccessTokenMinutes"))));

        // Refresh Token Cookie
        Response.Cookies.Append("refreshToken", tokens.Value.Refresh,
            AuthCookie(DateTimeOffset.UtcNow.AddMinutes(
                configuration.GetValue<int>("Jwt:RefreshTokenMinutes"))));

        return Ok(new { message = "Admin Login Successful" });
    }

    [AllowAnonymous]
    [HttpPost("auth/logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("accessToken", AuthCookie());
        Response.Cookies.Delete("refreshToken", AuthCookie());

        return Ok(new { message = "Logged out successfully" });
    }

    private static CookieOptions AuthCookie(DateTimeOffset? expires = null) => new()
    {
        HttpOnly = true,
        Secure = false,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        Expires = expires
    };
}