import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Seat, TripDetails } from '../../../core/models/trip.models';
import { BookingService, describeError } from '../../../core/services/booking.service';
import { TripService, getErrorMessage } from '../../../core/services/trip.service';

@Component({
  selector: 'app-booking-form',
  imports: [RouterLink, DatePipe, CurrencyPipe],
  templateUrl: './booking-form.html',
  styleUrl: './booking-form.css',
})
export class BookingForm implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private tripService = inject(TripService);
  private bookingService = inject(BookingService);

  tripId = signal(0);
  trip = signal<TripDetails | null>(null);
  selectedSeats = signal<Seat[]>([]);
  names = signal<Record<number, string>>({});   // seatId -> passenger name

  loading = signal(true);
  error = signal('');
  submitting = signal(false);
  submitError = signal('');
  needsLogin = signal(false);

  backLink = computed(() => (this.tripId() ? ['/trips', this.tripId()] : ['/search']));
  total = computed(() => this.selectedSeats().length * (this.trip()?.fare ?? 0));
  canSubmit = computed(
    () =>
      !this.submitting() &&
      this.selectedSeats().length > 0 &&
      this.selectedSeats().every((s) => (this.names()[s.seatId] ?? '').trim() !== ''),
  );

  ngOnInit() {
    // address looks like /booking/5?seats=31,32  (sent by Member 2's trip details page)
    const tripId = Number(this.route.snapshot.paramMap.get('tripId'));
    const raw = this.route.snapshot.queryParamMap.get('seats') ?? '';
    const seatIds = [...new Set(raw.split(',').map(Number).filter((n) => Number.isInteger(n) && n > 0))];
    this.tripId.set(tripId || 0);

    if (!tripId || seatIds.length === 0) {
      this.fail('No seats selected. Please choose your seats first.');
      return;
    }

    this.tripService.getDetails(tripId).subscribe({
      next: (trip) => {
        this.trip.set(trip);

        if (new Date(trip.departureTime).getTime() <= Date.now()) {
          this.fail('This bus has already departed.');
          return;
        }

        const bySeat = new Map(trip.seats.map((s) => [s.seatId, s] as const));
        const chosen = seatIds.map((id) => bySeat.get(id));
        if (chosen.some((s) => !s)) {
          this.fail('Some of the selected seats are not on this bus.');
          return;
        }

        const seats = chosen as Seat[];
        const taken = seats.filter((s) => s.isBooked);
        if (taken.length > 0) {
          this.fail(`Seat ${taken.map((s) => s.seatNumber).join(', ')} was just booked by someone else. Please choose again.`);
          return;
        }

        this.selectedSeats.set(seats);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => this.fail(getErrorMessage(err)),
    });
  }

  setName(seatId: number, value: string) {
    this.names.update((n) => ({ ...n, [seatId]: value }));
  }

  submit() {
    const trip = this.trip();
    if (!trip || !this.canSubmit()) return;

    this.submitting.set(true);
    this.submitError.set('');
    this.needsLogin.set(false);

    const request = {
      tripId: trip.tripId,
      seats: this.selectedSeats().map((s) => ({
        seatId: s.seatId,
        passengerName: (this.names()[s.seatId] ?? '').trim(),
      })),
    };

    this.bookingService.create(request).subscribe({
      next: (booking) => this.router.navigate(['/booking-confirmation', booking.id]),
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        if (err.status === 401) this.needsLogin.set(true);
        this.submitError.set(describeError(err));
      },
    });
  }

  private fail(message: string) {
    this.error.set(message);
    this.loading.set(false);
  }
}
