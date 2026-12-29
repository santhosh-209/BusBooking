using BusBookingBackend.Data;
using BusBookingBackend.DTOs;
using Microsoft.EntityFrameworkCore;
namespace BusBookingBackend.Services;
public class NotificationService(IEmailService emailService, AppDbContext db, ILogger<NotificationService> logger)
    : INotificationService
{
    private record Contact(string Name, string Email);

    public Task SendRegistrationAsync(string name, string email)
    {
        var (subject, body) = EmailTemplateBuilder.Registration(name);
        return SendSafelyAsync(email, subject, body, "registration");
    }

    public async Task SendBookingConfirmationAsync(int userId, BookingResponseDto booking)
    {
        var user = await FindUserAsync(userId);
        if (user is null) return;

        var (subject, body) = EmailTemplateBuilder.BookingConfirmation(user.Name, booking);
        await SendSafelyAsync(user.Email, subject, body, $"confirmation for booking {booking.Id}");
    }

    public async Task SendBookingCancellationAsync(int userId, BookingResponseDto booking)
    {
        var user = await FindUserAsync(userId);
        if (user is null) return;

        var (subject, body) = EmailTemplateBuilder.BookingCancellation(user.Name, booking);
        await SendSafelyAsync(user.Email, subject, body, $"cancellation for booking {booking.Id}");
    }

    private async Task<Contact?> FindUserAsync(int userId)
    {
        try
        {
            var contact = await db.Users.AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new Contact(u.Name, u.Email))
                .FirstOrDefaultAsync();

            if (contact is null || string.IsNullOrWhiteSpace(contact.Email))
                logger.LogWarning("No email address found for user {UserId}, email skipped", userId);

            return string.IsNullOrWhiteSpace(contact?.Email) ? null : contact;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not look up the email address of user {UserId}", userId);
            return null;
        }
    }

    private async Task SendSafelyAsync(string to, string subject, string body, string kind)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(to))
            {
                logger.LogWarning("Email skipped ({Kind}): recipient address is empty.", kind);
                return;
            }

            await emailService.SendEmailAsync(to, subject, body);
            logger.LogInformation("Email sent: {Kind}", kind);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Email failed: {Kind} | Reason: {Message}", kind, ex.Message);
        }
    }
}