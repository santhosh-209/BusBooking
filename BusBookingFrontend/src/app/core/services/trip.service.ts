import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../api.config';
import { TripDetails, TripSearchResult } from '../models/trip.models';

@Injectable({ providedIn: 'root' })
export class TripService {
  private http = inject(HttpClient);

  // Every filter is optional. An empty one is simply not sent.
  search(source = '', destination = '', date = ''): Observable<TripSearchResult[]> {
    let params = new HttpParams();
    if (source.trim()) params = params.set('source', source.trim());
    if (destination.trim()) params = params.set('destination', destination.trim());
    if (date) params = params.set('date', date);
    return this.http.get<TripSearchResult[]>(`${API_URL}/trips/search`, { params });
  }

  getDetails(id: number): Observable<TripDetails> {
    return this.http.get<TripDetails>(`${API_URL}/trips/${id}`);
  }

  getSources(): Observable<string[]> {
    return this.http.get<string[]>(`${API_URL}/trips/sources`);
  }

  // cities reachable from this source (all cities if source is empty)
  getDestinations(source = ''): Observable<string[]> {
    let params = new HttpParams();
    if (source.trim()) params = params.set('source', source.trim());
    return this.http.get<string[]>(`${API_URL}/trips/destinations`, { params });
  }

  getLocations(): Observable<string[]> {
    return this.http.get<string[]>(`${API_URL}/trips/locations`);
  }
}

export function getErrorMessage(err: HttpErrorResponse): string {
  if (err.status === 0) {
    return 'Cannot reach the server. Check that the backend is running.';
  }
  return err.error?.message ?? err.error?.title ?? 'Something went wrong. Please try again.';
}