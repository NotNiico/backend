namespace Application.Geo;

public static class Coordinates
{
    public static string? Validate(decimal? latitude, decimal? longitude)
    {
        if (latitude is null && longitude is null)
            return null;

        if (latitude is null || longitude is null)
            return "La latitud y la longitud van juntas: cargá las dos o ninguna.";

        if (latitude is < -90 or > 90)
            return "La latitud tiene que estar entre -90 y 90.";

        if (longitude is < -180 or > 180)
            return "La longitud tiene que estar entre -180 y 180.";

        return null;
    }
}
