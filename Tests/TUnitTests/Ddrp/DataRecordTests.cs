using Ddrp_Dotnet.Engine.Code;

namespace Ddrp_Dotnet.TUnitTests.Ddrp;

public sealed class DataRecordTests
{
    [Test]
    [Arguments(1, 1000, 2000, "2023-01-01", 15.5f, 10.0f, 20.0f, 45.0f, 5.0f, "geoHash")]
    public async Task DataRecord_ShouldInitializePropertiesCorrectly(
        int id, int lambx, int lamby, string date, float tQ, float tinfHQ, float tsupHQ, float lat, float lon, string geoHash)
    {
        var parsedDate = DateOnly.Parse(date);

        var record = new DataRecord(id, lambx, lamby, parsedDate, tQ, tinfHQ, tsupHQ, lat, lon, geoHash);

        await Assert.That(record.Id).IsEqualTo(id);
        await Assert.That(record.LAMBX).IsEqualTo(lambx);
        await Assert.That(record.LAMBY).IsEqualTo(lamby);
        await Assert.That(record.DATE).IsEqualTo(parsedDate);
        await Assert.That(record.T_Q).IsEqualTo(tQ);
        await Assert.That(record.TINF_H_Q).IsEqualTo(tinfHQ);
        await Assert.That(record.TSUP_H_Q).IsEqualTo(tsupHQ);
        await Assert.That(record.Lat).IsEqualTo(lat);
        await Assert.That(record.Lon).IsEqualTo(lon);
        await Assert.That(record.GeoHash).IsEqualTo(geoHash);
    }

    [Test]
    [Arguments(
        1, 1000, 2000, "2023-01-01", 15.5f, 10.0f, 20.0f, 45.0f, 5.0f, "geoHash",
        1, 1000, 2000, "2023-01-01", 15.5f, 10.0f, 20.0f, 45.0f, 5.0f, "geoHash", true)]
    [Arguments(
        1, 1000, 2000, "2023-01-01", 15.5f, 10.0f, 20.0f, 45.0f, 5.0f, "geoHash",
        2, 1000, 2000, "2023-01-01", 15.5f, 10.0f, 20.0f, 45.0f, 5.0f, "geoHash", false)]
    public async Task DataRecord_EqualityTests(
        int id1, int lambx1, int lamby1, string date1, float tQ1, float tinfHQ1, float tsupHQ1, float lat1, float lon1, string geoHash1,
        int id2, int lambx2, int lamby2, string date2, float tQ2, float tinfHQ2, float tsupHQ2, float lat2, float lon2, string geoHash2,
        bool expectedEquality)
    {
        var record1 = new DataRecord(id1, lambx1, lamby1, DateOnly.Parse(date1), tQ1, tinfHQ1, tsupHQ1, lat1, lon1, geoHash1);
        var record2 = new DataRecord(id2, lambx2, lamby2, DateOnly.Parse(date2), tQ2, tinfHQ2, tsupHQ2, lat2, lon2, geoHash2);

        await Assert.That(record1.Equals(record2)).IsEqualTo(expectedEquality);
        await Assert.That(record1.GetHashCode() == record2.GetHashCode()).IsEqualTo(expectedEquality);
    }
}
