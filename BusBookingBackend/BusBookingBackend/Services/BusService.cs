using BusBookingBackend.Data;
using BusBookingBackend.DTOs.Search;
using BusBookingBackend.Models;
using Microsoft.EntityFrameworkCore;

namespace BusBookingBackend.Services;

public class BusService : IBusService
{
    private readonly AppDbContext _db;
    private readonly ILogger<BusService> _logger;

    public BusService(AppDbContext db, ILogger<BusService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<TripSearchResultDto>> SearchAsync(string source, string destination, DateTime date)
    {
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(destination))
            throw new ArgumentException("Source and destination are required.");

        source = source.Trim();
        destination = destination.Trim();

        if (source.Equals(destination, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Source and destination cannot be the same.");

        if (date.Date < DateTime.Today)
            throw new ArgumentException("Travel date cannot be in the past.");

        var start = date.Date;
        var end = start.AddDays(1);
        var now = DateTime.Now;

        _logger.LogInformation("Searching buses {Source} -> {Destination} on {Date}", source, destination, start);

        return await _db.Trips
            .AsNoTracking()
            .Where(t => t.Route.Source == source
                     && t.Route.Destination == destination
                     && t.DepartureTime >= start
                     && t.DepartureTime < end
                     && t.DepartureTime > now)          // hide buses that already left
            .OrderBy(t => t.DepartureTime)
            .Select(t => new TripSearchResultDto
            {
                TripId = t.Id,
                BusNumber = t.Bus.BusNumber,
                BusType = t.Bus.Type,
                Source = t.Route.Source,
                Destination = t.Route.Destination,
                DepartureTime = t.DepartureTime,
                ArrivalTime = t.ArrivalTime,
                Fare = t.Fare,
                TotalSeats = t.Bus.Seats.Count,
                AvailableSeats = t.Bus.Seats.Count
                    - _db.BookingSeats.Count(bs => bs.TripId == t.Id && bs.IsActive)
            })
            .ToListAsync();
    }

    public async Task<TripDetailsDto> GetTripDetailsAsync(int tripId)
    {
        var trip = await _db.Trips
            .AsNoTracking()
            .Include(t => t.Bus).ThenInclude(b => b.Seats)
            .Include(t => t.Route)
            .FirstOrDefaultAsync(t => t.Id == tripId)
            ?? throw new KeyNotFoundException($"Trip {tripId} was not found.");

        var bookedSeatIds = await _db.BookingSeats
            .Where(bs => bs.TripId == tripId && bs.IsActive)
            .Select(bs => bs.SeatId)
            .ToListAsync();

        var seats = trip.Bus.Seats
            .OrderBy(s => s.Id)
            .Select(s => new SeatDto
            {
                SeatId = s.Id,
                SeatNumber = s.SeatNumber,
                IsBooked = bookedSeatIds.Contains(s.Id)
            })
            .ToList();

        return new TripDetailsDto
        {
            TripId = trip.Id,
            BusNumber = trip.Bus.BusNumber,
            BusType = trip.Bus.Type,
            Source = trip.Route.Source,
            Destination = trip.Route.Destination,
            DepartureTime = trip.DepartureTime,
            ArrivalTime = trip.ArrivalTime,
            Fare = trip.Fare,
            TotalSeats = seats.Count,
            AvailableSeats = seats.Count(s => !s.IsBooked),
            Seats = seats
        };
    }

    public async Task<int> AddBusAsync(CreateBusDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.BusNumber) || string.IsNullOrWhiteSpace(dto.Type))
            throw new ArgumentException("Bus number and type are required.");
        if (dto.TotalSeats < 1 || dto.TotalSeats > 60)
            throw new ArgumentException("Total seats must be between 1 and 60.");
        if (await _db.Buses.AnyAsync(b => b.BusNumber == dto.BusNumber.Trim()))
            throw new ArgumentException("A bus with this number already exists.");

        var bus = new Bus { BusNumber = dto.BusNumber.Trim(), Type = dto.Type.Trim() };
        for (int i = 1; i <= dto.TotalSeats; i++)
            bus.Seats.Add(new Seat { SeatNumber = i.ToString() });

        _db.Buses.Add(bus);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Bus {BusNumber} added with {Seats} seats", bus.BusNumber, dto.TotalSeats);
        return bus.Id;
    }

    public async Task<int> AddTripAsync(CreateTripDto dto)
    {
        if (!await _db.Buses.AnyAsync(b => b.Id == dto.BusId))
            throw new KeyNotFoundException($"Bus {dto.BusId} was not found.");
        if (string.IsNullOrWhiteSpace(dto.Source) || string.IsNullOrWhiteSpace(dto.Destination))
            throw new ArgumentException("Source and destination are required.");
        if (dto.ArrivalTime <= dto.DepartureTime)
            throw new ArgumentException("Arrival time must be after departure time.");
        if (dto.Fare <= 0)
            throw new ArgumentException("Fare must be greater than zero.");

        var source = dto.Source.Trim();
        var destination = dto.Destination.Trim();

        var route = await _db.Routes.FirstOrDefaultAsync(r => r.Source == source && r.Destination == destination);
        if (route == null)
        {
            route = new BusRoute { Source = source, Destination = destination };
            _db.Routes.Add(route);
        }

        var trip = new Trip
        {
            BusId = dto.BusId,
            Route = route,
            DepartureTime = dto.DepartureTime,
            ArrivalTime = dto.ArrivalTime,
            Fare = dto.Fare
        };
        _db.Trips.Add(trip);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Trip {TripId} added", trip.Id);
        return trip.Id;
    }
}