using System.Globalization;

namespace SkyRoute.Api.Flights;

public enum CabinClass { Economy, Business, First }

public sealed record FlightQuery(
    string Origin, string Destination, DateOnly DepartureDate, int Passengers, CabinClass CabinClass);

public sealed record FlightOffer(
    string OfferId, string Provider, string FlightNumber, string Origin, string Destination,
    DateTimeOffset Departure, DateTimeOffset Arrival, int DurationMinutes, string CabinClass,
    string Currency, decimal PricePerPassenger, decimal TotalPrice);

public sealed class FlightSearch(IEnumerable<IFlightProvider> providers)
{
    public IReadOnlyList<FlightOffer> Find(FlightQuery query)
    {
        var offers = new List<FlightOffer>();
        foreach (var provider in providers)
        {
            foreach (var flight in provider.Find(query))
            {
                var fare = provider.Price(flight.BaseFare, query.Passengers);
                var cabin = query.CabinClass.ToString();
                var offerId = string.Create(CultureInfo.InvariantCulture,
                    $"{provider.Name}-{flight.Number}-{query.Origin}-{query.Destination}-{query.DepartureDate:yyyyMMdd}-{cabin}-{query.Passengers}");

                offers.Add(new(offerId, provider.Name, flight.Number, query.Origin, query.Destination,
                    flight.Departure, flight.Arrival, (int)(flight.Arrival - flight.Departure).TotalMinutes,
                    cabin, "USD", fare.PricePerPassenger, fare.TotalPrice));
            }
        }

        return offers;
    }
}
