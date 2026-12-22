using BusBookingBackend.Models;
using BusBookingBackend.Data;
using BusBookingBackend.Models;

namespace BusBookingBackend.Repository
{
    public class AuthRepository
    {
        private readonly AppDbContext _context;

        public AuthRepository(AppDbContext context)
        {
            _context = context;
        }

        public User? GetByEmail(string email)
        {
            return _context.Users.FirstOrDefault(u => u.Email == email);
        }
    }
}
