namespace Application.Geo;

using System.Globalization;
using System.Text.Json;

public static class NominatimResponse
{
    public static string Query(string address, string? neighborhood, string? city)
    {
        var place = !string.IsNullOrWhiteSpace(city) ? city : neighborhood;
        return string.IsNullOrWhiteSpace(place) ? address.Trim() : $"{address.Trim()}, {place.Trim()}";
    }

    public static (decimal Latitude, decimal Longitude)? ParseFirst(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array || document.RootElement.GetArrayLength() == 0)
            return null;

        var first = document.RootElement[0];
        if (!first.TryGetProperty("lat", out var lat) || !first.TryGetProperty("lon", out var lon))
            return null;

        if (!decimal.TryParse(lat.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude) ||
            !decimal.TryParse(lon.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude))
            return null;

        if (Coordinates.Validate(latitude, longitude) is not null)
            return null;

        return (latitude, longitude);
    }
}
