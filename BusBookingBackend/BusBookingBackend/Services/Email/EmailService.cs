using BusBookingBackend.Models;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace BusBookingBackend.Services;

public class EmailService(IOptions<EmailSettings> options) : IEmailService
{
    public async Task SendEmailAsync(string to, string subject, string body)
    {
        // Read the settings here, not in the constructor, so a missing password
        // only fails the email and never stops a booking or registration.
        var settings = options.Value;

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(settings.SenderName, settings.SenderEmail));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var smtp = new SmtpClient { Timeout = 15000 };   // 15 seconds, so a blocked network cannot hang a request
        await smtp.ConnectAsync(settings.Host, settings.Port, SecureSocketOptions.StartTls);
        await smtp.AuthenticateAsync(settings.SenderEmail, settings.Password);
        await smtp.SendAsync(message);
        await smtp.DisconnectAsync(true);
    }
}
