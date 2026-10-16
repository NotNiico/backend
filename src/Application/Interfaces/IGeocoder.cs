namespace Application.Interfaces;

public interface IGeocoder
{
    Task<(decimal Latitude, decimal Longitude)?> GeocodeAsync(string address, string? neighborhood, string? city);
}
