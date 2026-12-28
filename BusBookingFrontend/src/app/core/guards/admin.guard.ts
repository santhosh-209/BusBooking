import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../services/auth.service';

// Only a logged-in admin may open the route. Everyone else is sent to the login page.
export const adminGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth.refresh().pipe(
    map((user) => (user?.role === 'Admin' ? true : router.createUrlTree(['/login']))),
  );
};