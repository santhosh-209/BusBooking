using BusBookingBackend.Data;
using BusBookingBackend.DTOs;
using BusBookingBackend.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BusBookingBackend.Services;

public class BookingService(AppDbContext db, INotificationService notifications, ILogger<BookingService> logger)
    : IBookingService
{
    private const string Confirmed = "Confirmed";
    private const string Cancelled = "Cancelled";

    public async Task<BookingResponseDto> BookTicketAsync(int userId, CreateBookingDto dto)
    {
        // 1. Validate input
        if (dto.Seats.Count == 0)
            throw new ArgumentException("Select at least one seat.");

        var seatIds = dto.Seats.Select(s => s.SeatId).ToList();
        if (seatIds.Distinct().Count() != seatIds.Count)
            throw new ArgumentException("The same seat was selected more than once.");

        if (dto.Seats.Any(s => string.IsNullOrWhiteSpace(s.PassengerName)))
            throw new ArgumentException("Enter a passenger name for every seat.");

        // 2. Validate trip
        var trip = await db.Trips.FirstOrDefaultAsync(t => t.Id == dto.TripId)
            ?? throw new KeyNotFoundException("Trip not found.");

        if (trip.DepartureTime <= DateTime.Now)
            throw new ArgumentException("This trip has already departed.");

        // 3. Seats must exist and belong to this trip's bus
        var seats = await db.Seats
            .Where(s => s.BusId == trip.BusId && seatIds.Contains(s.Id))
            .ToListAsync();
        if (seats.Count != seatIds.Count)
            throw new ArgumentException("One or more seats do not exist on this bus.");

        // 4. Check availability again (the page may have been open for a while)
        var taken = await db.BookingSeats
            .Where(bs => bs.TripId == trip.Id && bs.IsActive && seatIds.Contains(bs.SeatId))
            .Select(bs => bs.Seat!.SeatNumber)
            .ToListAsync();
        if (taken.Count > 0)
            throw new ArgumentException(
                $"Seat(s) already booked: {string.Join(", ", taken)}. Please choose different seats.");

        // 5. Create booking and seats. One SaveChanges is one transaction.
        var booking = new Booking
        {
            UserId = userId,
            TripId = trip.Id,
            BookedAt = DateTime.Now,
            Status = Confirmed,
            TotalAmount = trip.Fare * seats.Count,
            Seats = dto.Seats.Select(s => new BookingSeat
            {
                TripId = trip.Id,
                SeatId = s.SeatId,
                PassengerName = s.PassengerName.Trim(),
                IsActive = true
            }).ToList()
        };
        db.Bookings.Add(booking);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Two users booked the same seat at the same moment: the unique index stopped the second one.
            logger.LogWarning("Seat conflict for user {UserId} on trip {TripId}", userId, trip.Id);
            throw new ArgumentException(
                "Sorry, one of those seats was just booked by someone else. Please choose again.");
        }

        logger.LogInformation("Booking {BookingId} created by user {UserId} for trip {TripId} ({SeatCount} seats)",
            booking.Id, userId, trip.Id, seats.Count);

        var result = await GetBookingAsync(userId, booking.Id);
        await notifications.SendBookingConfirmationAsync(userId, result);   // never throws
        return result;
    }

    public async Task<BookingResponseDto> CancelTicketAsync(int userId, int bookingId)
    {
        // Another user's booking is reported as "not found" on purpose.
        var booking = await db.Bookings
            .Include(b => b.Trip)
            .Include(b => b.Seats)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId)
            ?? throw new KeyNotFoundException("Booking not found.");

        if (booking.Status != Confirmed)
            throw new ArgumentException("Only confirmed bookings can be cancelled.");

        if (booking.Trip!.DepartureTime <= DateTime.Now)
            throw new ArgumentException("This trip has already departed, so it can't be cancelled.");

        booking.Status = Cancelled;
        foreach (var seat in booking.Seats)
            seat.IsActive = false; // frees the seat for other users

        await db.SaveChangesAsync();
        logger.LogInformation("Booking {BookingId} cancelled by user {UserId}", booking.Id, userId);

        var result = await GetBookingAsync(userId, booking.Id);
        await notifications.SendBookingCancellationAsync(userId, result);   // never throws
        return result;
    }

    public async Task<List<BookingResponseDto>> GetMyBookingsAsync(int userId)
    {
        var bookings = await WithDetails()
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.BookedAt)
            .ToListAsync();

        return bookings.Select(ToDto).ToList();
    }

    public async Task<BookingResponseDto> GetBookingAsync(int userId, int bookingId)
    {
        var booking = await WithDetails()
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId)
            ?? throw new KeyNotFoundException("Booking not found.");

        return ToDto(booking);
    }

    // ---------- helpers ----------
    private IQueryable<Booking> WithDetails() =>
        db.Bookings.AsNoTracking()
            .Include(b => b.Trip).ThenInclude(t => t!.Bus)
            .Include(b => b.Trip).ThenInclude(t => t!.Route)
            .Include(b => b.Seats).ThenInclude(s => s.Seat);

    private static BookingResponseDto ToDto(Booking b) => new(
        b.Id,
        b.TripId,
        b.Trip?.Route?.Source ?? "",
        b.Trip?.Route?.Destination ?? "",
        b.Trip?.Bus?.BusNumber ?? "",
        b.Trip?.Bus?.Type ?? "",
        b.Trip?.DepartureTime ?? default,
        b.Trip?.ArrivalTime ?? default,
        b.BookedAt,
        b.Status,
        b.TotalAmount,
        b.Seats.Select(s => new BookingSeatDto(
            s.SeatId, s.Seat?.SeatNumber ?? "", s.PassengerName, s.IsActive)).ToList());
}
