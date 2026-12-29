using BusBookingBackend.DTOs;

namespace BusBookingBackend.Services;

// High level: "tell the user about X". Every method is safe: it never throws,
// so an email problem can never break registration, booking or cancelling.
public interface INotificationService
{
    Task SendRegistrationAsync(string name, string email);
    Task SendBookingConfirmationAsync(int userId, BookingResponseDto booking);
    Task SendBookingCancellationAsync(int userId, BookingResponseDto booking);
}
