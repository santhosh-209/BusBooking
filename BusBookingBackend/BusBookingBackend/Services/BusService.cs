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

    public async Task<List<TripSearchResultDto>> SearchAsync(string? source, string? destination, DateTime? date)
    {
        source = source?.Trim();
        destination = destination?.Trim();

        if (!string.IsNullOrEmpty(source) && !string.IsNullOrEmpty(destination)
            && source.Equals(destination, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Source and destination cannot be the same.");

        if (date.HasValue && date.Value.Date < DateTime.Today)
            throw new ArgumentException("Travel date cannot be in the past.");

        _logger.LogInformation("Searching buses. Source={Source} Destination={Destination} Date={Date}",
            source, destination, date);

        var now = DateTime.Now;
        var query = _db.Trips.AsNoTracking().Where(t => t.DepartureTime > now);   // hide buses that already left

        // every filter is optional: only apply the ones the user filled in
        if (!string.IsNullOrEmpty(source))
            query = query.Where(t => t.Route!.Source.Contains(source));
        if (!string.IsNullOrEmpty(destination))
            query = query.Where(t => t.Route!.Destination.Contains(destination));
        if (date.HasValue)
        {
            var start = date.Value.Date;
            var end = start.AddDays(1);
            query = query.Where(t => t.DepartureTime >= start && t.DepartureTime < end);
        }

        return await query
            .OrderBy(t => t.DepartureTime)
            .Take(100)
            .Select(t => new TripSearchResultDto
            {
                TripId = t.Id,
                BusNumber = t.Bus!.BusNumber,
                BusType = t.Bus!.Type,
                Source = t.Route!.Source,
                Destination = t.Route!.Destination,
                DepartureTime = t.DepartureTime,
                ArrivalTime = t.ArrivalTime,
                Fare = t.Fare,
                TotalSeats = t.Bus!.Seats.Count,
                AvailableSeats = t.Bus!.Seats.Count
                    - _db.BookingSeats.Count(bs => bs.TripId == t.Id && bs.IsActive)
            })
            .ToListAsync();
    }

    public async Task<List<string>> GetSourcesAsync()
    {
        var now = DateTime.Now;
        return await _db.Trips
            .Where(t => t.DepartureTime > now)
            .Select(t => t.Route!.Source)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();
    }

    public async Task<List<string>> GetDestinationsAsync(string? source)
    {
        var now = DateTime.Now;
        var query = _db.Trips.Where(t => t.DepartureTime > now);
        if (!string.IsNullOrWhiteSpace(source))
        {
            var s = source.Trim();
            query = query.Where(t => t.Route!.Source == s);
        }
        return await query
            .Select(t => t.Route!.Destination)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();
    }

    public async Task<List<string>> GetLocationsAsync()
    {
        var sources = _db.Routes.Select(r => r.Source);
        var destinations = _db.Routes.Select(r => r.Destination);
        return await sources.Union(destinations).OrderBy(x => x).ToListAsync();
    }

    public async Task<TripDetailsDto> GetTripDetailsAsync(int tripId)
    {
        var trip = await _db.Trips
            .AsNoTracking()
            .Include(t => t.Bus).ThenInclude(b => b!.Seats)
            .Include(t => t.Route)
            .FirstOrDefaultAsync(t => t.Id == tripId)
            ?? throw new KeyNotFoundException($"Trip {tripId} was not found.");

        var bookedSeatIds = await _db.BookingSeats
            .Where(bs => bs.TripId == tripId && bs.IsActive)
            .Select(bs => bs.SeatId)
            .ToListAsync();

        var seats = trip.Bus!.Seats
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
            BusNumber = trip.Bus!.BusNumber,
            BusType = trip.Bus!.Type,
            Source = trip.Route!.Source,
            Destination = trip.Route!.Destination,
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