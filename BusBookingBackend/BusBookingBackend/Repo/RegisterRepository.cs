using BusBookingBackend.Models;
using BusBookingBackend.Data;

namespace BusBookingBackend.Repository
{
    public class RegisterRepository
    {
        private readonly AppDbContext _context;

        public RegisterRepository(AppDbContext context)
        {
            _context = context;
        }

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
