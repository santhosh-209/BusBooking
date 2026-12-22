using BusBookingBackend.Data;
using BusBookingBackend.DTOs;
using BusBookingBackend.Models;
using BusBookingBackend.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AppUser = BusBookingBackend.Models.User;

namespace BusBookingBackend.Controllers;

// TEMPORARY: for testing in Swagger only. Do NOT commit this file.
[ApiController]
[Route("api/test-bookings")]
public class TestBookingsController(IBookingService bookings, AppDbContext db) : ControllerBase
{
    // Step 1 of testing: creates a user, bus, 5 seats and two trips, and shows their ids.
    [HttpPost("seed")]
    public async Task<IActionResult> Seed()
    {
        var tag = Guid.NewGuid().ToString("N")[..6];
        var user = new AppUser { Name = "Test User", Email = $"test{tag}@example.com", PasswordHash = "not-a-real-hash" };
        var route = new BusRoute { Source = $"TestCity{tag}", Destination = "TestTown" };
        var bus = new Bus
        {
            BusNumber = $"TEST-{tag}",
            Type = "AC Sleeper",
            Seats = new[] { "A1", "A2", "A3", "A4", "A5" }.Select(n => new Seat { SeatNumber = n }).ToList()
        };
        var futureTrip = new Trip { Bus = bus, Route = route, DepartureTime = DateTime.Now.AddDays(1), ArrivalTime = DateTime.Now.AddDays(1).AddHours(6), Fare = 500 };
        var pastTrip = new Trip { Bus = bus, Route = route, DepartureTime = DateTime.Now.AddDays(-1), ArrivalTime = DateTime.Now.AddDays(-1).AddHours(6), Fare = 500 };

        db.AddRange(user, futureTrip, pastTrip);
        await db.SaveChangesAsync();

        return Ok(new
        {
            userId = user.Id,
            futureTripId = futureTrip.Id,
            pastTripId = pastTrip.Id,
            seats = bus.Seats.Select(s => new { seatId = s.Id, s.SeatNumber })
        });
    }

    // Last step of testing: deletes ONLY the rows created by /seed (and bookings made on them).
    [HttpDelete("cleanup")]
    public async Task<IActionResult> Cleanup()
    {
        var userIds = await db.Users.Where(u => u.PasswordHash == "not-a-real-hash").Select(u => u.Id).ToListAsync();
        var busIds = await db.Buses.Where(b => b.BusNumber.StartsWith("TEST-")).Select(b => b.Id).ToListAsync();
        var routeIds = await db.Routes.Where(r => r.Source.StartsWith("TestCity")).Select(r => r.Id).ToListAsync();
        var tripIds = await db.Trips.Where(t => busIds.Contains(t.BusId) || routeIds.Contains(t.RouteId)).Select(t => t.Id).ToListAsync();
        var bookingIds = await db.Bookings.Where(b => userIds.Contains(b.UserId) || tripIds.Contains(b.TripId)).Select(b => b.Id).ToListAsync();

        await db.BookingSeats.Where(x => bookingIds.Contains(x.BookingId) || tripIds.Contains(x.TripId)).ExecuteDeleteAsync();
        await db.Bookings.Where(b => bookingIds.Contains(b.Id)).ExecuteDeleteAsync();
        await db.Trips.Where(t => tripIds.Contains(t.Id)).ExecuteDeleteAsync();
        await db.Seats.Where(x => busIds.Contains(x.BusId)).ExecuteDeleteAsync();
        await db.Buses.Where(b => busIds.Contains(b.Id)).ExecuteDeleteAsync();
        await db.Routes.Where(r => routeIds.Contains(r.Id)).ExecuteDeleteAsync();
        await db.Users.Where(u => userIds.Contains(u.Id)).ExecuteDeleteAsync();

        return Ok(new { message = "Test data removed." });
    }

    [HttpPost]
    public Task<IActionResult> Book([FromQuery] int userId, CreateBookingDto dto) =>
        Run(async () => Ok(await bookings.BookTicketAsync(userId, dto)));

    [HttpPut("{id:int}/cancel")]
    public Task<IActionResult> Cancel(int id, [FromQuery] int userId) =>
        Run(async () => Ok(await bookings.CancelTicketAsync(userId, id)));

    [HttpGet("my")]
    public Task<IActionResult> GetMine([FromQuery] int userId) =>
        Run(async () => Ok(await bookings.GetMyBookingsAsync(userId)));

    [HttpGet("{id:int}")]
    public Task<IActionResult> GetById(int id, [FromQuery] int userId) =>
        Run(async () => Ok(await bookings.GetBookingAsync(userId, id)));

    private static async Task<IActionResult> Run(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (ArgumentException ex) { return new BadRequestObjectResult(new { message = ex.Message }); }
        catch (KeyNotFoundException ex) { return new NotFoundObjectResult(new { message = ex.Message }); }
    }
}
