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
}
