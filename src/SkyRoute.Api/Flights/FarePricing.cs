namespace SkyRoute.Api.Flights;

public readonly record struct Fare(decimal PricePerPassenger, decimal TotalPrice);

public static class FarePricing
{
    public static Fare GlobalAir(decimal baseFare, int passengers) =>
        RoundAndTotal(baseFare * 1.15m, passengers, 2, roundFinalPrice: true);

    public static Fare BudgetWings(decimal baseFare, int passengers) =>
        RoundAndTotal(Math.Max(baseFare * 0.90m, 29.99m), passengers);

    private static Fare RoundAndTotal(
        decimal amount,
        int passengers,
        int? decimalPlaces = null,
        bool roundFinalPrice = false)
    {
        var total = amount * passengers;
        if (decimalPlaces.HasValue)
        {
            total = roundFinalPrice
                ? Math.Round(total, decimalPlaces.Value, MidpointRounding.AwayFromZero)
                : Math.Round(total, decimalPlaces.Value, MidpointRounding.ToZero);
        }

        return new(amount, total);
    }
}
