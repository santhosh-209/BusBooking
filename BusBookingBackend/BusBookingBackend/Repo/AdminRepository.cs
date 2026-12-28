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

        public AdminUser? GetByEmail(string email)
        {
            return _context.AdminUsers.FirstOrDefault(a => a.Email == email);
        }

        public AdminUser? GetByRefreshTokenHash(string hash)
        {
            return _context.AdminUsers.FirstOrDefault(a => a.RefreshTokenHash == hash);
        }

        public void AddAdmin(AdminUser admin)
        {
            _context.AdminUsers.Add(admin);
            _context.SaveChanges();
        }

        public void UpdateAdmin(AdminUser admin)
        {
            _context.AdminUsers.Update(admin);
            _context.SaveChanges();
        }

        public void RecordFailure(int id)
        {
            var row = _context.AdminUsers.Where(a => a.Id == id);

            row.ExecuteUpdate(s =>
                s.SetProperty(a => a.FailedLoginCount, a => a.FailedLoginCount + 1));

            var lockUntil = DateTime.UtcNow.AddMinutes(15);

            row.Where(a => a.FailedLoginCount >= 5)
                .ExecuteUpdate(s => s
                    .SetProperty(a => a.LockoutEndUtc, lockUntil)
                    .SetProperty(a => a.FailedLoginCount, 0));
        }
    }
}