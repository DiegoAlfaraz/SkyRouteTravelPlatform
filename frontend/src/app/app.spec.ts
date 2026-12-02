import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { App } from './app';
import { BookingConfirmation, BookingHolder, FlightOffer, FlightQuery } from './flight-api';

function renderBookingApp() {
  const fixture = TestBed.createComponent(App);
  TestBed.inject(HttpTestingController).expectOne('/api/airports').flush([
    { iata: 'AEP', city: 'Buenos Aires', countryCode: 'AR' },
    { iata: 'COR', city: 'Córdoba', countryCode: 'AR' },
    { iata: 'GRU', city: 'São Paulo', countryCode: 'BR' },
  ]);
  fixture.detectChanges();
  return fixture;
}

function control<T extends HTMLInputElement | HTMLSelectElement>(fixture: ComponentFixture<App>, name: string): T {
  const root: HTMLElement = fixture.nativeElement;
  return root.querySelector<T>(`[formControlName="${name}"]`)!;
}

function selectFlight(fixture: ComponentFixture<App>, destination: string, offerId: string) {
  const root: HTMLElement = fixture.nativeElement;
  const query: FlightQuery = {
    origin: 'AEP', destination, departureDate: '2030-06-15', passengers: 1, cabinClass: 'Economy',
  };
  for (const name of ['origin', 'destination'] as const) {
    const select = control<HTMLSelectElement>(fixture, name);
    select.value = query[name];
    select.dispatchEvent(new Event('change'));
  }
  const date = control<HTMLInputElement>(fixture, 'departureDate');
  date.value = query.departureDate;
  date.dispatchEvent(new Event('input'));
  root.querySelector<HTMLButtonElement>('form button[type="submit"]')!.click();

  const offer: FlightOffer = {
    offerId, origin: query.origin, destination, cabinClass: query.cabinClass,
    provider: 'SkyRoute', flightNumber: 'SR123',
    departure: '2030-06-15T10:00:00-03:00', arrival: '2030-06-15T13:00:00-03:00',
    durationMinutes: 180, currency: 'USD', pricePerPassenger: 100, totalPrice: 100,
  };
  TestBed.inject(HttpTestingController).expectOne(
    (request) => request.method === 'GET' && request.url === '/api/flights',
  ).flush([offer]);
  fixture.detectChanges();
  root.querySelector<HTMLButtonElement>('section[aria-labelledby="results-title"] article button')!.click();
  fixture.detectChanges();
  return query;
}

function fillHolder(fixture: ComponentFixture<App>, holder: BookingHolder) {
  for (const [name, value] of Object.entries(holder)) {
    const input = control<HTMLInputElement>(fixture, name);
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }
}

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    TestBed.inject(HttpTestingController).expectOne('/api/airports').flush([]);
    expect(app).toBeTruthy();
  });

  it('should render title', async () => {
    const fixture = TestBed.createComponent(App);
    TestBed.inject(HttpTestingController).expectOne('/api/airports').flush([]);
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain('Buscá tu próximo vuelo');
  });

  it('retries a failed booking with the same holder and offer', () => {
    const fixture = renderBookingApp();
    const root: HTMLElement = fixture.nativeElement;
    const http = TestBed.inject(HttpTestingController);
    const query = selectFlight(fixture, 'COR', 'domestic-offer');
    const holder = { fullName: 'Ana Pérez', email: 'ana@example.com', documentNumber: '01234567' };
    fillHolder(fixture, holder);
    const submit = root.querySelector<HTMLButtonElement>('.holder-form button[type="submit"]')!;

    submit.click();
    const first = http.expectOne({ method: 'POST', url: '/api/bookings' });
    expect(first.request.body).toEqual({ offerId: 'domestic-offer', query, holder });
    first.flush({}, { status: 500, statusText: 'Internal Server Error' });
    fixture.detectChanges();

    expect(root.querySelector('.holder-form [role="alert"]')?.textContent).toContain('No se pudo confirmar la reserva');
    for (const [name, value] of Object.entries(holder)) {
      expect(control<HTMLInputElement>(fixture, name).value).toBe(value);
    }
    expect(submit.disabled).toBe(false);

    submit.click();
    const retry = http.expectOne({ method: 'POST', url: '/api/bookings' });
    expect(retry.request.body).toEqual(first.request.body);
    const confirmation: BookingConfirmation = {
      reference: 'SR-123', currency: 'USD', pricePerPassenger: 100, passengers: 1, totalPrice: 100,
    };
    retry.flush(confirmation);
    fixture.detectChanges();

    const status = root.querySelector('section[aria-labelledby="booking-title"] [role="status"]');
    expect(status?.textContent).toContain('Reserva confirmada');
    expect(status?.textContent).toContain(confirmation.reference);
    expect(root.querySelector('[role="alert"]')).toBeNull();
  });

  it('switches the document label and validation when selecting an international offer', () => {
    const fixture = renderBookingApp();
    const root: HTMLElement = fixture.nativeElement;
    const http = TestBed.inject(HttpTestingController);
    const holder = { fullName: 'Ana Pérez', email: 'ana@example.com', documentNumber: 'AB123456' };
    selectFlight(fixture, 'COR', 'domestic-offer');
    expect(control(fixture, 'documentNumber').closest('label')?.textContent).toContain('National ID');
    fillHolder(fixture, holder);
    root.querySelector<HTMLButtonElement>('.holder-form button[type="submit"]')!.click();
    fixture.detectChanges();

    expect(control(fixture, 'documentNumber').closest('label')?.textContent).toContain('Ingresá de 7 a 9 dígitos ASCII.');
    http.expectNone('/api/bookings');

    const query = selectFlight(fixture, 'GRU', 'international-offer');
    const passportLabel = control(fixture, 'documentNumber').closest('label')!;
    expect(passportLabel.textContent).toContain('Passport Number');
    expect(passportLabel.querySelector('.error')).toBeNull();
    fillHolder(fixture, holder);
    root.querySelector<HTMLButtonElement>('.holder-form button[type="submit"]')!.click();

    const booking = http.expectOne({ method: 'POST', url: '/api/bookings' });
    expect(booking.request.body).toEqual({ offerId: 'international-offer', query, holder });
    booking.flush({
      reference: 'SR-456', currency: 'USD', pricePerPassenger: 100, passengers: 1, totalPrice: 100,
    } satisfies BookingConfirmation);
  });
});
