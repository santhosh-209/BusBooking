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

        [HttpPost("login")]
        public IActionResult Login(UserLoginRequestDto req)
        {
            var tokens = userService.Login(req);
            if (tokens == null) return Unauthorized(new { message = "Invalid Email and Password" });

            SetTokenCookies(tokens);
            return Ok(new { message = "Login Successful" });
        }

        [HttpPost("refresh")]
        public IActionResult Refresh()
        {
            var tokens = userService.Refresh(Request.Cookies["refreshToken"]);
            if (tokens == null) return Unauthorized(new { message = "Please log in." });

            SetTokenCookies(tokens);
            return Ok(new { message = "Token refreshed" });
        }

        [HttpPost("logout")]
        public IActionResult Logout()
        {
            userService.Logout(Request.Cookies["refreshToken"]);
            Response.Cookies.Delete("accessToken", CreateCookieOptions());
            Response.Cookies.Delete("refreshToken", CreateCookieOptions());

            return Ok(new { message = "Logged out successfully" });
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
                return BadRequest(new { message = ex.Message });
            }
        }

        private void SetTokenCookies(TokenPair tokens)
        {
            Response.Cookies.Append("accessToken", tokens.AccessToken,
                CreateCookieOptions(tokens.AccessTokenExpiry));
            Response.Cookies.Append("refreshToken", tokens.RefreshToken,
                CreateCookieOptions(tokens.RefreshTokenExpiry));
        }

        private static CookieOptions CreateCookieOptions(DateTimeOffset? expires = null)
        {
#pragma warning disable S2092 // Secure is false because local development uses HTTP
            return new CookieOptions
            {
                HttpOnly = true,
                Secure = false,
                SameSite = SameSiteMode.Lax,
                Path = "/",
                Expires = expires
            };
        }
    }
}
