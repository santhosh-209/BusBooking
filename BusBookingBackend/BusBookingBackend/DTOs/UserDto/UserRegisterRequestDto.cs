using System.ComponentModel.DataAnnotations;

namespace BusBookingBackend.DTOs.UserDto
{
    public class UserRegisterRequestDto
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required]
        [StringLength(100, MinimumLength = 8)]
        public string Password { get; set; } = "";
    }
}