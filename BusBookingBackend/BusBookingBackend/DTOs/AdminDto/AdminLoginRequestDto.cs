using System.ComponentModel.DataAnnotations;

namespace BusBookingBackend.DTOs.AdminDto
{
    public class AdminLoginRequestDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required]
        [StringLength(100)]
        public string Password { get; set; } = "";
    }
}