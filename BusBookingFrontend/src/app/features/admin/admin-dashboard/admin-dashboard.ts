import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AdminBus, AdminTrip } from '../../../core/models/admin.models';
import { AdminService } from '../../../core/services/admin.service';
import { AuthService } from '../../../core/services/auth.service';
import { profileError } from '../../../core/services/profile.service';

const BUS_TYPES = ['AC Sleeper', 'Non-AC Sleeper', 'AC Seater', 'Non-AC Seater', 'Volvo Multi-Axle'];

@Component({
  selector: 'app-admin-dashboard',
  imports: [FormsModule, RouterLink, DatePipe, CurrencyPipe],
  templateUrl: './admin-dashboard.html',
  styleUrl: './admin-dashboard.css',
})
export class AdminDashboard implements OnInit {
  protected auth = inject(AuthService);
  private admin = inject(AdminService);
  private router = inject(Router);

  readonly busTypes = BUS_TYPES;
  readonly seatPresets = [20, 30, 40, 50];
  readonly durations = [4, 6, 8, 10, 12];
  readonly nowInput = this.toLocalInput(new Date());   // earliest allowed departure

  // ---------- data ----------
  buses = signal<AdminBus[]>([]);
  trips = signal<AdminTrip[]>([]);
  loading = signal(true);
  loadError = signal('');

  // ---------- add bus form ----------
  busNumber = signal('');
  busType = signal(BUS_TYPES[0]);
  totalSeats = signal(30);
  savingBus = signal(false);
  busMsg = signal('');
  busErr = signal('');
  seatPreview = computed(() => Array.from({ length: this.totalSeats() }, (_, i) => i + 1));

  // ---------- add trip form ----------
  tripBusId = signal<number | null>(null);
  source = signal('');
  destination = signal('');
  departure = signal('');
  arrival = signal('');
  fare = signal<number | null>(null);
  savingTrip = signal(false);
  tripMsg = signal('');
  tripErr = signal('');

  // city suggestions come from the routes that already exist
  cities = computed(() =>
    [...new Set(this.trips().flatMap((t) => [t.source, t.destination]))].sort(),
  );

  selectedBus = computed(() => this.buses().find((b) => b.id === this.tripBusId()) ?? null);

  // live preview of what customers will see
  tripSummary = computed(() => {
    const s = this.source().trim();
    const d = this.destination().trim();
    const dep = this.departure();
    const arr = this.arrival();
    if (!s || !d || !dep || !arr) return null;
    const mins = Math.round((new Date(arr).getTime() - new Date(dep).getTime()) / 60000);
    return { route: `${s} → ${d}`, dep, arr, mins, duration: mins > 0 ? this.durationText(mins) : '' };
  });

  // ---------- lists ----------
  listTab = signal<'trips' | 'buses'>('trips');
  tripFilter = signal<'upcoming' | 'departed' | 'all'>('upcoming');
  search = signal('');
  confirmTrip = signal<number | null>(null);
  confirmBus = signal<number | null>(null);
  listMsg = signal('');
  listErr = signal('');

  upcomingCount = computed(() => this.trips().filter((t) => t.isUpcoming).length);
  departedCount = computed(() => this.trips().filter((t) => !t.isUpcoming).length);
  totalBuses = computed(() => this.buses().length);

  occupancy = computed(() => {
    const up = this.trips().filter((t) => t.isUpcoming);
    const capacity = up.reduce((sum, t) => sum + t.totalSeats, 0);
    const booked = up.reduce((sum, t) => sum + t.bookedSeats, 0);
    return { booked, capacity, percent: capacity ? Math.round((booked / capacity) * 100) : 0 };
  });

  visibleTrips = computed(() => {
    const filter = this.tripFilter();
    const q = this.search().trim().toLowerCase();

    const list = this.trips().filter(
      (t) =>
        (filter === 'all' || (filter === 'upcoming') === t.isUpcoming) &&
        (!q || `${t.source} ${t.destination} ${t.busNumber} ${t.busType}`.toLowerCase().includes(q)),
    );

    // upcoming: soonest first; departed and "all": newest first
    return [...list].sort((a, b) =>
      filter === 'upcoming'
        ? a.departureTime.localeCompare(b.departureTime)
        : b.departureTime.localeCompare(a.departureTime),
    );
  });

  visibleBuses = computed(() => {
    const q = this.search().trim().toLowerCase();
    return this.buses().filter((b) => !q || `${b.busNumber} ${b.type}`.toLowerCase().includes(q));
  });

  ngOnInit() {
    this.loadAll();
  }

  // ---------- loading ----------

  loadAll() {
    this.loading.set(true);
    this.loadError.set('');
    this.loadBuses();
    this.loadTrips();
  }

  private loadBuses(after?: () => void) {
    this.admin.getBuses().subscribe({
      next: (list) => {
        this.buses.set(list);
        this.loading.set(false);
        after?.();
      },
      error: (err: HttpErrorResponse) => this.onLoadError(err),
    });
  }

  private loadTrips() {
    this.admin.getTrips().subscribe({
      next: (list) => this.trips.set(list),
      error: (err: HttpErrorResponse) => this.onLoadError(err),
    });
  }

  private onLoadError(err: HttpErrorResponse) {
    if (this.sessionExpired(err)) return;
    this.loadError.set(profileError(err));
    this.loading.set(false);
  }

