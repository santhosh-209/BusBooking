using BusBookingBackend.Data;
using BusBookingBackend.Models;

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
    }
}