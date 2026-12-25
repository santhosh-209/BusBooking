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

        public async Task<(string Access, string Refresh)?> LoginAsync(AdminLoginRequestDto request)
        {
            var admin = await adminRepository.GetByEmailAsync(
                request.Email.Trim().ToLowerInvariant());

            if (admin == null || admin.LockoutEndUtc > DateTime.UtcNow)
            {
                return null;
            }

            var result = passwordHasher.VerifyHashedPassword(
                admin,
                admin.PasswordHash,
                request.Password
            );

            if (result == PasswordVerificationResult.Failed)
            {
                await adminRepository.RecordFailureAsync(admin.Id);
                return null;
            }

            await adminRepository.ResetFailuresAsync(admin.Id);

            // Same token logic as user, with the Admin role
            var tokenUser = new User { Id = admin.Id, Name = admin.Name, Email = admin.Email };

            var accessToken = jwtTokenService.GenerateAccessToken(tokenUser, "Admin");
            var refreshToken = jwtTokenService.GenerateRefreshToken();

            return (accessToken, refreshToken);
        }

        public async Task<(int Status, string Message)> RegisterAsync(AdminRegisterRequestDto request)
        {
            // Only people who know the setup code can become admin
            var code = configuration["Admin:SetupCode"];

            if (string.IsNullOrEmpty(code) || !CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(code),
                    Encoding.UTF8.GetBytes(request.SetupCode)))
            {
                return (403, "Invalid setup code");
            }

            var email = request.Email.Trim().ToLowerInvariant();

            if (await adminRepository.GetByEmailAsync(email) != null)
            {
                return (409, "Email already registered");
            }

            var admin = new AdminUser { Name = request.Name.Trim(), Email = email };
            admin.PasswordHash = passwordHasher.HashPassword(admin, request.Password);

            await adminRepository.AddAsync(admin);

            return (200, "Admin registered. Please login");
        }
    }
}