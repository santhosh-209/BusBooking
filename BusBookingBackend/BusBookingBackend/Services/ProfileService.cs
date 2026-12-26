using BusBookingBackend.Data;
using BusBookingBackend.DTOs.Profile;
using BusBookingBackend.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BusBookingBackend.Services;

public class ProfileService(AppDbContext db, IPasswordHasher<User> hasher, ILogger<ProfileService> logger)
    : IProfileService
{
    private const string Cancelled = "Cancelled";

    // Works for both roles: admins live in the AdminUsers table, customers in Users.
    public async Task<MeDto> GetMeAsync(int accountId, string role)
    {
        if (role == "Admin")
        {
            var admin = await db.AdminUsers.AsNoTracking().FirstOrDefaultAsync(a => a.Id == accountId)
                ?? throw new KeyNotFoundException("Account not found.");
            return new MeDto { Id = admin.Id, Name = admin.Name, Email = admin.Email, Role = "Admin" };
        }

        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == accountId)
            ?? throw new KeyNotFoundException("Account not found.");
        return new MeDto { Id = user.Id, Name = user.Name, Email = user.Email, Role = "User" };
    }

    public async Task<ProfileSummaryDto> GetSummaryAsync(int userId)
    {
        var now = DateTime.Now;

        // One customer has only a handful of bookings, so loading them all and counting in memory is simple and safe.
        var bookings = await db.Bookings.AsNoTracking()
            .Where(b => b.UserId == userId)
            .Include(b => b.Trip).ThenInclude(t => t!.Route)
            .Include(b => b.Trip).ThenInclude(t => t!.Bus)
            .Include(b => b.Seats).ThenInclude(s => s.Seat)
            .OrderByDescending(b => b.BookedAt)
            .ToListAsync();

        var confirmed = bookings.Where(b => b.Status != Cancelled).ToList();

        string StatusOf(Booking b) =>
            b.Status == Cancelled ? Cancelled
            : b.Trip!.DepartureTime > now ? "Upcoming"
            : "Completed";

        var next = confirmed
            .Where(b => b.Trip!.DepartureTime > now)
            .OrderBy(b => b.Trip!.DepartureTime)
            .FirstOrDefault();

        return new ProfileSummaryDto
        {
            Stats = new ProfileStatsDto
            {
                TotalBookings = bookings.Count,
                UpcomingTrips = confirmed.Count(b => b.Trip!.DepartureTime > now),
                CompletedTrips = confirmed.Count(b => b.Trip!.DepartureTime <= now),
                CancelledBookings = bookings.Count - confirmed.Count,
                SeatsBooked = confirmed.Sum(b => b.Seats.Count(s => s.IsActive)),
                TotalSpent = confirmed.Sum(b => b.TotalAmount)
            },

            NextTrip = next is null ? null : new NextTripDto
            {
                BookingId = next.Id,
                TripId = next.TripId,
                Source = next.Trip!.Route!.Source,
                Destination = next.Trip!.Route!.Destination,
                DepartureTime = next.Trip!.DepartureTime,
                ArrivalTime = next.Trip!.ArrivalTime,
                BusNumber = next.Trip!.Bus!.BusNumber,
                BusType = next.Trip!.Bus!.Type,
                SeatNumbers = next.Seats.Where(s => s.IsActive)
                                        .OrderBy(s => s.SeatId)
                                        .Select(s => s.Seat!.SeatNumber)
                                        .ToList()
            },

            RecentBookings = bookings.Take(5).Select(b => new RecentBookingDto
            {
                BookingId = b.Id,
                TripId = b.TripId,
                Source = b.Trip!.Route!.Source,
                Destination = b.Trip!.Route!.Destination,
                DepartureTime = b.Trip!.DepartureTime,
                Status = StatusOf(b),
                TotalAmount = b.TotalAmount,
                SeatCount = b.Seats.Count
            }).ToList(),

            TopRoutes = confirmed
                .GroupBy(b => new { Source = b.Trip!.Route!.Source, Destination = b.Trip!.Route!.Destination })
                .Select(g => new TopRouteDto { Source = g.Key.Source, Destination = g.Key.Destination, Count = g.Count() })
                .OrderByDescending(r => r.Count).ThenBy(r => r.Source)
                .Take(3)
                .ToList()
        };
    }

    public async Task<MeDto> UpdateNameAsync(int userId, string name)
    {
        name = (name ?? "").Trim();
        if (name.Length < 2 || name.Length > 100)
            throw new ArgumentException("Name must be between 2 and 100 characters.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new KeyNotFoundException("Account not found.");

        user.Name = name;
        await db.SaveChangesAsync();
        logger.LogInformation("User {UserId} updated their name", userId);

        return new MeDto { Id = user.Id, Name = user.Name, Email = user.Email, Role = "User" };
    }

    public async Task ChangePasswordAsync(int userId, string currentPassword, string newPassword)
    {
        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 8)
            throw new ArgumentException("New password must be at least 8 characters.");
        if (newPassword == currentPassword)
            throw new ArgumentException("New password must be different from the current one.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new KeyNotFoundException("Account not found.");

        if (string.IsNullOrEmpty(user.PasswordHash))
            throw new ArgumentException("This account has no password to change.");

        var check = hasher.VerifyHashedPassword(user, user.PasswordHash, currentPassword ?? "");
        if (check == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("User {UserId} entered a wrong current password", userId);
            throw new ArgumentException("Current password is incorrect.");
        }

        user.PasswordHash = hasher.HashPassword(user, newPassword);
        await db.SaveChangesAsync();
        logger.LogInformation("User {UserId} changed their password", userId);
    }
}