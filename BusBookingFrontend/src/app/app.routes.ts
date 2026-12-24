import { Routes } from '@angular/router';
import { SearchPage } from './features/search/search-page/search-page';
import { TripDetails } from './features/search/trip-details/trip-details';

export const routes: Routes = [
  { path: '', redirectTo: 'search', pathMatch: 'full' },
  { path: 'search', component: SearchPage },
  { path: 'trips/:id', component: TripDetails },   // :id is the trip number
  // Santhosh adds: login, register
  // Rizzwan adds:  booking/:tripId
];