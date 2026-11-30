namespace Application.Geo;

public static class CoworkingPublishing
{
    public const string MissingLocation =
        "Para publicar espacios de coworking la organización necesita dirección, ciudad y coordenadas.";

    public static string? Validate(bool coworkingPublicEnabled, string? address, string? city, decimal? latitude, decimal? longitude)
    {
        if (!coworkingPublicEnabled)
            return null;

        if (string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(city) || latitude is null || longitude is null)
            return MissingLocation;

        return null;
    }

    public static bool HasLocation(string? address, string? city, decimal? latitude, decimal? longitude) =>
        Validate(true, address, city, latitude, longitude) is null;

    public static bool ActivatesWithLocation(bool planIncludesCoworking, bool enabled, bool hadLocation, bool hasLocation) =>
        planIncludesCoworking && !enabled && !hadLocation && hasLocation;

    public const string OrganizationDisabled =
        "La organización no tiene habilitado el coworking, así que el espacio no se puede marcar como coworking.";

    public static string? ValidateSpace(bool organizationEnabled, bool wasCoworking, bool isCoworking)
    {
        if (organizationEnabled || !isCoworking || wasCoworking)
            return null;

        return OrganizationDisabled;
    }
}
