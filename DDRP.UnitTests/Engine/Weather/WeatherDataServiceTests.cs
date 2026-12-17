using DDRP.Engine.Maps;
using DDRP.Engine.Weather;

namespace DDRP.UnitTests.Engine.Weather;

public sealed class WeatherDataServiceTests
{
    [Test]
    [Arguments(
        "LAMBX;LAMBY;DATE;T_Q;TINF_H_Q;TSUP_H_Q\n1000;2000;20230101;15.5;10.0;20.0\n1000;2000;20230102;16.0;11.0;21.0\n",
        2,
        null,
        null)]
    [Arguments(
        "LAMBX;LAMBY;DATE;T_Q;TINF_H_Q;TSUP_H_Q\n1000;2000;20230101;15.5;10.0;20.0\n1000;2000;20230102;16.0;11.0;21.0\n",
        1,
        "2023-01-02",
        "2023-01-02")]
    [Arguments(
        "LAMBX;LAMBY;DATE;T_Q;TINF_H_Q;TSUP_H_Q\n",
        0,
        null,
        null)]
    public async Task ReadSafranCsvData_ShouldReturnExpectedResults(
        string csvContent,
        int expectedCount,
        string? startDateString,
        string? endDateString)
    {
        var csvPath = CreateTempCsvFile(csvContent);

        try
        {
            var service = new WeatherDataService(new GeoHashService());
            var conversionLambertData = new List<CoordinateRecord>
            {
                new CoordinateRecord(1000, 2000, 45.0F, 5.0F)
            };

            var startDate = startDateString is null ? (DateOnly?)null : DateOnly.Parse(startDateString);
            var endDate = endDateString is null ? (DateOnly?)null : DateOnly.Parse(endDateString);

            var result = service.ReadSafranCsvData(csvPath, conversionLambertData, 5, startDate, endDate);

            await Assert.That(result.Count).IsEqualTo(expectedCount);
            if (expectedCount > 0)
            {
                await Assert.That(string.IsNullOrWhiteSpace(result[0].GeoHash)).IsFalse();
            }
        }
        finally
        {
            File.Delete(csvPath);
        }
    }

    [Test]
    [Arguments("LAMBX (hm);LAMBY (hm);LAT_DG;LON_DG\n1000;2000;45.0;5.0\n2000;3000;46.0;6.0\n", 2)]
    [Arguments("LAMBX (hm);LAMBY (hm);LAT_DG;LON_DG\n", 0)]
    public async Task ReadStationListSafranCsv_ShouldReturnExpectedResults(string csvContent, int expectedCount)
    {
        var csvPath = CreateTempCsvFile(csvContent);

        try
        {
            var result = WeatherDataService.ReadStationListSafranCsv(csvPath);

            await Assert.That(result.Count).IsEqualTo(expectedCount);

            if (expectedCount > 0)
            {
                await Assert.That(result[0].LAMBX).IsEqualTo(1000);
                await Assert.That(result[0].LAT_DG).IsEqualTo(45.0f);
            }
        }
        finally
        {
            File.Delete(csvPath);
        }
    }

    private static string CreateTempCsvFile(string content)
    {
        var tempFile = Path.GetTempFileName();
        File.WriteAllText(tempFile, content);
        return tempFile;
    }
}
