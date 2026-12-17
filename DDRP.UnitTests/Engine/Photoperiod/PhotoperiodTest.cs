using DDRP.Engine.Photoperiod;

namespace DDRP.UnitTests.Engine.Photoperiod;

/// <summary>
/// Tests for Photoperiod day length calculations.
/// </summary>
public sealed class PhotoperiodTest
{
    [Test]
    [Arguments(0.0, 12.0)]
    [Arguments(45.0, 12.0)]
    [Arguments(90.0, 0.0)]
    public async Task DayLengthHours_WithValidLatitude_ReturnsExpectedRange(double latitude, double expectedMinimum)
    {
        var date = new DateTime(2024, 3, 21, 0, 0, 0, DateTimeKind.Utc);

        var dayLength = PhotoperiodCalculator.DayLengthHours(latitude,date );

        await Assert.That(dayLength >= expectedMinimum - 0.01).IsTrue();
        await Assert.That(dayLength <= 24.0).IsTrue();
    }

    [Test]
    [Arguments(-91.0)]
    [Arguments(91.0)]
    public async Task DayLengthHours_WithInvalidLatitude_ThrowsArgumentOutOfRangeException(double latitude)
    {
        var date = new DateTime(2024, 6, 21, 0, 0, 0, DateTimeKind.Utc);

        var thrown = ThrowsArgumentOutOfRangeException(() => PhotoperiodCalculator.DayLengthHours(latitude, date));

        await Assert.That(thrown).IsTrue();
    }

    [Test]
    [Arguments(-90.0)]
    [Arguments(90.0)]
    public async Task DayLengthHours_WithPolarLatitudes_ReturnsValidRange(double latitude)
    {
        var date = new DateTime(2024, 12, 21, 0, 0, 0, DateTimeKind.Utc);

        var dayLength = PhotoperiodCalculator.DayLengthHours(latitude, date);

        await Assert.That(dayLength >= 0.0).IsTrue();
        await Assert.That(dayLength <= 24.0).IsTrue();
    }

    ////[Test]
    ////[Arguments(-0.833)]
    ////[Arguments(-6.0)]
    ////[Arguments(0.0)]
    ////public async Task DayLengthHours_WithDifferentSolarAltitudes_ReturnsValidRanges(double altitude)
    ////{
    ////    var date = new DateTime(2024, 6, 21, 0, 0, 0, DateTimeKind.Utc);

    ////    var dayLength = PhotoperiodCalculator.DayLengthHours(50.0, date, altitude);

    ////    await Assert.That(dayLength >= 0.0).IsTrue();
    ////    await Assert.That(dayLength <= 24.0).IsTrue();
    ////}

    [Test]
    [Arguments(2024, 45.0, 12.0)]
    public async Task RangeAtOrAbove_WithValidThreshold_ReturnsValidRange(int year, double latitude, double targetHours)
    {
        var result = PhotoperiodCalculator.RangeAtOrAbove(year, latitude, targetHours);

        await Assert.That(result.HasValue).IsTrue();
        await Assert.That(result!.Value.First <= result.Value.Last).IsTrue();
    }

    [Test]
    [Arguments(2024, 45.0, 25.0)]
    public async Task RangeAtOrAbove_WithThresholdAbove24_ReturnsNull(int year, double latitude, double targetHours)
    {
        var result = PhotoperiodCalculator.RangeAtOrAbove(year, latitude, targetHours);

        await Assert.That(result.HasValue).IsFalse();
    }

    [Test]
    [Arguments(2024, 45.0, 0.0)]
    public async Task RangeAtOrAbove_WithZeroThreshold_ReturnsFullYear(int year, double latitude, double targetHours)
    {
        var expectedFirst = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var expectedLast = new DateTime(year, 12, 31, 0, 0, 0, DateTimeKind.Utc);

        var result = PhotoperiodCalculator.RangeAtOrAbove(year, latitude, targetHours);

        await Assert.That(result.HasValue).IsTrue();
        await Assert.That(result!.Value.First).IsEqualTo(expectedFirst);
        await Assert.That(result.Value.Last).IsEqualTo(expectedLast);
    }
    [Test]
    [Arguments(13.5, 13, 30, 0)]
    [Arguments(0.0, 0, 0, 0)]
    [Arguments(23.999, 23, 59, 56)]
    public async Task TimeOnlyFromHours_ConvertsFractionalHours(double hours, int expectedHour, int expectedMinute, int expectedSecond)
    {
        var time = PhotoperiodCalculator.TimeOnlyFromHours(hours);
        await Assert.That(time.Hour).IsEqualTo(expectedHour);
        await Assert.That(time.Minute).IsEqualTo(expectedMinute);
        await Assert.That(time.Second).IsEqualTo(expectedSecond);
    }

    [Test]
    [Arguments(45.0, 10.0)]
    [Arguments(-30.0, 100.0)]
    public async Task DayLengthHours_LongitudeOverload_IgnoresLongitude(double latitude, double longitude)
    {
        var date = new DateTime(2024, 6, 21, 0, 0, 0, DateTimeKind.Utc);
        var h1 = PhotoperiodCalculator.DayLengthHours(latitude, date);
        var h2 = PhotoperiodCalculator.DayLengthHours(latitude, longitude, date);
        await Assert.That(h1).IsEqualTo(h2);
    }

