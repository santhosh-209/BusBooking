namespace BusBookingBackend.DTOs.Search;

public class TripSearchResultDto
{
    public int TripId { get; set; }
    public string BusNumber { get; set; } = "";
    public string BusType { get; set; } = "";
    public string Source { get; set; } = "";
    public string Destination { get; set; } = "";
    public DateTime DepartureTime { get; set; }
    public DateTime ArrivalTime { get; set; }
    public decimal Fare { get; set; }
    public int TotalSeats { get; set; }
    public int AvailableSeats { get; set; }
}

public class SeatDto
{
    public int SeatId { get; set; }
    public string SeatNumber { get; set; } = "";
    public bool IsBooked { get; set; }
}

public class TripDetailsDto : TripSearchResultDto
{
    public List<SeatDto> Seats { get; set; } = new();
}