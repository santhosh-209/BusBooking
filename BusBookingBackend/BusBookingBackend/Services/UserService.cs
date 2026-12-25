using BusBookingBackend.Models;
using Microsoft.AspNetCore.Identity;
using BusBookingBackend.DTOs.UserDto;
using BusBookingBackend.Repository;


namespace BusBookingBackend.Services
{
    public class UserService
    {
        private readonly UserRepository userRepository;
        private readonly IPasswordHasher<User> passwordHasher;
        private readonly JwtTokenService jwtTokenService;
        private readonly IConfiguration configuration;

        public UserService(
            UserRepository userRepository,
            AdminRepository registerRepository,
            IPasswordHasher<User> passwordHasher,
            JwtTokenService jwtTokenService,
            IConfiguration configuration)
        {
            this.userRepository = userRepository;
            this.passwordHasher = passwordHasher;
            this.jwtTokenService = jwtTokenService;
            this.configuration = configuration;
        }

        public object? Login(UserLoginRequestDto request)
        {
            var user = userRepository.GetByEmail(request.Email.Trim());

            if (user == null)
            {
                return null;
            }
            if (string.IsNullOrEmpty(user.PasswordHash))
            {
                return null;
            }
            var result = passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                request.Password
            );

            if (result == PasswordVerificationResult.Failed)
            {
                return null;
            }

            // Capture current UTC time
            var now = DateTime.UtcNow;

            // Calculate token expiry
            var accessExpiry = now.AddMinutes(
                configuration.GetValue<int>("Jwt:AccessTokenMinutes")
            );

            var refreshExpiry = now.AddMinutes(
                configuration.GetValue<int>("Jwt:RefreshTokenMinutes")
            );

            // Generate tokens
            var accessToken = jwtTokenService.GenerateAccessToken(user);
            var refreshToken = jwtTokenService.GenerateRefreshToken();

            // Convert timestamps to Indian Standard Time
            var indiaTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
                "India Standard Time"
            );

            var generatedIndiaTime = TimeZoneInfo.ConvertTimeFromUtc(
                now,
                indiaTimeZone
            );

            var accessExpiryIndia = TimeZoneInfo.ConvertTimeFromUtc(
                accessExpiry,
                indiaTimeZone
            );

            var refreshExpiryIndia = TimeZoneInfo.ConvertTimeFromUtc(
                refreshExpiry,
                indiaTimeZone
            );

            return new
            {
                AccessToken = accessToken,

                AccessTokenDate = generatedIndiaTime.ToString("dd-MM-yyyy"),
                AccessTokenTime = generatedIndiaTime.ToString("hh:mm:ss tt"),

                AccessTokenExpiryDate = accessExpiryIndia.ToString("dd-MM-yyyy"),
                AccessTokenExpiryTime = accessExpiryIndia.ToString("hh:mm:ss tt"),

                AccessTokenExpiry = accessExpiry,

                RefreshToken = refreshToken,

                RefreshTokenDate = generatedIndiaTime.ToString("dd-MM-yyyy"),
                RefreshTokenTime = generatedIndiaTime.ToString("hh:mm:ss tt"),

                RefreshTokenExpiryDate = refreshExpiryIndia.ToString("dd-MM-yyyy"),
                RefreshTokenExpiryTime = refreshExpiryIndia.ToString("hh:mm:ss tt"),

                RefreshTokenExpiry = refreshExpiry
            };
        }

        public string AddUser(UserRegisterRequestDto request)
        {
            var user = new User
            {
                Name = request.Name.Trim(),
                Email = request.Email.Trim()
            };

            user.PasswordHash = passwordHasher.HashPassword(
                user,
                request.Password
            );

            userRepository.AddUser(user);

            return "User added successfully";
        }
    }
}