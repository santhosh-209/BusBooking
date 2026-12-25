import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Seat, TripDetails as TripDetailsModel } from '../../../core/models/trip.models';
import { TripService, getErrorMessage } from '../../../core/services/trip.service';

const MAX_SEATS = 6;

@Component({
  selector: 'app-trip-details',
  imports: [RouterLink, DatePipe, CurrencyPipe],
  templateUrl: './trip-details.html',
  styleUrl: './trip-details.css',
})
export class TripDetails implements OnInit, OnDestroy {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private tripService = inject(TripService);
  private timer?: ReturnType<typeof setInterval>;

  readonly maxSeats = MAX_SEATS;

  trip = signal<TripDetailsModel | null>(null);
  loading = signal(true);
  refreshing = signal(false);
  error = signal('');
  notice = signal('');
  selectedIds = signal<number[]>([]);

  selectedSeats = computed(() => {
    const t = this.trip();
    const ids = this.selectedIds();
    return t ? t.seats.filter((s) => ids.includes(s.seatId)) : [];
  });

  total = computed(() => this.selectedSeats().length * (this.trip()?.fare ?? 0));

  occupied = computed(() => {
    const t = this.trip();
    return t && t.totalSeats ? Math.round(((t.totalSeats - t.availableSeats) / t.totalSeats) * 100) : 0;
  });

  ngOnInit() {
    this.load(true);
    this.timer = setInterval(() => this.load(false), 30000);   // keep seat availability fresh
  }

  ngOnDestroy() {
    clearInterval(this.timer);
  }

  load(first: boolean) {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!first) this.refreshing.set(true);

    this.tripService.getDetails(id).subscribe({
      next: (data) => {
        this.trip.set(data);

        // if someone else booked a seat you had selected, un-select it and tell the user
        const taken = new Set(data.seats.filter((s) => s.isBooked).map((s) => s.seatId));
        const before = this.selectedIds();
        const after = before.filter((sid) => !taken.has(sid));
        if (after.length !== before.length) {
          this.selectedIds.set(after);
          this.notice.set('A seat you selected was just booked by someone else.');
        }

        this.error.set('');
        this.loading.set(false);
        this.refreshing.set(false);
      },
      error: (err: HttpErrorResponse) => {
        if (first) this.error.set(getErrorMessage(err));   // ignore failed background refreshes
        this.loading.set(false);
        this.refreshing.set(false);
      },
    });
  }

  isSelected(seatId: number): boolean {
    return this.selectedIds().includes(seatId);
  }

  toggle(seat: Seat) {
    if (seat.isBooked) return;
    const ids = this.selectedIds();

    if (ids.includes(seat.seatId)) {
      this.selectedIds.set(ids.filter((x) => x !== seat.seatId));
      this.notice.set('');
    } else if (ids.length >= MAX_SEATS) {
      this.notice.set(`You can select up to ${MAX_SEATS} seats at a time.`);
    } else {
      this.selectedIds.set([...ids, seat.seatId]);
      this.notice.set('');
    }
  }

  clear() {
    this.selectedIds.set([]);
    this.notice.set('');
  }

  // Rizzwan's booking page reads the ?seats=3,4 part of this address.
  goToBooking() {
    const t = this.trip();
    if (!t || this.selectedIds().length === 0) return;
    this.router.navigate(['/booking', t.tripId], {
      queryParams: { seats: this.selectedIds().join(',') },
    });
  }

  departsIn(): string {
    const t = this.trip();
    if (!t) return '';
    const mins = Math.floor((new Date(t.departureTime).getTime() - Date.now()) / 60000);
    if (mins <= 0) return 'Departed';
    const days = Math.floor(mins / 1440);
    const hours = Math.floor((mins % 1440) / 60);
    if (days > 0) return `${days}d ${hours}h`;
    return hours > 0 ? `${hours}h ${mins % 60}m` : `${mins}m`;
  }

  duration(): string {
    const t = this.trip();
    if (!t) return '';
    const mins = Math.round((new Date(t.arrivalTime).getTime() - new Date(t.departureTime).getTime()) / 60000);
    return `${Math.floor(mins / 60)}h ${mins % 60}m`;
  }
}