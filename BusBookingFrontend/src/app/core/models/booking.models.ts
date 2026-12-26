// These mirror CreateBookingDto and BookingResponseDto in the C# backend.
// ASP.NET sends JSON in camelCase, so TripId becomes tripId.

export interface BookingSeat {
  seatId: number;
  seatNumber: string;
  passengerName: string;
  isActive: boolean;
}

export interface Booking {
  id: number;
  tripId: number;
  source: string;
  destination: string;
  busNumber: string;
  busType: string;
  departureTime: string;
  arrivalTime: string;
  bookedAt: string;
  status: string;
  totalAmount: number;
  seats: BookingSeat[];
}

export interface CreateBookingRequest {
  tripId: number;
  seats: { seatId: number; passengerName: string }[];
}
