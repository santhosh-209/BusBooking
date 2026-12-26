using System.Globalization;
using System.Text;
using BusBookingBackend.DTOs;

namespace BusBookingBackend.Services;

// Only writes the text of each email. Sending is done elsewhere.
public static class EmailTemplateBuilder
{
    public static (string Subject, string Body) Registration(string name)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Hi {name},");
        sb.AppendLine();
        sb.AppendLine("Welcome to BusBooking. Your account has been created.");
        sb.AppendLine();
        sb.AppendLine("You can now log in, search for buses, pick your seats and book tickets.");
        sb.AppendLine();
        sb.AppendLine("If you did not create this account, please ignore this email.");
        sb.AppendLine();
        sb.Append("BusBooking");

        return ("Welcome to BusBooking", sb.ToString());
    }

    public static (string Subject, string Body) BookingConfirmation(string name, BookingResponseDto b)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Hi {name},");
        sb.AppendLine();
        sb.AppendLine("Your bus ticket is confirmed.");
        sb.AppendLine();
        AppendDetails(sb, b);
        sb.AppendLine();
        sb.AppendLine("You can view or cancel this booking under My bookings.");
        sb.AppendLine();
        sb.AppendLine("Safe travels,");
        sb.Append("BusBooking");

        return ($"Booking confirmed: {b.Source} to {b.Destination} (#{b.Id})", sb.ToString());
    }

    public static (string Subject, string Body) BookingCancellation(string name, BookingResponseDto b)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Hi {name},");
        sb.AppendLine();
        sb.AppendLine($"Your booking #{b.Id} has been cancelled and the seats are free again.");
        sb.AppendLine();
        AppendDetails(sb, b);
        sb.AppendLine();
        sb.AppendLine("You can book another trip any time.");
        sb.AppendLine();
        sb.Append("BusBooking");

        return ($"Booking cancelled: {b.Source} to {b.Destination} (#{b.Id})", sb.ToString());
    }

    private static void AppendDetails(StringBuilder sb, BookingResponseDto b)
    {
        var culture = CultureInfo.InvariantCulture;
        sb.AppendLine($"Booking ID : #{b.Id}");
        sb.AppendLine($"Route      : {b.Source} to {b.Destination}");
        sb.AppendLine($"Bus        : {b.BusNumber} ({b.BusType})");
        sb.AppendLine($"Departure  : {b.DepartureTime.ToString("ddd, dd MMM yyyy hh:mm tt", culture)}");
        sb.AppendLine($"Arrival    : {b.ArrivalTime.ToString("ddd, dd MMM yyyy hh:mm tt", culture)}");
        sb.AppendLine("Passengers :");
        foreach (var s in b.Seats)
            sb.AppendLine($"  Seat {s.SeatNumber} - {s.PassengerName}");
        sb.AppendLine($"Total      : ₹{b.TotalAmount.ToString("N0", culture)}");
    }
}
