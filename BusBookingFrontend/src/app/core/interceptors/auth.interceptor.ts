import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, finalize, shareReplay, switchMap, throwError } from 'rxjs';
import { API_URL } from '../api.config';

const USER_REFRESH_URL = `${API_URL}/user/refresh`;
const ADMIN_REFRESH_URL = `${API_URL}/admin/auth/refresh`;

// Shared, so several 401s at once cause only one refresh call
let refresh$: Observable<unknown> | null = null;

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const http = inject(HttpClient);
  const router = inject(Router);
  const request = req.clone({ withCredentials: true });

  return next(request).pipe(
    catchError((error: HttpErrorResponse) => {
      const isAuthCall = /\/(login|register|refresh|logout)$/.test(req.url);
      if (error.status !== 401 || isAuthCall) return throwError(() => error);

      const isAdmin = localStorage.getItem('role') === 'Admin';
      const url = isAdmin ? ADMIN_REFRESH_URL : USER_REFRESH_URL;

      refresh$ ??= http.post(url, {}).pipe(
        finalize(() => (refresh$ = null)),
        shareReplay(1),
      );

      return refresh$.pipe(
        catchError(() => {
          router.navigate(['/login']);
          return throwError(() => error);
        }),
        switchMap(() => next(request)),
      );
    }),
  );
};