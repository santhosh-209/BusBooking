import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../api.config';
import { CurrentUser, ProfileSummary } from '../models/profile.models';

@Injectable({ providedIn: 'root' })
export class ProfileService {
  private http = inject(HttpClient);
  private opts = { withCredentials: true };   // send the login cookie

  getSummary(): Observable<ProfileSummary> {
    return this.http.get<ProfileSummary>(`${API_URL}/profile/summary`, this.opts);
  }

  updateName(name: string): Observable<CurrentUser> {
    return this.http.put<CurrentUser>(`${API_URL}/profile`, { name }, this.opts);
  }

  changePassword(currentPassword: string, newPassword: string): Observable<{ message: string }> {
    return this.http.put<{ message: string }>(
      `${API_URL}/profile/password`,
      { currentPassword, newPassword },
      this.opts,
    );
  }
}

// Turns any backend error into one readable sentence.
export function profileError(err: HttpErrorResponse): string {
  if (err.status === 0) return 'Cannot reach the server. Check that the backend is running.';
  const e = err.error;
  if (e?.message) return e.message;
  if (e?.errors) {
    const first = Object.values(e.errors)[0] as string[] | undefined;
    if (first?.length) return first[0];
  }
  return e?.title ?? 'Something went wrong. Please try again.';
}