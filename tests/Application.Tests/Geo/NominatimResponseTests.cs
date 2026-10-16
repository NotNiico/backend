namespace Application.Tests.Geo;

using Application.Geo;
using Xunit;

public class NominatimResponseTests
{
    [Fact]
    public void ReadsTheFirstResult()
    {
        var json = """[{"lat":"-34.5887000","lon":"-58.4116000","display_name":"Av. Santa Fe 3200"},{"lat":"1","lon":"1"}]""";
        Assert.Equal((-34.5887m, -58.4116m), NominatimResponse.ParseFirst(json));
    }

    [Fact]
    public void EmptyResultIsNotFound()
    {
        Assert.Null(NominatimResponse.ParseFirst("[]"));
    }

    [Fact]
    public void OutOfRangeResultIsNotFound()
    {
        Assert.Null(NominatimResponse.ParseFirst("""[{"lat":"200","lon":"0"}]"""));
    }

    [Fact]
    public void QueryUsesTheCityAndFallsBackToTheNeighborhood()
    {
        Assert.Equal("Av. Santa Fe 3200, Buenos Aires", NominatimResponse.Query("Av. Santa Fe 3200", "Palermo", "Buenos Aires"));
        Assert.Equal("Av. Santa Fe 3200, Palermo", NominatimResponse.Query("Av. Santa Fe 3200", "Palermo", null));
        Assert.Equal("Av. Santa Fe 3200", NominatimResponse.Query(" Av. Santa Fe 3200 ", null, " "));
    }
}
