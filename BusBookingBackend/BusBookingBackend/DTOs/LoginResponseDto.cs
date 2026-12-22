namespace BusBookingBackend.DTO
{
    public class LoginResponseDto
    {
        public bool Success { get; set; }

        public string Message { get; set; } = "";

        public string? UserName { get; set; }
    }
}
