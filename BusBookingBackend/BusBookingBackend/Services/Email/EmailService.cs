using BusBookingBackend.Models;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace BusBookingBackend.Services;

public class EmailService(IOptions<EmailSettings> options) : IEmailService
{
    private const int TimeoutMs = 15000;

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Host) ||
            string.IsNullOrWhiteSpace(settings.SenderEmail) ||
            string.IsNullOrWhiteSpace(settings.Password))
        {
            throw new InvalidOperationException("EmailSettings Host, SenderEmail, or Password is missing.");
        }

        var host = settings.Host.Trim();

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(settings.SenderName, settings.SenderEmail.Trim()));
        message.To.Add(MailboxAddress.Parse(to.Trim()));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        // Port 587 upgrades a plain connection with STARTTLS; port 465 is encrypted from the first byte.
        var security = settings.Port == 587
            ? SecureSocketOptions.StartTls
            : SecureSocketOptions.SslOnConnect  ;

        using var smtp = new SmtpClient { Timeout = TimeoutMs };
        await smtp.ConnectAsync(host, settings.Port, security);
        await smtp.AuthenticateAsync(settings.SenderEmail.Trim(), settings.Password);
        await smtp.SendAsync(message);
        await smtp.DisconnectAsync(true);
    }
}