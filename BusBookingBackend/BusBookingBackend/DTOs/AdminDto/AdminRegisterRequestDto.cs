using System.ComponentModel.DataAnnotations;

namespace BusBookingBackend.DTOs.AdminDto
{
    public class AdminRegisterRequestDto
    {
        [Required]
        [StringLength(100, MinimumLength = 2)]
        public string Name { get; set; } = "";

        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; } = "";

        [Required]
        [StringLength(100, MinimumLength = 8)]
        public string Password { get; set; } = "";

        [Required]  
        public string SetupCode { get; set; } = "";
    }
}