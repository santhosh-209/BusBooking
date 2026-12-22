using System.ComponentModel.DataAnnotations;

namespace BusBookingBackend.DTOs;

// ---------- Requests ----------
public class CreateBookingDto
{
    [Range(1, int.MaxValue, ErrorMessage = "A valid trip is required.")]
    public int TripId { get; set; }

    [Required, MinLength(1, ErrorMessage = "Select at least one seat.")]
    public List<SeatRequestDto> Seats { get; set; } = [];
}

public class SeatRequestDto
{
    [Range(1, int.MaxValue, ErrorMessage = "A valid seat is required.")]
    public int SeatId { get; set; }

    [Required(ErrorMessage = "Passenger name is required."), StringLength(100)]
    public string PassengerName { get; set; } = string.Empty;
}

// ---------- Responses ----------
public record BookingSeatDto(int SeatId, string SeatNumber, string PassengerName, bool IsActive);

public record BookingResponseDto(
    int Id,
    int TripId,
    string Source,
    string Destination,
    string BusNumber,
    string BusType,
    DateTime DepartureTime,
    DateTime ArrivalTime,
    DateTime BookedAt,
    string Status,
    decimal TotalAmount,
    List<BookingSeatDto> Seats);
