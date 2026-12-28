using System.Security.Cryptography;
using System.Text;
using BusBookingBackend.DTOs.UserDto;
using BusBookingBackend.Models;
using BusBookingBackend.Repository;
using Microsoft.AspNetCore.Identity;

namespace BusBookingBackend.Services
{
    public record TokenPair(string AccessToken, DateTime AccessTokenExpiry,
                            string RefreshToken, DateTime RefreshTokenExpiry);

    public class UserService
    {
        private readonly UserRepository userRepository;
        private readonly IPasswordHasher<User> passwordHasher;
        private readonly JwtTokenService jwtTokenService;
        private readonly IConfiguration configuration;

        public UserService(
            UserRepository userRepository,
            IPasswordHasher<User> passwordHasher,
            JwtTokenService jwtTokenService,
            IConfiguration configuration)
        {
            this.userRepository = userRepository;
            this.passwordHasher = passwordHasher;
            this.jwtTokenService = jwtTokenService;
            this.configuration = configuration;
        }

        public TokenPair? Login(UserLoginRequestDto request)
        {
            var user = userRepository.GetByEmail(request.Email.Trim());

            if (user == null || string.IsNullOrEmpty(user.PasswordHash) ||
                passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
                    == PasswordVerificationResult.Failed)
            {
                return null;
            }

            return IssueTokens(user);
        }

        public TokenPair? Refresh(string? refreshToken)
        {
            if (string.IsNullOrEmpty(refreshToken)) return null;

            var user = userRepository.GetByRefreshTokenHash(Hash(refreshToken));
            if (user == null || !(user.RefreshTokenExpiry > DateTime.UtcNow)) return null;

            return IssueTokens(user);
        }

        public void Logout(string? refreshToken)
        {
            if (string.IsNullOrEmpty(refreshToken)) return;

            var user = userRepository.GetByRefreshTokenHash(Hash(refreshToken));
            if (user == null) return;

            user.RefreshTokenHash = null;
            user.RefreshTokenExpiry = null;
            userRepository.UpdateUser(user);
        }

        public string AddUser(UserRegisterRequestDto request)
        {
            var user = new User
            {
                Name = request.Name.Trim(),
                Email = request.Email.Trim()
            };

            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
            userRepository.AddUser(user);

            return "User added successfully";
        }

        private TokenPair IssueTokens(User user)
        {
            var now = DateTime.UtcNow;
            var tokens = new TokenPair(
                jwtTokenService.GenerateAccessToken(user),
                now.AddMinutes(configuration.GetValue<int>("Jwt:AccessTokenMinutes")),
                jwtTokenService.GenerateRefreshToken(),
                now.AddMinutes(configuration.GetValue<int>("Jwt:RefreshTokenMinutes")));

            user.RefreshTokenHash = Hash(tokens.RefreshToken);
            user.RefreshTokenExpiry = tokens.RefreshTokenExpiry;
            userRepository.UpdateUser(user);

            return tokens;
        }

        private static string Hash(string value) =>
            Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}