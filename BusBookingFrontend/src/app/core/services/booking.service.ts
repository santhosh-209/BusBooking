import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../api.config';
import { Booking, CreateBookingRequest } from '../models/booking.models';

@Injectable({ providedIn: 'root' })
export class BookingService {
  private http = inject(HttpClient);
  private url = `${API_URL}/bookings`;
  private options = { withCredentials: true };

  create(request: CreateBookingRequest): Observable<Booking> {
    return this.http.post<Booking>(this.url, request, this.options);
  }

  getById(id: number): Observable<Booking> {
    return this.http.get<Booking>(`${this.url}/${id}`, this.options);
  }

  getMine(): Observable<Booking[]> {
    return this.http.get<Booking[]>(`${this.url}/my`, this.options);
  }

  cancel(id: number): Observable<Booking> {
    return this.http.put<Booking>(`${this.url}/${id}/cancel`, {}, this.options);
  }
}

export function describeError(err: HttpErrorResponse): string {
  if (err.status === 0) return 'Cannot reach the server. Check that the backend is running.';
  if (err.status === 401) return 'Please log in to continue.';

  const body = err.error;
  if (body?.message) return body.message;

  if (body?.errors) {
    const first = Object.values(body.errors as Record<string, string[]>)[0];
    if (first?.length) return first[0];
  }
    return body?.title ?? `Something went wrong (error ${err.status}). Please try again.`;
}
