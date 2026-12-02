using System.Globalization;

namespace SkyRoute.Api.Flights;

internal static class FlightEndpoints
{
    public static IResult Search(
        FlightSearch search, string? origin, string? destination,
        string? departureDate, string? passengers, string? cabinClass)
    {
        var errors = new Dictionary<string, string[]>();

        var query = Validate(origin, destination, departureDate, passengers, cabinClass, errors);
        return query is null ? Results.ValidationProblem(errors) : Results.Ok(search.Find(query));
    }

    public static FlightQuery? Validate(
        string? origin, string? destination, string? departureDate, string? passengers,
        string? cabinClass, Dictionary<string, string[]> errors)
    {
        origin = ValidateAirport(origin, "origin", errors);
        destination = ValidateAirport(destination, "destination", errors);
        if (origin is not null && origin == destination)
            errors["destination"] = ["Destination must differ from origin."];

        if (!DateOnly.TryParseExact(departureDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
            errors["departureDate"] = ["Enter a departure date in yyyy-MM-dd format."];

        if (!int.TryParse(passengers, NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            || count is < 1 or > 9)
            errors["passengers"] = ["Enter a passenger count from 1 to 9."];

        if (string.IsNullOrWhiteSpace(cabinClass))
            errors["cabinClass"] = ["A cabin class is required."];

        var cabin = Enum.GetNames<CabinClass>().FirstOrDefault(
            name => name.Equals(cabinClass, StringComparison.OrdinalIgnoreCase));
        if (cabin is null)
            errors["cabinClass"] = ["Choose Economy, Business or First."];

        return errors.Count == 0
            ? new(origin!, destination!, date, count, Enum.Parse<CabinClass>(cabin!))
            : null;
    }

    private static string? ValidateAirport(string? value, string field, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[field] = ["An airport code is required."];
            return null;
        }

        var iata = value.Trim().ToUpperInvariant();
        if (AirportCatalog.Contains(iata))
            return iata;

        errors[field] = ["Unknown airport code."];
        return null;
    }
}
