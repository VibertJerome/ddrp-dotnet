using Ddrp_Dotnet.Engine.Code;

namespace Ddrp_Dotnet.TUnitTests.Ddrp;

public sealed class GeoHashServiceTests
{
    [Test]
    [Arguments("u4pruydqqvj", 57.64911d, 10.40744d)]
    [Arguments("ezs42", 42.60498046875d, -5.60302734375d)]
    public async Task Decode_ShouldReturnExpectedCoordinates(string geoHash, double expectedLat, double expectedLon)
    {
        var service = new GeoHashService();

        var (lat, lon) = service.Decode(geoHash);

        await Assert.That(Math.Abs(lat - expectedLat) <= 1e-5).IsTrue();
        await Assert.That(Math.Abs(lon - expectedLon) <= 1e-5).IsTrue();
    }

    [Test]
    [Arguments(57.64911d, 10.40744d, 11, "u4pruydqqvj")]
    [Arguments(42.6d, -5.6d, 5, "ezs42")]
    public async Task Encode_ShouldReturnExpectedGeoHash(double latitude, double longitude, int precision, string expectedGeoHash)
    {
        var service = new GeoHashService();

        var geoHash = service.Encode(latitude, longitude, precision);

        await Assert.That(geoHash).IsEqualTo(expectedGeoHash);
    }
}
