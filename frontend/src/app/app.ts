import { HttpErrorResponse } from '@angular/common/http';
import { CurrencyPipe } from '@angular/common';
import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Airport, BookingConfirmation, CabinClass, cabinLabels, FlightApi, FlightOffer, FlightQuery } from './flight-api';
import { flightComparators, FlightSort } from './flight-sort';

type SearchState =
  | { status: 'idle' | 'loading' | 'error' }
  | { status: 'ready'; query: FlightQuery; offers: FlightOffer[] };

function validDate(control: AbstractControl) {
  const value: string = control.value;
  if (!value) return null;
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value) || value.startsWith('0000')) return { date: true };

  const date = new Date(value);
  return Number.isFinite(date.valueOf()) && date.toISOString().slice(0, 10) === value
    ? null
    : { date: true };
}

@Component({
  selector: 'app-root',
  imports: [ReactiveFormsModule, CurrencyPipe],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  private readonly api = inject(FlightApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly airports = signal<Airport[]>([]);
  protected readonly airportStatus = signal<'loading' | 'ready' | 'error'>('loading');
  protected readonly searchState = signal<SearchState>({ status: 'idle' });
  protected readonly selected = signal<{ offer: FlightOffer; query: FlightQuery } | null>(null);
  protected readonly sort = signal<FlightSort>('priceAsc');
  protected readonly cabinLabels = cabinLabels;
  protected readonly cabins = Object.keys(cabinLabels) as CabinClass[];
  protected readonly passengerOptions = [1, 2, 3, 4, 5, 6, 7, 8, 9];

  protected readonly form = this.fb.group({
    origin: ['', Validators.required],
    destination: ['', Validators.required],
    departureDate: ['', [Validators.required, validDate]],
    passengers: [1, [Validators.required, Validators.min(1), Validators.max(9), Validators.pattern(/^[1-9]$/)]],
    cabinClass: this.fb.control<CabinClass>('Economy', [Validators.required, Validators.pattern(/^(Economy|Business|First)$/)]),
  }, {
    validators: (control: AbstractControl) => {
      const { origin, destination } = control.value;
      return origin && origin === destination ? { sameAirport: true } : null;
    },
  });

  protected readonly holder = this.fb.group({
    fullName: ['', (control: AbstractControl<string>) => control.value.trim() ? null : { required: true }],
    email: ['', [Validators.required, Validators.email]],
    documentNumber: [''],
  });
  protected readonly domestic = signal(false);
  protected readonly bookingPending = signal(false);
  protected readonly confirmation = signal<BookingConfirmation | null>(null);
  protected readonly bookingError = signal('');
  protected readonly bookingFieldErrors = signal<Record<string, string[]>>({});

  protected readonly offers = computed(() => {
    const state = this.searchState();
    return state.status === 'ready' ? [...state.offers].sort(flightComparators[this.sort()]) : [];
  });

  constructor() {
    this.loadAirports();
  }

  protected loadAirports() {
    this.airportStatus.set('loading');
    this.api.airports().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (airports) => {
        this.airports.set(airports);
        this.airportStatus.set('ready');
      },
      error: () => this.airportStatus.set('error'),
    });
  }

  protected search() {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.airportStatus() !== 'ready' || this.searchState().status === 'loading' || this.bookingPending()) return;

    const query = this.form.getRawValue();
    this.selected.set(null);
    this.searchState.set({ status: 'loading' });
    this.api.search(query).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (offers) => this.searchState.set({ status: 'ready', query, offers }),
      error: () => this.searchState.set({ status: 'error' }),
    });
  }

  protected selectOffer(offerId: string) {
    const state = this.searchState();
    if (state.status !== 'ready' || this.bookingPending() || this.selected()?.offer.offerId === offerId) return;
    const offer = state.offers.find((entry) => entry.offerId === offerId);
    if (!offer) return;

    const origin = this.airports().find((airport) => airport.iata === offer.origin);
    const destination = this.airports().find((airport) => airport.iata === offer.destination);
    const domestic = origin?.countryCode === destination?.countryCode;
    this.domestic.set(domestic);
    const pattern = domestic ? /^[0-9]{7,9}$/ : /^[A-Za-z0-9]{6,12}$/;
    this.holder.controls.documentNumber.setValidators((control: AbstractControl<string>) =>
      pattern.test(control.value.trim()) ? null : { documentFormat: true },
    );
    this.holder.reset();
    this.confirmation.set(null);
    this.bookingError.set('');
    this.bookingFieldErrors.set({});
    this.selected.set({ offer, query: state.query });
  }

  protected book() {
    const selection = this.selected();
    if (!selection || this.bookingPending() || this.confirmation()) return;

    this.holder.markAllAsTouched();
    this.bookingError.set('');
    this.bookingFieldErrors.set({});
    if (this.holder.invalid) return;

    this.bookingPending.set(true);
    this.api.book(selection.offer.offerId, selection.query, this.holder.getRawValue())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (confirmation) => {
          this.confirmation.set(confirmation);
          this.holder.reset();
          this.bookingPending.set(false);
        },
        error: (error: HttpErrorResponse) => {
          this.bookingFieldErrors.set(error.status === 400 ? error.error?.errors ?? {} : {});
          this.bookingError.set(error.status === 404
            ? 'La oferta ya no está disponible para esta búsqueda. Volvé a buscar vuelos.'
            : 'No se pudo confirmar la reserva. Revisá los datos o volvé a intentar.');
          this.bookingPending.set(false);
        },
      });
  }

  protected setSort(value: string) {
    if (Object.hasOwn(flightComparators, value)) this.sort.set(value as FlightSort);
  }

  protected formatTime(value: string): string {
    // The ISO string already contains the offer's local date, time and offset.
    return `${value.slice(0, 10)} · ${value.slice(11, 16)} (UTC${value.endsWith('Z') ? '+00:00' : value.slice(-6)})`;
  }
}
