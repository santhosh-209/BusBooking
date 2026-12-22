namespace BusBookingBackend.DTOs.Search;

public class CreateBusDto
{
    public string BusNumber { get; set; } = "";
    public string Type { get; set; } = "";   // e.g. "AC Sleeper"
    public int TotalSeats { get; set; }
}

public class CreateTripDto
{
    public int BusId { get; set; }
    public string Source { get; set; } = "";
    public string Destination { get; set; } = "";
    public DateTime DepartureTime { get; set; }
    public DateTime ArrivalTime { get; set; }
    public decimal Fare { get; set; }
}