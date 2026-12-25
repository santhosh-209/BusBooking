namespace BusBookingBackend.DTOs.UserDto
{
    public class UserLoginResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public string? UserName { get; set; }
    }
}