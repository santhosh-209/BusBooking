import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from '../api.config';
import { AdminBus, AdminTrip, NewBus, NewTrip } from '../models/admin.models';

@Injectable({ providedIn: 'root' })
export class AdminService {
  private http = inject(HttpClient);
  private opts = { withCredentials: true };   // send the admin login cookie
  private base = `${API_URL}/admin/fleet`;

  getBuses(): Observable<AdminBus[]> {
    return this.http.get<AdminBus[]>(`${this.base}/buses`, this.opts);
  }

  getTrips(): Observable<AdminTrip[]> {
    return this.http.get<AdminTrip[]>(`${this.base}/trips`, this.opts);
  }

  addBus(bus: NewBus): Observable<{ busId: number }> {
    return this.http.post<{ busId: number }>(`${this.base}/buses`, bus, this.opts);
  }

  addTrip(trip: NewTrip): Observable<{ tripId: number }> {
    return this.http.post<{ tripId: number }>(`${this.base}/trips`, trip, this.opts);
  }

  deleteBus(id: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.base}/buses/${id}`, this.opts);
  }

  deleteTrip(id: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.base}/trips/${id}`, this.opts);
  }
}