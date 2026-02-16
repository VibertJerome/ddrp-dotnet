using Ddrp_Dotnet.Engine.Code;

namespace Ddrp_Dotnet.TUnitTests.Ddrp;

public sealed class CoordinateRecordTests
{
    [Test]
    [Arguments(1000, 2000, 45.0f, 5.0f)]
    public async Task CoordinateRecord_ShouldInitializePropertiesCorrectly(int lambx, int lamby, float lat, float lon)
    {
        var record = new CoordinateRecord(lambx, lamby, lat, lon);

        await Assert.That(record.LAMBX).IsEqualTo(lambx);
        await Assert.That(record.LAMBY).IsEqualTo(lamby);
        await Assert.That(record.LAT_DG).IsEqualTo(lat);
        await Assert.That(record.LON_DG).IsEqualTo(lon);
    }

    [Test]
    [Arguments(1000, 2000, 45.0f, 5.0f, 1000, 2000, 45.0f, 5.0f, true)]
    [Arguments(1000, 2000, 45.0f, 5.0f, 1001, 2000, 45.0f, 5.0f, false)]
    [Arguments(1000, 2000, 45.0f, 5.0f, 1000, 2001, 45.0f, 5.0f, false)]
    [Arguments(1000, 2000, 45.0f, 5.0f, 1000, 2000, 46.0f, 5.0f, false)]
    [Arguments(1000, 2000, 45.0f, 5.0f, 1000, 2000, 45.0f, 6.0f, false)]
    public async Task CoordinateRecord_EqualityTests(
        int lambx1, int lamby1, float lat1, float lon1,
        int lambx2, int lamby2, float lat2, float lon2,
        bool expectedEquality)
    {
        var record1 = new CoordinateRecord(lambx1, lamby1, lat1, lon1);
        var record2 = new CoordinateRecord(lambx2, lamby2, lat2, lon2);

        await Assert.That(record1.Equals(record2)).IsEqualTo(expectedEquality);
        await Assert.That(record1.GetHashCode() == record2.GetHashCode()).IsEqualTo(expectedEquality);
    }
}