  // 401 or 403 means "not an admin any more": go back to the login page.
  private sessionExpired(err: HttpErrorResponse): boolean {
    if (err.status === 401 || err.status === 403) {
      this.auth.clear();
      this.router.navigate(['/login']);
      return true;
    }
    return false;
  }

  // ---------- add bus ----------

  setSeats(raw: unknown) {
    if (raw === '' || raw === null) return;   // the box is being retyped
    const n = Math.floor(Number(raw));
    this.totalSeats.set(Number.isNaN(n) ? 1 : Math.min(60, Math.max(1, n)));
  }

  bumpSeats(step: number) {
    this.setSeats(this.totalSeats() + step);
  }

  addBus() {
    this.busMsg.set('');
    this.busErr.set('');

    const number = this.busNumber().replace(/\s+/g, '').toUpperCase();
    if (number.length < 4) {
      this.busErr.set('Enter the bus number, for example TN01AB1234.');
      return;
    }

    this.savingBus.set(true);
    this.admin.addBus({ busNumber: number, type: this.busType(), totalSeats: this.totalSeats() }).subscribe({
      next: (res) => {
        this.busMsg.set(`Bus ${number} added with ${this.totalSeats()} seats.`);
        this.busNumber.set('');
        this.savingBus.set(false);
        // refresh the list, then pick the new bus in the trip form
        this.loadBuses(() => this.tripBusId.set(res.busId));
      },
      error: (err: HttpErrorResponse) => {
        this.savingBus.set(false);
        if (!this.sessionExpired(err)) this.busErr.set(profileError(err));
      },
    });
  }

  // ---------- add trip ----------

  swapCities() {
    const s = this.source();
    this.source.set(this.destination());
    this.destination.set(s);
  }

  setDuration(hours: number) {
    this.tripErr.set('');
    const dep = this.departure();
    if (!dep) {
      this.tripErr.set('Pick the departure time first.');
      return;
    }
    this.arrival.set(this.toLocalInput(new Date(new Date(dep).getTime() + hours * 3600000)));
  }

  addTrip() {
    this.tripMsg.set('');
    this.tripErr.set('');

    const busId = this.tripBusId();
    const source = this.source().trim();
    const destination = this.destination().trim();
    const dep = this.departure();
    const arr = this.arrival();
    const fare = this.fare();

    if (busId === null) return this.tripErr.set('Select a bus.');
    if (!source || !destination) return this.tripErr.set('Enter both the source and the destination.');
    if (source.toLowerCase() === destination.toLowerCase())
      return this.tripErr.set('Source and destination cannot be the same.');
    if (!dep || !arr) return this.tripErr.set('Pick the departure and arrival times.');

    const depMs = new Date(dep).getTime();
    const arrMs = new Date(arr).getTime();
    if (depMs <= Date.now()) return this.tripErr.set('Departure must be in the future.');
    if (arrMs <= depMs) return this.tripErr.set('Arrival must be after departure.');
    if (arrMs - depMs > 48 * 3600000) return this.tripErr.set('A trip cannot be longer than 48 hours.');
    if (fare === null || fare <= 0) return this.tripErr.set('Enter a fare greater than zero.');

    this.savingTrip.set(true);
    this.admin
      .addTrip({ busId, source, destination, departureTime: dep, arrivalTime: arr, fare })
      .subscribe({
        next: () => {
          this.tripMsg.set(`Trip added: ${source} → ${destination}. Customers can search it now.`);
          // keep bus, cities and fare so several trips are quick to enter
          this.departure.set('');
          this.arrival.set('');
          this.savingTrip.set(false);
          this.loadTrips();
          this.loadBuses();
        },
        error: (err: HttpErrorResponse) => {
          this.savingTrip.set(false);
          if (!this.sessionExpired(err)) this.tripErr.set(profileError(err));
        },
      });
  }

  // ---------- manage lists ----------

  setTab(tab: 'trips' | 'buses') {
    this.listTab.set(tab);
    this.confirmTrip.set(null);
    this.confirmBus.set(null);
  }

  deleteTrip(id: number) {
    this.listMsg.set('');
    this.listErr.set('');
    this.admin.deleteTrip(id).subscribe({
      next: (res) => {
        this.confirmTrip.set(null);
        this.listMsg.set(res.message);
        this.loadTrips();
        this.loadBuses();
      },
      error: (err: HttpErrorResponse) => {
        this.confirmTrip.set(null);
        if (!this.sessionExpired(err)) this.listErr.set(profileError(err));
      },
    });
  }

  deleteBus(id: number) {
    this.listMsg.set('');
    this.listErr.set('');
    this.admin.deleteBus(id).subscribe({
      next: (res) => {
        this.confirmBus.set(null);
        if (this.tripBusId() === id) this.tripBusId.set(null);
        this.listMsg.set(res.message);
        this.loadBuses();
      },
      error: (err: HttpErrorResponse) => {
        this.confirmBus.set(null);
        if (!this.sessionExpired(err)) this.listErr.set(profileError(err));
      },
    });
  }

  // ---------- helpers used by the template ----------

  percent(t: AdminTrip): number {
    return t.totalSeats ? Math.round((t.bookedSeats / t.totalSeats) * 100) : 0;
  }

  durationText(mins: number): string {
    return `${Math.floor(mins / 60)}h ${mins % 60}m`;
  }

  // "2026-12-25T21:00" in local time, the format <input type="datetime-local"> uses
  private toLocalInput(d: Date): string {
    const p = (n: number) => String(n).padStart(2, '0');
    return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}T${p(d.getHours())}:${p(d.getMinutes())}`;
  }
}