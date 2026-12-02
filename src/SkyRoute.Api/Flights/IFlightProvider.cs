namespace SkyRoute.Api.Flights;

public sealed record ProviderFlight(
    string Number, DateTimeOffset Departure, DateTimeOffset Arrival, decimal BaseFare);

public interface IFlightProvider
{
    string Name { get; }
    IReadOnlyList<ProviderFlight> Find(FlightQuery query);
    Fare Price(decimal baseFare, int passengers);
}

internal sealed class GlobalAir : IFlightProvider
{
    private static readonly MockFlightSchedule.Route[] Schedule =
    [
        new("AEP", "COR", "GA", 101, 9, 90, 100m),
        new("AEP", "MDZ", "GA", 102, 14, 115, 125m),
        new("AEP", "GRU", "GA", 103, 8, 165, 210m),
        new("AEP", "GIG", "GA", 104, 11, 180, 230m),
        new("EZE", "COR", "GA", 105, 16, 90, 110m),
        new("EZE", "MDZ", "GA", 106, 8, 115, 130m),
        new("EZE", "GRU", "GA", 201, 10, 165, 220m),
        new("EZE", "GIG", "GA", 107, 9, 180, 235m),
        new("COR", "MDZ", "GA", 108, 13, 65, 85m),
        new("COR", "GRU", "GA", 109, 10, 180, 245m),
        new("COR", "GIG", "GA", 110, 15, 195, 260m),
        new("MDZ", "GRU", "GA", 111, 9, 210, 270m),
        new("MDZ", "GIG", "GA", 112, 10, 225, 285m),
        new("GRU", "GIG", "GA", 113, 16, 60, 95m)
    ];

    public string Name => "GlobalAir";

    public IReadOnlyList<ProviderFlight> Find(FlightQuery query) => MockFlightSchedule.Find(query, Schedule);

    public Fare Price(decimal baseFare, int passengers) => FarePricing.GlobalAir(baseFare, passengers);
}

internal sealed class BudgetWings : IFlightProvider
{
    private static readonly MockFlightSchedule.Route[] Schedule =
    [
        new("AEP", "COR", "BW", 301, 13, 95, 80m),
        new("AEP", "MDZ", "BW", 302, 8, 120, 95m),
        new("AEP", "GRU", "BW", 303, 14, 170, 175m),
        new("AEP", "GIG", "BW", 304, 17, 185, 190m),
        new("EZE", "COR", "BW", 305, 10, 95, 85m),
        new("EZE", "MDZ", "BW", 306, 15, 120, 100m),
        new("EZE", "GRU", "BW", 401, 15, 170, 180m),
        new("EZE", "GIG", "BW", 307, 16, 185, 195m),
        new("COR", "MDZ", "BW", 308, 9, 70, 65m),
        new("COR", "GRU", "BW", 309, 16, 185, 200m),
        new("COR", "GIG", "BW", 310, 9, 200, 215m),
        new("MDZ", "GRU", "BW", 311, 14, 215, 225m),
        new("MDZ", "GIG", "BW", 312, 16, 230, 235m),
        new("GRU", "GIG", "BW", 313, 8, 65, 70m)
    ];

    public string Name => "BudgetWings";

    public IReadOnlyList<ProviderFlight> Find(FlightQuery query) => MockFlightSchedule.Find(query, Schedule);

    public Fare Price(decimal baseFare, int passengers) => FarePricing.BudgetWings(baseFare, passengers);
}

internal static class MockFlightSchedule
{
    internal sealed record Route(
        string Origin, string Destination, string FlightNumberPrefix, int FlightNumber,
        int DepartureHour, int DurationMinutes, decimal EconomyFare);

    public static IReadOnlyList<ProviderFlight> Find(FlightQuery query, IReadOnlyList<Route> schedule)
    {
        var route = schedule.FirstOrDefault(route =>
            (route.Origin == query.Origin && route.Destination == query.Destination)
            || (route.Origin == query.Destination && route.Destination == query.Origin));
        if (route is null)
            return [];

        // Reserve a separate block of flight numbers for reverse services.
        var reverse = route.Origin != query.Origin;
        var number = route.FlightNumber + (reverse ? 400 : 0);
        var departureHour = route.DepartureHour + (reverse ? 1 : 0);
        var flightNumber = FormattableString.Invariant($"{route.FlightNumberPrefix}{number}");

        return [Create(query, flightNumber, departureHour, route.DurationMinutes, route.EconomyFare)];
    }

    private static ProviderFlight Create(
        FlightQuery query, string number, int departureHour, int durationMinutes, decimal economyFare)
    {
        // The mock routes use a fixed UTC-03:00 offset at both ends.
        var departure = new DateTimeOffset(query.DepartureDate.ToDateTime(new TimeOnly(departureHour, 0)),
            TimeSpan.FromHours(-3));
        var baseFare = query.CabinClass switch
        {
            CabinClass.Business => economyFare * 2m,
            CabinClass.First => economyFare * 3m,
            _ => economyFare
        };

        return new(number, departure, departure.AddMinutes(durationMinutes), baseFare);
    }
}
