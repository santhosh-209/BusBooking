import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Booking } from '../../../core/models/booking.models';
import { BookingService, describeError } from '../../../core/services/booking.service'; 

@Component({
  selector: 'app-booking-confirmation',
  imports: [RouterLink, DatePipe, CurrencyPipe],
  templateUrl: './booking-confirmation.html',
  styleUrl: './booking-confirmation.css',
})
export class BookingConfirmation implements OnInit {
  private route = inject(ActivatedRoute);
  private bookingService = inject(BookingService);

  booking = signal<Booking | null>(null);
  loading = signal(true);
  error = signal('');
  needsLogin = signal(false);

  ngOnInit() {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!id) {
      this.error.set('Booking not found.');
      this.loading.set(false);
      return;
    }

    this.bookingService.getById(id).subscribe({
      next: (b) => {
        this.booking.set(b);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.needsLogin.set(err.status === 401);
        this.error.set(describeError(err));
        this.loading.set(false);
      },
    });
  }
}
