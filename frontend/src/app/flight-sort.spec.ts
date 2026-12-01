import { FlightOffer } from './flight-api';
import { flightComparators } from './flight-sort';

it('orders by elapsed duration or departure instant even when local clock times disagree', () => {
  const short: FlightOffer = {
    offerId: 'short', provider: 'GlobalAir', flightNumber: 'GA1',
    origin: 'AEP', destination: 'COR',
    departure: '2026-12-15T08:00:00-03:00', arrival: '2026-12-15T09:00:00-03:00',
    durationMinutes: 60, cabinClass: 'Economy', currency: 'USD',
    pricePerPassenger: 100, totalPrice: 100,
  };
  const early: FlightOffer = {
    ...short, offerId: 'early', flightNumber: 'GA2',
    departure: '2026-12-15T09:00:00-01:00', arrival: '2026-12-15T11:00:00-01:00',
    durationMinutes: 120,
  };

  expect([early, short].sort(flightComparators.duration)).toEqual([short, early]);
  expect([short, early].sort(flightComparators.departure)).toEqual([early, short]);
});
