namespace BusBookingBackend.Models
{
    public class BookingSeat { 
        public int Id { get; set; }
        public int BookingId { get; set; }
        public Booking? Booking { get; set; }
        public int TripId { get; set; }
        public Trip? Trip { get; set; } 
        public int SeatId { get; set; } 
        public Seat? Seat { get; set; } 
        public string PassengerName { get; set; } = "";
        public bool IsActive { get; set; } = true;
    }
}
