using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using SkyRoute.Api.Flights;

namespace SkyRoute.Api.Bookings;

internal sealed record BookingQuery(
    string? Origin, string? Destination, string? DepartureDate, int? Passengers, string? CabinClass);

internal sealed record BookingHolder(string? FullName, string? Email, string? DocumentNumber);
internal sealed record BookingRequest(string? OfferId, BookingQuery? Query, BookingHolder? Holder);
internal sealed record BookingConfirmation(
    string Reference, string Currency, decimal PricePerPassenger, int Passengers, decimal TotalPrice);

internal sealed class BookingStore
{
    private readonly ConcurrentDictionary<string, (FlightOffer Offer, BookingConfirmation Confirmation)> bookings = new();

    public BookingConfirmation Create(FlightOffer offer, int passengers)
    {
        BookingConfirmation confirmation;
        do
        {
            var reference = $"SR-{Guid.NewGuid():N}";
            confirmation = new(reference, offer.Currency, offer.PricePerPassenger, passengers, offer.TotalPrice);
        } while (!bookings.TryAdd(confirmation.Reference, (offer, confirmation)));

        return confirmation;
    }
}

internal static partial class BookingEndpoints
{
    public static IResult Create(BookingRequest request, FlightSearch search, BookingStore store)
    {
        var searchErrors = new Dictionary<string, string[]>();
        var criteria = request.Query;
        var query = FlightEndpoints.Validate(criteria?.Origin, criteria?.Destination, criteria?.DepartureDate,
            criteria?.Passengers?.ToString(CultureInfo.InvariantCulture), criteria?.CabinClass, searchErrors);
        var errors = searchErrors.ToDictionary(entry => $"query.{entry.Key}", entry => entry.Value);

        if (string.IsNullOrWhiteSpace(request.OfferId))
            errors["offerId"] = ["Select an offer."];
        if (string.IsNullOrWhiteSpace(request.Holder?.FullName))
            errors["holder.fullName"] = ["Enter the holder's full name."];

        var email = request.Holder?.Email?.Trim();
        if (string.IsNullOrEmpty(email) || !new EmailAddressAttribute().IsValid(email))
            errors["holder.email"] = ["Enter a valid email address."];

        var document = request.Holder?.DocumentNumber?.Trim();
        if (string.IsNullOrEmpty(document))
            errors["holder.documentNumber"] = ["Enter the holder's document number."];
        else if (query is not null)
        {
            var origin = AirportCatalog.Airports.First(airport => airport.Iata == query.Origin);
            var destination = AirportCatalog.Airports.First(airport => airport.Iata == query.Destination);
            var domestic = origin.CountryCode == destination.CountryCode;
            if (!(domestic ? NationalId() : PassportNumber()).IsMatch(document))
                errors["holder.documentNumber"] = domestic
                    ? ["National ID must contain 7 to 9 ASCII digits."]
                    : ["Passport Number must contain 6 to 12 ASCII letters or digits."];
        }

        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors);

        var offer = search.Find(query!).FirstOrDefault(offer => offer.OfferId == request.OfferId);
        if (offer is null)
            return Results.Problem(statusCode: StatusCodes.Status404NotFound,
                title: "Offer unavailable for this search.");

        return TypedResults.Created(uri: (string?)null, store.Create(offer, query!.Passengers));
    }

    [GeneratedRegex(@"\A[0-9]{7,9}\z")]
    private static partial Regex NationalId();

    [GeneratedRegex(@"\A[A-Za-z0-9]{6,12}\z")]
    private static partial Regex PassportNumber();
}
