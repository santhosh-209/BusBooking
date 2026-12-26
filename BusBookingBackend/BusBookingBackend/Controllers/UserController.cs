using BusBookingBackend.DTOs.UserDto;
using BusBookingBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace BusBookingBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly UserService userService;

        public UserController(UserService userService)
        {
            this.userService = userService;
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
        public IActionResult Login(UserLoginRequestDto req)
        {
            dynamic token = userService.Login(req);

            if (token == null)
            {
                return Unauthorized(new { message = "Invalid Email and Password" });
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
        public async Task<IActionResult> Register(UserRegisterRequestDto req)
        {
            try
            {
                var result = await userService.AddUserAsync(req);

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
