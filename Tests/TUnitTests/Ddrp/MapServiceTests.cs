using Ddrp_Dotnet.Engine.Code;
using NetTopologySuite.Geometries;

namespace Ddrp_Dotnet.TUnitTests.Ddrp;

public sealed class MapServiceTests
{
    [Test]
    public async Task GroupVoronoiCellsByGeoHash_ShouldGroupPolygonsByGeoHash()
    {
        var mapService = new MapService();

        var geometries = new List<Geometry>
        {
            new Polygon(new LinearRing(
            [
                new Coordinate(10.0, 20.0),
                new Coordinate(10.0, 21.0),
                new Coordinate(11.0, 21.0),
                new Coordinate(11.0, 20.0),
                new Coordinate(10.0, 20.0)
            ])),
            new Polygon(new LinearRing(
            [
                new Coordinate(30.0, 40.0),
                new Coordinate(30.0, 41.0),
                new Coordinate(31.0, 41.0),
                new Coordinate(31.0, 40.0),
                new Coordinate(30.0, 40.0)
            ]))
        };

        var result = mapService.GroupVoronoiCellsByGeoHash(geometries, 4);

        await Assert.That(result).IsNotNull();
        await Assert.That(result.Count).IsEqualTo(2);
        await Assert.That(result.All(group => !string.IsNullOrWhiteSpace(group.Key))).IsTrue();
        await Assert.That(result.All(group => group.Value.All(p => p is Polygon))).IsTrue();
    }
}
