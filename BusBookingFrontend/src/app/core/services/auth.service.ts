import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, of, tap } from 'rxjs';
import { API_URL } from '../api.config';
import { CurrentUser } from '../models/profile.models';

// The login cookie is HttpOnly, so JavaScript cannot read it.
// Instead we ask the backend "who am I?" (GET api/profile/me) and keep the answer here.
@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);

  readonly user = signal<CurrentUser | null>(null);
  readonly ready = signal(false);   // true after the first "who am I?" answer

  readonly isLoggedIn = computed(() => this.user() !== null);
  readonly isAdmin = computed(() => this.user()?.role === 'Admin');

  readonly initials = computed(() => {
    const u = this.user();
    if (!u) return '';
    const parts = u.name.trim().split(/\s+/).filter(Boolean);
    const letters = parts.length > 1 ? parts[0][0] + parts[1][0] : (parts[0] ?? u.email).slice(0, 2);
    return letters.toUpperCase();
  });

  // Call after login and on app start. A 401 simply means "not logged in".
  refresh(): Observable<CurrentUser | null> {
    return this.http.get<CurrentUser>(`${API_URL}/profile/me`, { withCredentials: true }).pipe(
      catchError((err) => {
  if (err.status !== 401) console.error('Could not check login', err);
  return of(null);
}),
      tap((u) => {
        this.user.set(u);
        this.ready.set(true);
      }),
    );
  }

  clear() {
    this.user.set(null);
  }

  logout() {
    const url = this.isAdmin() ? `${API_URL}/admin/auth/logout` : `${API_URL}/user/logout`;
    this.http
      .post(url, {}, { withCredentials: true })
      .pipe(catchError(() => of(null)))
      .subscribe(() => {
        this.clear();
        this.router.navigate(['/login']);
      });
  }
}