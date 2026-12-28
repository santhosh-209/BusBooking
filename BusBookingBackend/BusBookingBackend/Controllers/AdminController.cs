<<<<<<< HEAD
﻿using BusBookingBackend.DTOs.Search;
using BusBookingBackend.DTOs.AdminDto;
=======
﻿using BusBookingBackend.DTOs.AdminDto;
>>>>>>> 4606969826a37383ec502d2d0f0127d62250b722
using BusBookingBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BusBookingBackend.Controllers;

[ApiController]
<<<<<<< HEAD
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IBusService _busService;
    private readonly AdminService adminService;

    public AdminController(IBusService busService, AdminService adminService)
    {
        _busService = busService;
        this.adminService = adminService;
    }

    [HttpPost("buses")]
    public async Task<IActionResult> AddBus(CreateBusDto dto)
        => Ok(new { busId = await _busService.AddBusAsync(dto) });

    [HttpPost("trips")]
    public async Task<IActionResult> AddTrip(CreateTripDto dto)
        => Ok(new { tripId = await _busService.AddTripAsync(dto) });

    [AllowAnonymous]   // protected by the setup code
=======
[Route("api/admin")]
public class AdminController : ControllerBase
{
    // ---------- Admin authentication ----------

    [AllowAnonymous]
>>>>>>> 4606969826a37383ec502d2d0f0127d62250b722
    [HttpPost("auth/register")]
    public IActionResult Register(AdminRegisterRequestDto req)
    {
        try
        {
            return Ok(new { message = adminService.Register(req) });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("auth/login")]
    public IActionResult Login(AdminLoginRequestDto req)
    {
        var tokens = adminService.Login(req);
        if (tokens == null) return Unauthorized(new { message = "Invalid Email and Password" });

        SetTokenCookies(tokens);
        return Ok(new { message = "Admin Login Successful" });
    }

    [AllowAnonymous]
    [HttpPost("auth/refresh")]
    public IActionResult Refresh()
    {
        var tokens = adminService.Refresh(Request.Cookies["refreshToken"]);
        if (tokens == null) return Unauthorized(new { message = "Please log in." });

        SetTokenCookies(tokens);
        return Ok(new { message = "Token refreshed" });
    }

    [AllowAnonymous]
    [HttpPost("auth/logout")]
    public IActionResult Logout()
    {
        adminService.Logout(Request.Cookies["refreshToken"]);
        Response.Cookies.Delete("accessToken", AuthCookie());
        Response.Cookies.Delete("refreshToken", AuthCookie());

        return Ok(new { message = "Logged out successfully" });
    }

    private void SetTokenCookies(TokenPair tokens)
    {
        Response.Cookies.Append("accessToken", tokens.AccessToken,
            AuthCookie(tokens.AccessTokenExpiry));
        Response.Cookies.Append("refreshToken", tokens.RefreshToken,
            AuthCookie(tokens.RefreshTokenExpiry));
    }

    private CookieOptions AuthCookie(DateTimeOffset? expires = null) => new()
    {
        HttpOnly = true,
        Secure = Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        Expires = expires
    };
}