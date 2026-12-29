using BusBookingBackend.Data;
using BusBookingBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace BusBookingBackend.Repository
{
    public class UserRepository
    {
        private readonly AppDbContext _context;

        public UserRepository(AppDbContext context)
        {
            _context = context;
        }

        // Login
        public User? GetByEmail(string email)
        {
            return _context.Users.FirstOrDefault(u => u.Email == email);
        }

        // Register
        public void AddUser(User user)
        {
            if (_context.Users.Any(u => u.Email == user.Email))
            {
                throw new Exception("User with this email already exists.");
            }

            _context.Users.Add(user);
            _context.SaveChanges();
        }

        public User? GetByRefreshTokenHash(string hash) =>
        _context.Users.FirstOrDefault(u => u.RefreshTokenHash == hash);

        public void UpdateUser(User user)
        {
            _context.Users.Update(user);
            _context.SaveChanges();
        }
    }
}