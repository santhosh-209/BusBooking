import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { TripSearchResult } from '../../../core/models/trip.models';
import { TripService, getErrorMessage } from '../../../core/services/trip.service';

type SortKey = 'time' | 'fare' | 'seats';
type TimeBand = '' | 'morning' | 'afternoon' | 'evening' | 'night';

// which part of the day a departure hour belongs to
function bandOf(hour: number): TimeBand {
  if (hour >= 5 && hour < 12) return 'morning';
  if (hour >= 12 && hour < 17) return 'afternoon';
  if (hour >= 17 && hour < 21) return 'evening';
  return 'night';
}

@Component({
  selector: 'app-search-page',
  imports: [FormsModule, RouterLink, DatePipe, CurrencyPipe],
  templateUrl: './search-page.html',
  styleUrl: './search-page.css',
})
export class SearchPage implements OnInit, OnDestroy {
  private tripService = inject(TripService);
  private searchSub?: Subscription;                       // lets us cancel an old request
  private timer?: ReturnType<typeof setTimeout>;          // used for the typing delay

  // form fields (all optional)
  source = '';
  destination = '';
  date = '';
  today = this.toDateString(new Date());

  // data from the backend
  sources = signal<string[]>([]);
  destinations = signal<string[]>([]);
  results = signal<TripSearchResult[]>([]);
  loading = signal(false);
  error = signal('');

  // filters: they only change what is shown, no new API call
  sortBy = signal<SortKey>('time');
  typeFilter = signal('');
  timeFilter = signal<TimeBand>('');
  maxFare = signal<number | null>(null);
  onlyAvailable = signal(false);

  bands: { key: TimeBand; label: string }[] = [
    { key: 'morning', label: 'Morning' },
    { key: 'afternoon', label: 'Afternoon' },
    { key: 'evening', label: 'Evening' },
    { key: 'night', label: 'Night' },
  ];

  busTypes = computed(() => [...new Set(this.results().map((r) => r.busType))]);
  fareMin = computed(() => (this.results().length ? Math.min(...this.results().map((r) => r.fare)) : 0));
  fareMax = computed(() => (this.results().length ? Math.max(...this.results().map((r) => r.fare)) : 0));

  activeFilters = computed(
    () => !!this.typeFilter() || !!this.timeFilter() || this.maxFare() !== null || this.onlyAvailable(),
  );

  // computed() re-runs by itself whenever a signal it reads changes
  visibleResults = computed(() => {
    const type = this.typeFilter();
    const band = this.timeFilter();
    const maxFare = this.maxFare();
    const onlyAvailable = this.onlyAvailable();

    const list = this.results().filter(
      (r) =>
        (!type || r.busType === type) &&
        (!band || bandOf(new Date(r.departureTime).getHours()) === band) &&
        (maxFare === null || r.fare <= maxFare) &&
        (!onlyAvailable || r.availableSeats > 0),
    );

    const sort = this.sortBy();
    return [...list].sort((a, b) =>
      sort === 'fare' ? a.fare - b.fare
      : sort === 'seats' ? b.availableSeats - a.availableSeats
      : a.departureTime.localeCompare(b.departureTime),
    );
  });

  ngOnInit() {
    this.tripService.getSources().subscribe({ next: (l) => this.sources.set(l), error: () => {} });

    // restore the last search, so "Back to search" keeps your place
    try {
      const saved = JSON.parse(sessionStorage.getItem('lastSearch') ?? 'null');
      if (saved) {
        this.source = saved.source ?? '';
        this.destination = saved.destination ?? '';
        this.date = saved.date && saved.date >= this.today ? saved.date : '';
      }
    } catch {
      /* ignore broken saved data */
    }

    this.loadDestinations(this.source);
    this.onSearch();   // with empty fields this lists every upcoming bus
  }

  ngOnDestroy() {
    clearTimeout(this.timer);
    this.searchSub?.unsubscribe();
  }

