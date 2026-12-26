// These mirror the DTOs in DTOs/Profile/ProfileDtos.cs. ASP.NET sends camelCase JSON.

export interface CurrentUser {
  id: number;
  name: string;
  email: string;
  role: string;            // "User" or "Admin"
}

export interface ProfileStats {
  totalBookings: number;
  upcomingTrips: number;
  completedTrips: number;
  cancelledBookings: number;
  seatsBooked: number;
  totalSpent: number;
}

export interface NextTrip {
  bookingId: number;
  tripId: number;
  source: string;
  destination: string;
  departureTime: string;
  arrivalTime: string;
  busNumber: string;
  busType: string;
  seatNumbers: string[];
}

export interface RecentBooking {
  bookingId: number;
  tripId: number;
  source: string;
  destination: string;
  departureTime: string;
  status: 'Upcoming' | 'Completed' | 'Cancelled';
  totalAmount: number;
  seatCount: number;
}

export interface TopRoute {
  source: string;
  destination: string;
  count: number;
}

export interface ProfileSummary {
  stats: ProfileStats;
  nextTrip: NextTrip | null;
  recentBookings: RecentBooking[];
  topRoutes: TopRoute[];
}