import { Routes } from '@angular/router';
import { adminGuard } from './core/guards/admin.guard';
import { customerOnlyGuard } from './core/guards/customer-only.guard';
import { AdminDashboard } from './features/admin/admin-dashboard/admin-dashboard';
import { SearchPage } from './features/search/search-page/search-page';
import { TripDetails } from './features/search/trip-details/trip-details';
import { Auth } from './auth/auth';
import { ProfilePage } from './features/profile/profile-page/profile-page';
import { authGuard } from './core/guards/auth.guard';
import { BookingForm } from './features/booking/booking-form/booking-form';
import { BookingConfirmation } from './features/booking/booking-confirmation/booking-confirmation';
import { BookingHistory } from './features/booking/booking-history/booking-history';

export const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  { path: 'login', component: Auth },
  { path: 'search', component: SearchPage },
  { path: 'trips/:id', component: TripDetails }, // :id is the trip number
  { path: 'profile', component: ProfilePage, canActivate: [authGuard] },

  // Rizzwan: booking (the API answers 401 when the user is not logged in)
  { path: 'booking/:tripId', component: BookingForm, canActivate: [customerOnlyGuard] }, // opened from trip details with ?seats=3,4
  { path: 'booking-confirmation/:id', component: BookingConfirmation, canActivate: [customerOnlyGuard] },
  { path: 'my-bookings', component: BookingHistory, canActivate: [customerOnlyGuard] },
  { path: 'admin', component: AdminDashboard, canActivate: [adminGuard] },
  // { path: 'admin/add-bus', component: AddBus },
];