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
    public string Name => "GlobalAir";

    public IReadOnlyList<ProviderFlight> Find(FlightQuery query) => MockFlightSchedule.Find(query, budget: false);

    public Fare Price(decimal baseFare, int passengers) => FarePricing.GlobalAir(baseFare, passengers);
}

internal sealed class BudgetWings : IFlightProvider
{
    public string Name => "BudgetWings";

    public IReadOnlyList<ProviderFlight> Find(FlightQuery query) => MockFlightSchedule.Find(query, budget: true);

    public Fare Price(decimal baseFare, int passengers) => FarePricing.BudgetWings(baseFare, passengers);
}

internal static class MockFlightSchedule
{
    private sealed record Route(
        string Origin, string Destination, int FlightNumber, int DurationMinutes,
        int GlobalAirHour, decimal GlobalAirFare, int BudgetWingsHour, decimal BudgetWingsFare);

    private static readonly Route[] Routes =
    [
        new("AEP", "COR", 101, 90, 9, 100m, 13, 80m),
        new("AEP", "MDZ", 102, 115, 14, 125m, 8, 95m),
        new("AEP", "GRU", 103, 165, 8, 210m, 14, 175m),
        new("AEP", "GIG", 104, 180, 11, 230m, 17, 190m),
        new("EZE", "COR", 105, 90, 16, 110m, 10, 85m),
        new("EZE", "MDZ", 106, 115, 8, 130m, 15, 100m),
        new("EZE", "GRU", 201, 165, 10, 220m, 15, 180m),
        new("EZE", "GIG", 107, 180, 9, 235m, 16, 195m),
        new("COR", "MDZ", 108, 65, 13, 85m, 9, 65m),
        new("COR", "GRU", 109, 180, 10, 245m, 16, 200m),
        new("COR", "GIG", 110, 195, 15, 260m, 9, 215m),
        new("MDZ", "GRU", 111, 210, 9, 270m, 14, 225m),
        new("MDZ", "GIG", 112, 225, 10, 285m, 16, 235m),
        new("GRU", "GIG", 113, 60, 16, 95m, 8, 70m)
    ];

    public static IReadOnlyList<ProviderFlight> Find(FlightQuery query, bool budget)
    {
        var route = Routes.FirstOrDefault(route =>
            (route.Origin == query.Origin && route.Destination == query.Destination)
            || (route.Origin == query.Destination && route.Destination == query.Origin));
        if (route is null)
            return [];

        // Reserve a separate block of flight numbers for reverse services.
        var reverse = route.Origin != query.Origin;
        var number = route.FlightNumber + (reverse ? 400 : 0);
        var departureHour = (budget ? route.BudgetWingsHour : route.GlobalAirHour) + (reverse ? 1 : 0);
        var duration = route.DurationMinutes + (budget ? 5 : 0);
        var economyFare = budget ? route.BudgetWingsFare : route.GlobalAirFare;
        var flightNumber = budget
            ? FormattableString.Invariant($"BW{number + 200}")
            : FormattableString.Invariant($"GA{number}");

        return [Create(query, flightNumber, departureHour, duration, economyFare)];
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
