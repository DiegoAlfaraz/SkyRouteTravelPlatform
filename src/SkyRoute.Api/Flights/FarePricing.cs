namespace SkyRoute.Api.Flights;

public readonly record struct Fare(decimal PricePerPassenger, decimal TotalPrice);

public static class FarePricing
{
    public static Fare GlobalAir(decimal baseFare, int passengers) =>
        RoundAndTotal(baseFare * 1.15m, passengers);

    public static Fare BudgetWings(decimal baseFare, int passengers) =>
        RoundAndTotal(Math.Max(baseFare * 0.90m, 29.99m), passengers);

    private static Fare RoundAndTotal(decimal amount, int passengers)
    {
        var unit = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        return new(unit, unit * passengers);
    }
}
