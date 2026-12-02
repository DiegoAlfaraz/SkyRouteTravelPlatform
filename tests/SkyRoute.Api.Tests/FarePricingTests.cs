using SkyRoute.Api.Flights;

namespace SkyRoute.Api.Tests;

public sealed class FarePricingTests
{
    [Fact]
    public void GlobalAirAddsFifteenPercent() =>
        Assert.Equal(115m, FarePricing.GlobalAir(100m, 1).PricePerPassenger);

    [Fact]
    public void BudgetWingsDiscountsTenPercent() =>
        Assert.Equal(90m, FarePricing.BudgetWings(100m, 1).PricePerPassenger);

    [Fact]
    public void BudgetWingsAppliesMinimum() =>
        Assert.Equal(29.99m, FarePricing.BudgetWings(30m, 1).PricePerPassenger);

    [Fact]
    public void BudgetWingsDoesNotRoundFareOrTotal() =>
        Assert.Equal(new Fare(90.009m, 180.018m), FarePricing.BudgetWings(100.01m, 2));

    [Fact]
    public void GlobalAirRoundsOnlyTheFinalPriceMidpointAwayFromZero() =>
        Assert.Equal(new Fare(23.345m, 23.35m), FarePricing.GlobalAir(20.30m, 1));

    [Fact]
    public void GlobalAirRoundsTotalOnlyOnce() =>
        Assert.Equal(70.04m, FarePricing.GlobalAir(20.30m, 3).TotalPrice);
}
