// These mirror TripSearchResultDto, SeatDto and TripDetailsDto in the C# backend.
// ASP.NET sends JSON in camelCase, so TripId becomes tripId.

export interface TripSearchResult {
  tripId: number;
  busNumber: string;
  busType: string;
  source: string;
  destination: string;
  departureTime: string;   // dates arrive as text like "2026-12-25T21:00:00"
  arrivalTime: string;
  fare: number;
  totalSeats: number;
  availableSeats: number;
}

export interface Seat {
  seatId: number;
  seatNumber: string;
  isBooked: boolean;
}

export interface TripDetails extends TripSearchResult {
  seats: Seat[];
}