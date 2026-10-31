namespace Infrastructure.Geo;

using Application.Geo;
using Application.Interfaces;
using Microsoft.Extensions.Logging;

public class NominatimGeocoder : IGeocoder
{
    private readonly HttpClient _http;
    private readonly ILogger<NominatimGeocoder> _logger;

    public NominatimGeocoder(HttpClient http, ILogger<NominatimGeocoder> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<(decimal Latitude, decimal Longitude)?> GeocodeAsync(string address, string? neighborhood, string? city)
    {
        var query = NominatimResponse.Query(address, neighborhood, city);
        try
        {
            var json = await _http.GetStringAsync(
                $"search?format=jsonv2&limit=1&countrycodes=ar&q={Uri.EscapeDataString(query)}");
            return NominatimResponse.ParseFirst(json);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo geocodificar la dirección {Query}", query);
            return null;
        }
    }
}
