// These mirror the admin DTOs in the C# backend (ASP.NET sends camelCase JSON).

export interface AdminBus {
  id: number;
  busNumber: string;
  type: string;
  totalSeats: number;
  tripCount: number;
}

export interface AdminTrip {
  tripId: number;
  busId: number;
  busNumber: string;
  busType: string;
  source: string;
  destination: string;
  departureTime: string;
  arrivalTime: string;
  fare: number;
  totalSeats: number;
  bookedSeats: number;
  isUpcoming: boolean;
}

export interface NewBus {
  busNumber: string;
  type: string;
  totalSeats: number;
}

export interface NewTrip {
  busId: number;
  source: string;
  destination: string;
  departureTime: string;   // "2026-12-25T21:00"
  arrivalTime: string;
  fare: number;
}