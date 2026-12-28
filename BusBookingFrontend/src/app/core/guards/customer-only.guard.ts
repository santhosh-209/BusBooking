import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthService } from '../services/auth.service';

// Visitors and customers pass. Admins are sent back to their dashboard.
export const customerOnlyGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth.refresh().pipe(
    map((user) => (user?.role === 'Admin' ? router.createUrlTree(['/admin']) : true)),
  );
};