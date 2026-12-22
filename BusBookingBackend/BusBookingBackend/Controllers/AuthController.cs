
using BusBookingBackend.DTOs;
using BusBookingBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace BusBookingBackend.Controllers
{
    [ApiController]         
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService authService;

        public AuthController(AuthService authService)
        {
            this.authService = authService;
        }

        [HttpPost("logout")]
        public IActionResult Logout()
        {
            Response.Cookies.Delete("accessToken", new CookieOptions
            {
                Path = "/",
                HttpOnly = true,
                Secure = false,
                SameSite = SameSiteMode.Lax
            });

            Response.Cookies.Delete("refreshToken", new CookieOptions
            {
                Path = "/",
                HttpOnly = true,
                Secure = false,
                SameSite = SameSiteMode.Lax
            });

            return Ok(new { message = "Logged out successfully" });
        }
        [HttpPost("login")]
        public IActionResult Login(LoginRequestDto req)
        {
            dynamic token = authService.Login(req);

            if (token == null)
            {
                return Unauthorized(new
                {
                    message = "Invalid Email and Password"
                });
            }

            // Access Token Cookie
#pragma warning disable S2092
            Response.Cookies.Append(
                "accessToken",
                token.AccessToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = false,
                    SameSite = SameSiteMode.Lax,
                    Expires = token.AccessTokenExpiry,
                    Path = "/"
                }
            );
#pragma warning restore S2092

            // Refresh Token Cookie
            Response.Cookies.Append(
                "refreshToken",
                token.RefreshToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = false,
                    SameSite = SameSiteMode.Lax,
                    Expires = token.RefreshTokenExpiry,
                    Path = "/"
                }
            );

            return Ok(new
            {
                message = "Login Successful"
            });
        }

        [HttpPost("register")]
        public IActionResult Register(RegisterRequestDto req)
        {
            try
            {
                var result = authService.AddUser(req);

                return Ok(new
                {
                    message = result
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    message = ex.Message
                });
            }
        }
    }
}
