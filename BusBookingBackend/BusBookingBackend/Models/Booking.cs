namespace BusBookingBackend.Models
{
    public class Booking { 
        public int Id { get; set; } 
        public int UserId { get; set; } 
        public User? User { get; set; }
        public int TripId { get; set; }
        public Trip? Trip { get; set; }
        public DateTime BookedAt { get; set; }
        public string Status { get; set; } = "Confirmed"; 
        public decimal TotalAmount { get; set; }
        public List<BookingSeat> Seats { get; set; } = [];
    }
}
