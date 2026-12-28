import { Routes } from '@angular/router';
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
  { path: 'login', component: Auth },            // the only public page

  {
    path: '',
    canActivateChild: [authGuard],
    children: [
      { path: 'search', component: SearchPage },
      { path: 'trips/:id', component: TripDetails },
      { path: 'profile', component: ProfilePage },
      { path: 'booking/:tripId', component: BookingForm },
      { path: 'booking-confirmation/:id', component: BookingConfirmation },
      { path: 'my-bookings', component: BookingHistory },
    ],
  },

  { path: '**', redirectTo: 'login' },           // unknown URLs
];