  // ---------- form events ----------

  onSourceChange(value: string) {
    this.source = value;
    // refresh the "To" suggestions only when the source is a complete, known city
    const known = this.sources().find((s) => s.toLowerCase() === value.trim().toLowerCase());
    if (known || !value.trim()) this.loadDestinations(known ?? '');
    this.queueSearch();
  }

  onDestinationChange(value: string) {
    this.destination = value;
    this.queueSearch();
  }

  onDateChange(value: string) {
    this.date = value;
    this.onSearch();
  }

  setDate(daysFromToday: number | null) {
    if (daysFromToday === null) {
      this.date = '';
    } else {
      const d = new Date();
      d.setDate(d.getDate() + daysFromToday);
      this.date = this.toDateString(d);
    }
    this.onSearch();
  }

  isDate(daysFromToday: number | null): boolean {
    if (daysFromToday === null) return this.date === '';
    const d = new Date();
    d.setDate(d.getDate() + daysFromToday);
    return this.date === this.toDateString(d);
  }

  swap() {
    [this.source, this.destination] = [this.destination, this.source];
    this.loadDestinations(this.source);
    this.onSearch();
  }

  clearAll() {
    this.source = '';
    this.destination = '';
    this.date = '';
    this.loadDestinations('');
    this.onSearch();
  }

  hasQuery(): boolean {
    return !!(this.source.trim() || this.destination.trim() || this.date);
  }

  // waits 400 ms after the last keystroke, so we don't call the API on every letter
  private queueSearch() {
    clearTimeout(this.timer);
    this.timer = setTimeout(() => this.onSearch(), 400);
  }

  private loadDestinations(source: string) {
    this.tripService.getDestinations(source).subscribe({
      next: (l) => this.destinations.set(l),
      error: () => {},
    });
  }

  // ---------- searching ----------

  onSearch() {
    clearTimeout(this.timer);
    this.error.set('');

    const s = this.source.trim();
    const d = this.destination.trim();
    if (s && d && s.toLowerCase() === d.toLowerCase()) {
      this.error.set('Source and destination cannot be the same.');
      return;
    }

    this.loading.set(true);
    this.searchSub?.unsubscribe();   // ignore the answer of an older, slower request
    this.searchSub = this.tripService.search(s, d, this.date).subscribe({
      next: (data) => {
        this.results.set(data);
        this.resetFilters();
        this.loading.set(false);
        sessionStorage.setItem('lastSearch', JSON.stringify({ source: s, destination: d, date: this.date }));
      },
      error: (err: HttpErrorResponse) => {
        this.results.set([]);
        this.error.set(getErrorMessage(err));
        this.loading.set(false);
      },
    });
  }

  // ---------- filters ----------

  resetFilters() {
    this.typeFilter.set('');
    this.timeFilter.set('');
    this.maxFare.set(null);
    this.onlyAvailable.set(false);
  }

  toggleType(type: string) {
    this.typeFilter.set(this.typeFilter() === type ? '' : type);
  }

  toggleBand(band: TimeBand) {
    this.timeFilter.set(this.timeFilter() === band ? '' : band);
  }

  // ---------- helpers used by the template ----------

  duration(t: TripSearchResult): string {
    const mins = Math.round((new Date(t.arrivalTime).getTime() - new Date(t.departureTime).getTime()) / 60000);
    return `${Math.floor(mins / 60)}h ${mins % 60}m`;
  }

  occupied(t: TripSearchResult): number {
    return t.totalSeats ? Math.round(((t.totalSeats - t.availableSeats) / t.totalSeats) * 100) : 0;
  }

  // builds "2026-12-25" from local time (toISOString would use UTC and can give yesterday in India)
  private toDateString(d: Date): string {
    const month = String(d.getMonth() + 1).padStart(2, '0');
    const day = String(d.getDate()).padStart(2, '0');
    return `${d.getFullYear()}-${month}-${day}`;
  }
}