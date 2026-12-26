import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Booking } from '../../../core/models/booking.models';
import { BookingService, describeError } from '../../../core/services/booking.service';

@Component({
  selector: 'app-booking-history',
  imports: [RouterLink, DatePipe, CurrencyPipe],
  templateUrl: './booking-history.html',
  styleUrl: './booking-history.css',
})
export class BookingHistory implements OnInit {
  private bookingService = inject(BookingService);

  bookings = signal<Booking[]>([]);
  loading = signal(true);
  error = signal('');
  needsLogin = signal(false);

  confirmId = signal<number | null>(null);     // booking waiting for "Yes, cancel"
  cancellingId = signal<number | null>(null);  // booking being cancelled right now
  notice = signal('');
  actionError = signal('');

  ngOnInit() {
    this.bookingService.getMine().subscribe({
      next: (list) => {
        this.bookings.set(list);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.needsLogin.set(err.status === 401);
        this.error.set(describeError(err));
        this.loading.set(false);
      },
    });
  }

  // Only confirmed bookings on trips that have not left yet can be cancelled.
  canCancel(b: Booking): boolean {
    return b.status === 'Confirmed' && new Date(b.departureTime).getTime() > Date.now();
  }

  cancel(b: Booking) {
    this.cancellingId.set(b.id);
    this.notice.set('');
    this.actionError.set('');

    this.bookingService.cancel(b.id).subscribe({
      next: (updated) => {
        this.bookings.update((list) => list.map((x) => (x.id === updated.id ? updated : x)));
        this.cancellingId.set(null);
        this.confirmId.set(null);
        this.notice.set(`Booking #${updated.id} was cancelled. Your seats are free again.`);
      },
      error: (err: HttpErrorResponse) => {
        this.cancellingId.set(null);
        this.confirmId.set(null);
        this.actionError.set(describeError(err));
      },
    });
  }
}
