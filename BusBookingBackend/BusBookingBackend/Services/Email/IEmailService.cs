namespace BusBookingBackend.Services;

// Low level: sends one email. It knows nothing about bookings or users.
public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
}
