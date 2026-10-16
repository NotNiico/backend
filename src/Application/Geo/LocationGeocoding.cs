namespace Application.Geo;

using Application.DTOs.Organizations;
using Application.Interfaces;

public static class LocationGeocoding
{
    public const string NotFoundForPublishing =
        "No se encontró la dirección en el mapa. Para publicar espacios de coworking, cargá las coordenadas a mano.";

    public static bool NeedsGeocoding(OrganizationLocationDto location) =>
        location.Latitude is null && location.Longitude is null && !string.IsNullOrWhiteSpace(location.Address);

    public static async Task FillCoordinatesAsync(IGeocoder geocoder, OrganizationLocationDto location)
    {
        if (!NeedsGeocoding(location))
            return;

        var found = await geocoder.GeocodeAsync(location.Address!, location.Neighborhood, location.City);
        if (found is null)
            return;

        location.Latitude = Math.Round(found.Value.Latitude, 6);
        location.Longitude = Math.Round(found.Value.Longitude, 6);
    }

    public static async Task<string?> PrepareAsync(IGeocoder geocoder, OrganizationLocationDto location, bool coworkingPublicEnabled)
    {
        if (Coordinates.Validate(location.Latitude, location.Longitude) is string invalid)
            return invalid;

        var lookedUp = NeedsGeocoding(location);
        await FillCoordinatesAsync(geocoder, location);

        if (CoworkingPublishing.Validate(coworkingPublicEnabled, location.Address, location.City, location.Latitude, location.Longitude) is string unpublishable)
            return lookedUp && location.Latitude is null && !string.IsNullOrWhiteSpace(location.City)
                ? NotFoundForPublishing
                : unpublishable;

        return null;
    }
}
