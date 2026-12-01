import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

export const cabinLabels = { Economy: 'Economy', Business: 'Business', First: 'First Class' };
export type CabinClass = keyof typeof cabinLabels;

export interface Airport {
  iata: string;
  city: string;
  countryCode: string;
}

export interface FlightQuery {
  origin: string;
  destination: string;
  departureDate: string;
  passengers: number;
  cabinClass: CabinClass;
}

export interface FlightOffer {
  offerId: string;
  provider: string;
  flightNumber: string;
  origin: string;
  destination: string;
  departure: string;
  arrival: string;
  durationMinutes: number;
  cabinClass: CabinClass;
  currency: 'USD';
  pricePerPassenger: number;
  totalPrice: number;
}

@Injectable({ providedIn: 'root' })
export class FlightApi {
  private readonly http = inject(HttpClient);

  airports() {
    return this.http.get<Airport[]>('/api/airports');
  }

  search(query: FlightQuery) {
    return this.http.get<FlightOffer[]>('/api/flights', { params: { ...query } });
  }

  book(offerId: string, query: FlightQuery, holder: BookingHolder) {
    return this.http.post<BookingConfirmation>('/api/bookings', { offerId, query, holder });
  }
}

export interface BookingHolder {
  fullName: string;
  email: string;
  documentNumber: string;
}

export interface BookingConfirmation {
  reference: string;
  currency: string;
  pricePerPassenger: number;
  passengers: number;
  totalPrice: number;
}
