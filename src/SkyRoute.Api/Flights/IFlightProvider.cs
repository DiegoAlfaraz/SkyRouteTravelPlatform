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

    public IReadOnlyList<ProviderFlight> Find(FlightQuery query) => (query.Origin, query.Destination) switch
    {
        ("AEP", "COR") => [MockFlight.Create(query, "GA101", 9, 90, 100m)],
        ("EZE", "GRU") => [MockFlight.Create(query, "GA201", 10, 165, 220m)],
        _ => []
    };

    public Fare Price(decimal baseFare, int passengers) => FarePricing.GlobalAir(baseFare, passengers);
}

internal sealed class BudgetWings : IFlightProvider
{
    public string Name => "BudgetWings";

    public IReadOnlyList<ProviderFlight> Find(FlightQuery query) => (query.Origin, query.Destination) switch
    {
        ("AEP", "COR") => [MockFlight.Create(query, "BW301", 13, 95, 80m)],
        ("EZE", "GRU") => [MockFlight.Create(query, "BW401", 15, 170, 180m)],
        _ => []
    };

    public Fare Price(decimal baseFare, int passengers) => FarePricing.BudgetWings(baseFare, passengers);
}

internal static class MockFlight
{
    public static ProviderFlight Create(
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
