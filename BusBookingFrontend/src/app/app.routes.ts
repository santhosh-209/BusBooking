import { Routes } from '@angular/router';
import { Auth } from './auth/auth';

export const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  { path: 'login', component: Auth }
];
