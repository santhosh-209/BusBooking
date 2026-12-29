namespace BusBookingBackend.Models;

public class EmailSettings
{
    public string Host { get; set; } = "";
    public int Port { get; set; }
    public string SenderEmail { get; set; } = "";
    public string SenderName { get; set; } = "";
    public string Password { get; set; } = "";   // comes from user-secrets, never from a file in Git
}
