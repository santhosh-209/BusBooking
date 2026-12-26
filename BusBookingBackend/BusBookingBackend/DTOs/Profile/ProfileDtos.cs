using System.ComponentModel.DataAnnotations;

namespace BusBookingBackend.DTOs.Profile;

// ---------- Requests ----------
public class UpdateProfileDto
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = "";
}

public class ChangePasswordDto
{
    [Required]
    public string CurrentPassword { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; set; } = "";
}

// ---------- Responses ----------
public class MeDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "User";
}

public class ProfileStatsDto
{
    public int TotalBookings { get; set; }
    public int UpcomingTrips { get; set; }
    public int CompletedTrips { get; set; }
    public int CancelledBookings { get; set; }
    public int SeatsBooked { get; set; }
    public decimal TotalSpent { get; set; }
}

public class NextTripDto
{
    public int BookingId { get; set; }
    public int TripId { get; set; }
    public string Source { get; set; } = "";
    public string Destination { get; set; } = "";
    public DateTime DepartureTime { get; set; }
    public DateTime ArrivalTime { get; set; }
    public string BusNumber { get; set; } = "";
    public string BusType { get; set; } = "";
    public List<string> SeatNumbers { get; set; } = new();
}

public class RecentBookingDto
{
    public int BookingId { get; set; }
    public int TripId { get; set; }
    public string Source { get; set; } = "";
    public string Destination { get; set; } = "";
    public DateTime DepartureTime { get; set; }
    public string Status { get; set; } = "";      // Upcoming, Completed or Cancelled
    public decimal TotalAmount { get; set; }
    public int SeatCount { get; set; }
}

public class TopRouteDto
{
    public string Source { get; set; } = "";
    public string Destination { get; set; } = "";
    public int Count { get; set; }
}

public class ProfileSummaryDto
{
    public ProfileStatsDto Stats { get; set; } = new();
    public NextTripDto? NextTrip { get; set; }
    public List<RecentBookingDto> RecentBookings { get; set; } = new();
    public List<TopRouteDto> TopRoutes { get; set; } = new();
}