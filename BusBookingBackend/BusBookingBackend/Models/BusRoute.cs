namespace BusBookingBackend.Models
{
    // Named BusRoute to avoid a clash with ASP.NET's own Route class
    public class BusRoute {
        public int Id { get; set; } 
        public string Source { get; set; } = "";
        public string Destination { get; set; } = ""; }

}