    [Test]
    [Arguments(2024, 0.0)]
    [Arguments(2024, 45.0)]
    [Arguments(2024, -45.0)]
    public async Task RangeAtOrAbove_Threshold24_ReturnsFirstAndLastIfMet(int year, double latitude)
    {
        var result = PhotoperiodCalculator.RangeAtOrAbove(year, latitude, 24.0);
        // At equator, never met; at poles, met at solstice; at mid-latitude, likely never met
        // Just check for null or valid tuple
        if (result.HasValue)
        {
            await Assert.That(result.Value.First <= result.Value.Last).IsTrue();
        }
        else
        {
            await Assert.That(result).IsNull();
        }
    }

    [Test]
    [Arguments(2024)]
    [Arguments(2023)]
    public async Task RangeAtOrAbove_WithDifferentYears_ReturnsValidResults(int year)
    {
        var result = PhotoperiodCalculator.RangeAtOrAbove(year, 50.0, 10.0);

        await Assert.That(result.HasValue).IsTrue();
    }

    [Test]
    [Arguments(0.0, 0.0, 12.0)]
    [Arguments(50.0, 172.0, 16.0)]
    [Arguments(50.0, 355.0, 8.0)]
    public async Task DayLengthHours_SeasonalVariation_DemonstratesExpectedTrend(double latitude, double dayOfYear, double expectedApproximate)
    {
        var date = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(dayOfYear);

        var dayLength = PhotoperiodCalculator.DayLengthHours(latitude, date);

        await Assert.That(Math.Abs(dayLength - expectedApproximate) <= 2.0).IsTrue();
    }

    [Test]
    [Arguments(2024, 0.0)]
    [Arguments(2024, 50.0)]
    [Arguments(2024, -50.0)]
    public async Task DayLengthHours_WithLeapYearFebruary29_ReturnsValidValue(int year, double latitude)
    {
        var date = new DateTime(year, 2, 29, 0, 0, 0, DateTimeKind.Utc);

        var dayLength = PhotoperiodCalculator.DayLengthHours(latitude, date);

        await Assert.That(dayLength >= 0.0).IsTrue();
        await Assert.That(dayLength <= 24.0).IsTrue();
    }

    ////[Test]
    ////[Arguments(2024, 45.0, -0.833)]
    ////[Arguments(2023, 30.0, -6.0)]
    ////public async Task RangeAtOrAbove_BoundaryDatesAreInclusive(int year, double latitude, double solarAltitude)
    ////{
    ////    var targetHours = 12.0;
    ////    var result = PhotoperiodCalculator.RangeAtOrAbove(year, latitude, targetHours, solarAltitude);

    ////    if (result.HasValue)
    ////    {
    ////        var firstDayLength = PhotoperiodCalculator.DayLengthHours(result.Value.First, latitude, solarAltitude);
    ////        var lastDayLength = PhotoperiodCalculator.DayLengthHours(result.Value.Last, latitude, solarAltitude);

    ////        await Assert.That(firstDayLength >= targetHours).IsTrue();
    ////        await Assert.That(lastDayLength >= targetHours).IsTrue();
    ////    }
    ////    else
    ////    {
    ////        return;
    ////    }
    ////}

    [Test]
    [Arguments(0.0)]
    [Arguments(45.0)]
    [Arguments(-45.0)]
    public async Task DayLengthHours_DateComponentIgnoresTime_SameResultForDifferentTimes(double latitude)
    {
        var date1 = new DateTime(2024, 6, 21, 0, 0, 0, DateTimeKind.Utc);
        var date2 = new DateTime(2024, 6, 21, 23, 59, 59, DateTimeKind.Utc);

        var dayLength1 = PhotoperiodCalculator.DayLengthHours(latitude, date1);
        var dayLength2 = PhotoperiodCalculator.DayLengthHours(latitude, date2);

        await Assert.That(dayLength1).IsEqualTo(dayLength2);
    }

    [Test]
    [Arguments(2024, 0.0)]
    [Arguments(2024, 89.9)]
    [Arguments(2024, -89.9)]
    public async Task RangeAtOrAbove_NegativeThreshold_ReturnsFullYear(int year, double latitude)
    {
        var expectedFirst = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var expectedLast = new DateTime(year, 12, 31, 0, 0, 0, DateTimeKind.Utc);

        var result = PhotoperiodCalculator.RangeAtOrAbove(year, latitude, -1.0);

        await Assert.That(result.HasValue).IsTrue();
        await Assert.That(result!.Value.First).IsEqualTo(expectedFirst);
        await Assert.That(result.Value.Last).IsEqualTo(expectedLast);
    }

    private static bool ThrowsArgumentOutOfRangeException(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (ArgumentOutOfRangeException)
        {
            return true;
        }
    }
}
