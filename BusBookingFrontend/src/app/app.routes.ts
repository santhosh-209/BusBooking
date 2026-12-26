import { Routes } from '@angular/router';
import { SearchPage } from './features/search/search-page/search-page';
import { TripDetails } from './features/search/trip-details/trip-details';
import { Auth } from './auth/auth';
import { BookingForm } from './features/booking/booking-form/booking-form';
import { BookingConfirmation } from './features/booking/booking-confirmation/booking-confirmation';
import { BookingHistory } from './features/booking/booking-history/booking-history';

export const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },

  // Santhosh: auth
  { path: 'login', component: Auth },
  // Santhosh adds later: register, admin routes, guards

  // Roashan: search (public, no login needed)
  { path: 'search', component: SearchPage },
  { path: 'trips/:id', component: TripDetails },   // :id is the trip number

  // Rizzwan: booking (the API answers 401 when the user is not logged in)
  { path: 'booking/:tripId', component: BookingForm },             // opened from trip details with ?seats=3,4
  { path: 'booking-confirmation/:id', component: BookingConfirmation },
  { path: 'my-bookings', component: BookingHistory },
];
