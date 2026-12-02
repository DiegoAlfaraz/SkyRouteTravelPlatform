using SkyRoute.Api.Flights;

namespace SkyRoute.Api.Tests;

public class FlightSearchTests
{
    [Fact]
    public void IncludesAnAdditionalMockProviderOnlyOnRoutesItServes()
    {
        var existingSearch = new FlightSearch([new GlobalAir(), new BudgetWings()]);
        var expandedSearch = new FlightSearch([new GlobalAir(), new BudgetWings(), new TestAir()]);
        var query = new FlightQuery("AEP", "COR", new DateOnly(2027, 2, 5), 2, CabinClass.Business);
        var offers = expandedSearch.Find(query);

        Assert.Equal(3, offers.Count);
        var offer = Assert.Single(offers, offer => offer.Provider == "TestAir");
        Assert.Equal("TA42", offer.FlightNumber);
        Assert.Equal(11, offer.Departure.Hour);
        Assert.Equal(100, offer.DurationMinutes);
        Assert.Equal(240m, offer.TotalPrice);

        var unservedQuery = query with { Destination = "MDZ" };
        Assert.Equal(existingSearch.Find(unservedQuery).ToArray(), expandedSearch.Find(unservedQuery).ToArray());
    }

    private sealed class TestAir : IFlightProvider
    {
        private static readonly MockFlightSchedule.Route[] Schedule =
        [
            new("AEP", "COR", "TA", 42, 11, 100, 60m)
        ];

        public string Name => "TestAir";

        public IReadOnlyList<ProviderFlight> Find(FlightQuery query) => MockFlightSchedule.Find(query, Schedule);

        public Fare Price(decimal baseFare, int passengers) => new(baseFare, baseFare * passengers);
    }

    [Fact]
    public void CoversEveryDirectedRouteBetweenDifferentCitiesWithStableOffers()
    {
        var search = new FlightSearch([new GlobalAir(), new BudgetWings()]);
        var date = new DateOnly(2027, 2, 5);
        var pairs = from origin in AirportCatalog.Airports
                    from destination in AirportCatalog.Airports
                    where origin.Iata != destination.Iata
                    select (origin, destination);
        var covered = 0;
        var empty = 0;
        var flightNumbers = new HashSet<string>();

        foreach (var (origin, destination) in pairs)
        {
            var query = new FlightQuery(origin.Iata, destination.Iata, date, 3, CabinClass.Business);
            var offers = search.Find(query);
            if (origin.City == destination.City)
            {
                Assert.Empty(offers);
                empty++;
                continue;
            }

            covered++;
            Assert.Equal(2, offers.Count);
            var global = Assert.Single(offers, offer => offer.Provider == "GlobalAir");
            var budget = Assert.Single(offers, offer => offer.Provider == "BudgetWings");
            Assert.NotEqual(global.Departure, budget.Departure);
            Assert.NotEqual(global.DurationMinutes, budget.DurationMinutes);
            Assert.Equal(offers.ToArray(), search.Find(query).ToArray());

            Assert.All(offers, offer =>
            {
                Assert.True(flightNumbers.Add(offer.FlightNumber));
                Assert.Equal(origin.Iata, offer.Origin);
                Assert.Equal(destination.Iata, offer.Destination);
                Assert.Equal(date, DateOnly.FromDateTime(offer.Departure.Date));
                Assert.Equal(TimeSpan.FromHours(-3), offer.Departure.Offset);
                Assert.Equal(offer.Departure.AddMinutes(offer.DurationMinutes), offer.Arrival);
                Assert.Equal(offer.PricePerPassenger * query.Passengers, offer.TotalPrice);
            });
        }

        Assert.Equal(28, covered);
        Assert.Equal(2, empty);
    }

    [Theory]
    [InlineData("AEP", "COR", "GA101", 9, 90, 11500)]
    [InlineData("AEP", "COR", "BW301", 13, 95, 7200)]
    [InlineData("EZE", "GRU", "GA201", 10, 165, 25300)]
    [InlineData("EZE", "GRU", "BW401", 15, 170, 16200)]
    public void PreservesExistingDemoFlights(
        string origin, string destination, string number, int departureHour, int duration, int unitFareCents)
    {
        var search = new FlightSearch([new GlobalAir(), new BudgetWings()]);
        var query = new FlightQuery(origin, destination, new DateOnly(2027, 1, 15), 2, CabinClass.Economy);

        var offer = Assert.Single(search.Find(query), offer => offer.FlightNumber == number);
        Assert.Equal(departureHour, offer.Departure.Hour);
        Assert.Equal(duration, offer.DurationMinutes);
        Assert.Equal(unitFareCents / 100m, offer.PricePerPassenger);
        Assert.Equal(2 * unitFareCents / 100m, offer.TotalPrice);
    }
}
