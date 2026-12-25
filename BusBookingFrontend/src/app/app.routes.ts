import { Routes } from '@angular/router';
import { SearchPage } from './features/search/search-page/search-page';
import { TripDetails } from './features/search/trip-details/trip-details';
import { Auth } from './auth/auth';
// import { AddBus } from './admin/add-bus/add-bus';

export const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  { path: 'login', component: Auth },
  { path: 'search', component: SearchPage },
  { path: 'trips/:id', component: TripDetails },
  // { path: 'admin/add-bus', component: AddBus },
];