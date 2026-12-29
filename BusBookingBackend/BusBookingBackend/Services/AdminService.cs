using System.Security.Cryptography;
using System.Text;
using BusBookingBackend.DTOs.AdminDto;
using BusBookingBackend.Models;
using BusBookingBackend.Repository;
using Microsoft.AspNetCore.Identity;

namespace BusBookingBackend.Services
{
    public class AdminService
    {
        private readonly AdminRepository adminRepository;
        private readonly IPasswordHasher<AdminUser> passwordHasher;
        private readonly JwtTokenService jwtTokenService;
        private readonly IConfiguration configuration;

        public AdminService(
            AdminRepository adminRepository,
            IPasswordHasher<AdminUser> passwordHasher,
            JwtTokenService jwtTokenService,
            IConfiguration configuration)
        {
            this.adminRepository = adminRepository;
            this.passwordHasher = passwordHasher;
            this.jwtTokenService = jwtTokenService;
            this.configuration = configuration;
        }

        public TokenPair? Login(AdminLoginRequestDto request)
        {
            var admin = adminRepository.GetByEmail(request.Email.Trim().ToLowerInvariant());

            if (admin == null || admin.LockoutEndUtc > DateTime.UtcNow) return null;

            var result = passwordHasher.VerifyHashedPassword(
                admin, admin.PasswordHash, request.Password);

            if (result == PasswordVerificationResult.Failed)
            {
                adminRepository.RecordFailure(admin.Id);
                return null;
            }

            admin.FailedLoginCount = 0;
            admin.LockoutEndUtc = null;
            return IssueTokens(admin);
        }

        public TokenPair? Refresh(string? refreshToken)
        {
            if (string.IsNullOrEmpty(refreshToken)) return null;

            var admin = adminRepository.GetByRefreshTokenHash(Hash(refreshToken));
            if (admin == null || !(admin.RefreshTokenExpiry > DateTime.UtcNow)) return null;

            return IssueTokens(admin);
        }

        public void Logout(string? refreshToken)
        {
            if (string.IsNullOrEmpty(refreshToken)) return;

            var admin = adminRepository.GetByRefreshTokenHash(Hash(refreshToken));
            if (admin == null) return;

            admin.RefreshTokenHash = null;
            admin.RefreshTokenExpiry = null;
            adminRepository.UpdateAdmin(admin);
        }

        public string Register(AdminRegisterRequestDto request)
        {
            var code = configuration["Admin:SetupCode"];

            if (string.IsNullOrEmpty(code) || !CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(code),
                    Encoding.UTF8.GetBytes(request.SetupCode)))
            {
                throw new Exception("Invalid setup code");
            }

            var email = request.Email.Trim().ToLowerInvariant();

            if (adminRepository.GetByEmail(email) != null)
            {
                throw new Exception("Email already registered");
            }

            var admin = new AdminUser { Name = request.Name.Trim(), Email = email };
            admin.PasswordHash = passwordHasher.HashPassword(admin, request.Password);
            adminRepository.AddAdmin(admin);

            return "Admin registered. Please login";
        }

        private TokenPair IssueTokens(AdminUser admin)
        {
            var now = DateTime.UtcNow;
            var tokenUser = new User { Id = admin.Id, Name = admin.Name, Email = admin.Email };

            var tokens = new TokenPair(
                jwtTokenService.GenerateAccessToken(tokenUser, "Admin"),
                now.AddMinutes(configuration.GetValue<int>("Jwt:AccessTokenMinutes")),
                jwtTokenService.GenerateRefreshToken(),
                now.AddMinutes(configuration.GetValue<int>("Jwt:RefreshTokenMinutes")));

            admin.RefreshTokenHash = Hash(tokens.RefreshToken);
            admin.RefreshTokenExpiry = tokens.RefreshTokenExpiry;
            adminRepository.UpdateAdmin(admin);

            return tokens;
        }

        private static string Hash(string value) =>
            Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}