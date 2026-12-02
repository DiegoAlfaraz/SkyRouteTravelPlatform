using Microsoft.AspNetCore.Http.HttpResults;
using SkyRoute.Api.Bookings;
using SkyRoute.Api.Flights;

namespace SkyRoute.Api.Tests;

public class BookingTests
{
    private static readonly FlightSearch Search = new([new GlobalAir(), new BudgetWings()]);
    private static readonly DateOnly Departure = new(2027, 1, 12);

    [Theory]
    [InlineData("AEP", "COR", " 0123456 ", true)]
    [InlineData("AEP", "COR", "012345678", true)]
    [InlineData("AEP", "COR", "123456", false)]
    [InlineData("AEP", "COR", "1234567890", false)]
    [InlineData("AEP", "COR", "123456\u0667", false)]
    [InlineData("EZE", "GRU", " Ab1234 ", true)]
    [InlineData("EZE", "GRU", "AB1234567890", true)]
    [InlineData("EZE", "GRU", "AB123", false)]
    [InlineData("EZE", "GRU", "AB12345678901", false)]
    [InlineData("EZE", "GRU", "AB-1234", false)]
    [InlineData("EZE", "GRU", "\u00d1B1234", false)]
    public void ValidatesDocumentByRoute(string origin, string destination, string document, bool valid)
    {
        var result = BookingEndpoints.Create(Request(origin, destination, document), Search, new BookingStore());

        if (valid)
            Assert.IsType<Created<BookingConfirmation>>(result);
        else
            Assert.Contains("holder.documentNumber", Assert.IsType<ValidationProblem>(result).ProblemDetails.Errors);
    }

    [Fact]
    public void ConfirmsWithServerPricingAndUniqueReference()
    {
        var store = new BookingStore();
        var request = Request("AEP", "COR", "12345678");

        var first = Assert.IsType<Created<BookingConfirmation>>(BookingEndpoints.Create(request, Search, store)).Value!;
        var second = Assert.IsType<Created<BookingConfirmation>>(BookingEndpoints.Create(request, Search, store)).Value!;

        Assert.NotEqual(first.Reference, second.Reference);
        Assert.Equal("USD", first.Currency);
        Assert.Equal(2, first.Passengers);
        Assert.Equal(115m, first.PricePerPassenger);
        Assert.Equal(230m, first.TotalPrice);
    }

    [Theory]
    [InlineData("2027-01-13", 2)]
    [InlineData("2027-01-12", 4)]
    public void RejectsOfferFromAnotherSearch(string date, int passengers)
    {
        var request = Request("AEP", "COR", "12345678");
        request = request with { Query = request.Query! with { DepartureDate = date, Passengers = passengers } };

        var result = Assert.IsType<ProblemHttpResult>(BookingEndpoints.Create(request, Search, new BookingStore()));
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public void BooksNewReverseRouteAtItsDisplayedPrice()
    {
        var request = Request("GRU", "EZE", "DEMO1234");
        var offers = Search.Find(new("GRU", "EZE", Departure, 2, CabinClass.Economy));
        var offer = Assert.Single(offers, offer => offer.OfferId == request.OfferId);

        var result = BookingEndpoints.Create(request, Search, new BookingStore());
        var confirmation = Assert.IsType<Created<BookingConfirmation>>(result).Value!;
        Assert.StartsWith("SR-", confirmation.Reference);
        Assert.Equal(offer.PricePerPassenger, confirmation.PricePerPassenger);
        Assert.Equal(offer.TotalPrice, confirmation.TotalPrice);
    }

    private static BookingRequest Request(string origin, string destination, string document)
    {
        var offer = Search.Find(new(origin, destination, Departure, 2, CabinClass.Economy))[0];
        return new(offer.OfferId, new(origin, destination, "2027-01-12", 2, "Economy"),
            new("Demo Holder", "holder@example.test", document));
    }
}
