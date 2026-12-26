import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../services/auth.service';

// Put on any route that needs a logged-in user: { path: 'profile', component: ..., canActivate: [authGuard] }
export const authGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  // Ask the backend every time, so an expired login is noticed.
  return auth.refresh().pipe(map((user) => (user ? true : router.createUrlTree(['/login']))));
};