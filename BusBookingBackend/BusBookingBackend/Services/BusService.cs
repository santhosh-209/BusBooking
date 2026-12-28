using BusBookingBackend.Data;
using BusBookingBackend.DTOs.Search;
using BusBookingBackend.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text.RegularExpressions;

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
        var number = Regex.Replace(dto.BusNumber ?? "", @"\s+", "").ToUpperInvariant();
        var type = (dto.Type ?? "").Trim();

        if (number.Length < 4 || number.Length > 20)
            throw new ArgumentException("Bus number must be 4 to 20 characters.");
        if (type.Length == 0)
            throw new ArgumentException("Bus type is required.");
        if (dto.TotalSeats < 1 || dto.TotalSeats > 60)
            throw new ArgumentException("Total seats must be between 1 and 60.");
        if (await _db.Buses.AnyAsync(b => b.BusNumber == number))
            throw new ArgumentException($"A bus with number {number} already exists.");

        var bus = new Bus { BusNumber = number, Type = type };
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

        var source = Tidy(dto.Source);
        var destination = Tidy(dto.Destination);

        if (source.Length == 0 || destination.Length == 0)
            throw new ArgumentException("Source and destination are required.");
        if (source.Equals(destination, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Source and destination cannot be the same.");
        if (dto.DepartureTime <= DateTime.Now)
            throw new ArgumentException("Departure time must be in the future.");
        if (dto.ArrivalTime <= dto.DepartureTime)
            throw new ArgumentException("Arrival time must be after departure time.");
        if (dto.ArrivalTime - dto.DepartureTime > TimeSpan.FromHours(48))
            throw new ArgumentException("A trip cannot be longer than 48 hours.");
        if (dto.Fare <= 0 || dto.Fare > 100000)
            throw new ArgumentException("Fare must be between 1 and 100000.");

        // one bus cannot be on two trips at the same time
        var busy = await _db.Trips.AnyAsync(t => t.BusId == dto.BusId
            && t.DepartureTime < dto.ArrivalTime
            && t.ArrivalTime > dto.DepartureTime);
        if (busy)
            throw new ArgumentException("This bus already has a trip during that time.");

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
        _logger.LogInformation("Trip {TripId} added: {Source} to {Destination}", trip.Id, source, destination);
        return trip.Id;
    }

    public async Task<List<AdminBusDto>> GetBusesAsync()
    {
        return await _db.Buses
            .AsNoTracking()
            .OrderBy(b => b.BusNumber)
            .Select(b => new AdminBusDto
            {
                Id = b.Id,
                BusNumber = b.BusNumber,
                Type = b.Type,
                TotalSeats = b.Seats.Count,
                TripCount = _db.Trips.Count(t => t.BusId == b.Id)
            })
            .ToListAsync();
    }

    public async Task<List<AdminTripDto>> GetTripsAsync()
    {
        var now = DateTime.Now;
        return await _db.Trips
            .AsNoTracking()
            .OrderByDescending(t => t.DepartureTime)
            .Take(300)
            .Select(t => new AdminTripDto
            {
                TripId = t.Id,
                BusId = t.BusId,
                BusNumber = t.Bus!.BusNumber,
                BusType = t.Bus!.Type,
                Source = t.Route!.Source,
                Destination = t.Route!.Destination,
                DepartureTime = t.DepartureTime,
                ArrivalTime = t.ArrivalTime,
                Fare = t.Fare,
                TotalSeats = t.Bus!.Seats.Count,
                BookedSeats = _db.BookingSeats.Count(bs => bs.TripId == t.Id && bs.IsActive),
                IsUpcoming = t.DepartureTime > now
            })
            .ToListAsync();
    }

    public async Task DeleteTripAsync(int tripId)
    {
        var trip = await _db.Trips.FirstOrDefaultAsync(t => t.Id == tripId)
            ?? throw new KeyNotFoundException($"Trip {tripId} was not found.");

        // keep the booking history: a trip that ever had a booking cannot be removed
        if (await _db.Bookings.AnyAsync(b => b.TripId == tripId))
            throw new ArgumentException("This trip has bookings, so it cannot be deleted.");

        _db.Trips.Remove(trip);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Trip {TripId} deleted", tripId);
    }

    public async Task DeleteBusAsync(int busId)
    {
        var bus = await _db.Buses.Include(b => b.Seats).FirstOrDefaultAsync(b => b.Id == busId)
            ?? throw new KeyNotFoundException($"Bus {busId} was not found.");

        if (await _db.Trips.AnyAsync(t => t.BusId == busId))
            throw new ArgumentException("This bus still has trips. Delete its trips first.");

        _db.Seats.RemoveRange(bus.Seats);
        _db.Buses.Remove(bus);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Bus {BusId} deleted", busId);
    }

    // "  new   DELHI " becomes "New Delhi", so the same city is never saved twice with different spelling
    private static string Tidy(string? text) =>
        CultureInfo.CurrentCulture.TextInfo.ToTitleCase(Regex.Replace((text ?? "").Trim(), @"\s+", " ").ToLower());
}
