import { FlightOffer } from './flight-api';

type Comparator = (a: FlightOffer, b: FlightOffer) => number;

export const flightComparators = {
  priceAsc: (a, b) => a.totalPrice - b.totalPrice,
  priceDesc: (a, b) => b.totalPrice - a.totalPrice,
  duration: (a, b) => a.durationMinutes - b.durationMinutes,
  departure: (a, b) => Date.parse(a.departure) - Date.parse(b.departure),
} satisfies Record<string, Comparator>;

export type FlightSort = keyof typeof flightComparators;
