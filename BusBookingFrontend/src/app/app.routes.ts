import { Routes } from '@angular/router';
import { SearchPage } from './features/search/search-page/search-page';
import { TripDetails } from './features/search/trip-details/trip-details';
import { Auth } from './auth/auth';

export const routes: Routes = [
  { path: '', redirectTo: 'search', pathMatch: 'full' },

  // Santhosh: auth
  { path: 'login', component: Auth },
  // Santhosh adds later: register, admin routes, guards

  // Roashan: search (public, no login needed)
  { path: 'search', component: SearchPage },
  { path: 'trips/:id', component: TripDetails },   // :id is the trip number

  // Rizzwan adds: booking/:tripId
];