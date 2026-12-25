using BusBookingBackend.Data;
using BusBookingBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace BusBookingBackend.Repository
{
    public class AdminRepository
    {
        private readonly AppDbContext _context;

        public AdminRepository(AppDbContext context)
        {
            _context = context;
        }

        // Login
        public Task<AdminUser?> GetByEmailAsync(string email)
        {
            return _context.AdminUsers.AsNoTracking()
                .FirstOrDefaultAsync(a => a.Email == email);
        }

        // Register
        public async Task AddAsync(AdminUser admin)
        {
            if (await _context.AdminUsers.AnyAsync(a => a.Email == admin.Email))
            {
                throw new Exception("Admin with this email already exists.");
            }

            _context.AdminUsers.Add(admin);
            await _context.SaveChangesAsync();
        }

        // Lock the account for 15 minutes after 5 wrong passwords
        public async Task RecordFailureAsync(int id)
        {
            var row = _context.AdminUsers.Where(a => a.Id == id);

            await row.ExecuteUpdateAsync(s =>
                s.SetProperty(a => a.FailedLoginCount, a => a.FailedLoginCount + 1));

            var lockUntil = DateTime.UtcNow.AddMinutes(15);

            await row.Where(a => a.FailedLoginCount >= 5)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.LockoutEndUtc, lockUntil)
                    .SetProperty(a => a.FailedLoginCount, 0));
        }

        public Task ResetFailuresAsync(int id)
        {
            return _context.AdminUsers.Where(a => a.Id == id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.FailedLoginCount, 0)
                    .SetProperty(a => a.LockoutEndUtc, (DateTime?)null));
        }
    }
}