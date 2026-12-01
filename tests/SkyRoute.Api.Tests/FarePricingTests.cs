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
    public void UnitFareRoundsMidpointAwayFromZero() =>
        Assert.Equal(23.35m, FarePricing.GlobalAir(20.30m, 1).PricePerPassenger);

    [Fact]
    public void TotalUsesRoundedUnitFare() =>
        Assert.Equal(70.05m, FarePricing.GlobalAir(20.30m, 3).TotalPrice);
}
