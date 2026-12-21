namespace BusBookingBackend.Models
{
    public class Bus { 
        public int Id { get; set; }
        public string BusNumber { get; set; } = ""; 
        public string Type { get; set; } = ""; 
        public List<Seat> Seats { get; set; } = []; }
}
