namespace SkyRoute.Api.Flights;

public sealed record Airport(string Iata, string City, string CountryCode);

internal static class AirportCatalog
{
    public static IReadOnlyList<Airport> Airports { get; } = Array.AsReadOnly<Airport>(
    [
        new("AEP", "Buenos Aires", "AR"),
        new("EZE", "Buenos Aires", "AR"),
        new("COR", "Córdoba", "AR"),
        new("MDZ", "Mendoza", "AR"),
        new("GRU", "São Paulo", "BR"),
        new("GIG", "Rio de Janeiro", "BR")
    ]);

    public static bool Contains(string iata) => Airports.Any(airport => airport.Iata == iata);
}
