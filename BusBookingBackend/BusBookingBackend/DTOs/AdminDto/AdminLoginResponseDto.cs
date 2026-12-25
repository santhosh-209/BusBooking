namespace BusBookingBackend.DTOs.AdminDto
{
    public class AdminLoginResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public string? AdminName { get; set; }
    }
}