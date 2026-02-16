using System;

namespace Ddrp_Dotnet.Engine.Helper;

/// <summary>
/// Provides methods to calculate photoperiod (day length) based on date and latitude.
/// </summary>
/// <remarks>
/// This implementation is fully self-contained and relies on public astronomical approximations
/// expressed directly in source code.
/// No external runtime service, proprietary dataset, or non-system dependency is required.
/// </remarks>
public static class PhotoperiodCalculator
{
    private const double TwoPi = 2.0 * Math.PI;

    // Common definition for "apparent" sunrise/sunset:
    // includes atmospheric refraction (~34') + solar radius (~16') => ~50' = 0.833°
    /// <summary>
    /// Standard solar altitude (in degrees) for defining sunrise/sunset.
    /// </summary>
    public const double StandardSunriseSunsetAltitudeDeg = -0.833;

    /// <summary>
    /// Returns day length in hours for the given date and latitude.
    /// Longitude/timezone are not needed for day length (only for local clock times of sunrise/sunset).
    /// </summary>
    /// <param name="date">Date (time component ignored; calculation is done at 12:00 UTC of that date).</param>
    /// <param name="latitudeDeg">Latitude in degrees [-90, +90].</param>
    /// <param name="solarAltitudeDeg">
    /// Solar altitude that defines "day".
    /// Use -0.833 for sunrise/sunset, -6 for civil twilight, etc.
    /// </param>
    /// <returns>Day length in hours, from 0 to 24.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="latitudeDeg"/> is outside [-90, +90].</exception>
    public static double DayLengthHours(DateTime date, double latitudeDeg,
                                        double solarAltitudeDeg = StandardSunriseSunsetAltitudeDeg)
    {
        if (latitudeDeg < -90.0 || latitudeDeg > 90.0)
            throw new ArgumentOutOfRangeException(nameof(latitudeDeg), "Latitude must be in [-90, +90].");

        // Use the provided calendar date as-is (time and kind intentionally ignored).
        // Noon UTC gives a stable daily declination representative for that date.
        var dtUtc = new DateTime(date.Year, date.Month, date.Day, 12, 0, 0, DateTimeKind.Utc);

        var decl = DeclinationFromSeasonalAngle(dtUtc); // radians

        var phi = DegToRad(latitudeDeg);
        var h0 = DegToRad(solarAltitudeDeg);
        var sinPhi = Math.Sin(phi);
        var cosPhi = Math.Cos(phi);
        var sinDecl = Math.Sin(decl);
        var cosDecl = Math.Cos(decl);

        // Sunrise/sunset hour angle:
        // cos(H0) = (sin(h0) - sin(phi)*sin(decl)) / (cos(phi)*cos(decl))
        var cosH0 = (Math.Sin(h0) - sinPhi * sinDecl) /
                    (cosPhi * cosDecl);

        // Clamp for polar regions:
        // cosH0 >= 1  => no sunrise (0 h)
        // cosH0 <= -1 => no sunset (24 h)
        if (cosH0 >= 1.0) return 0.0;
        if (cosH0 <= -1.0) return 24.0;

        var H0 = Math.Acos(cosH0); // radians
                                   // Day length = 2*H0 converted from radians of hour-angle to hours => 24*H0/pi
        return 24.0 * H0 / Math.PI;
    }

    /// <summary>
    /// Convenience: returns the first and last date (inclusive) in a year where daylength >= targetHours.
    /// If the threshold is never met, returns null.
    /// </summary>
    /// <param name="year">Calendar year.</param>
    /// <param name="latitudeDeg">Latitude in degrees [-90, +90].</param>
    /// <param name="targetHours">Target day length threshold in hours.</param>
    /// <param name="solarAltitudeDeg">Solar altitude used to define daylight.</param>
    /// <returns>First and last matching date if at least one day meets the threshold; otherwise null.</returns>
    public static (DateTime First, DateTime Last)? RangeAtOrAbove(int year, double latitudeDeg,
                                                                  double targetHours,
                                                                  double solarAltitudeDeg = StandardSunriseSunsetAltitudeDeg)
    {
        if (targetHours > 24.0)
        {
            return null;
        }

        DateTime start = new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var days = DateTime.IsLeapYear(year) ? 366 : 365;

        if (targetHours <= 0.0)
        {
            return (start, start.AddDays(days - 1));
        }

        DateTime? first = null;
        DateTime? last = null;

        for (var i = 0; i < days; i++)
        {
            var d = start.AddDays(i);
            var dl = DayLengthHours(d, latitudeDeg, solarAltitudeDeg);

            if (dl >= targetHours && first == null) first = d.Date;
            if (dl >= targetHours) last = d.Date;
        }

        return first.HasValue ? (first.Value, last!.Value) : null;
    }

    // -------------------- Solar declination (harmonic approximation) --------------------

    /// <summary>
    /// Computes solar declination from the seasonal angle using a harmonic approximation.
    /// The trigonometric series follows the commonly used Spencer/FAO-style formulation.
    /// </summary>
    private static double DeclinationFromSeasonalAngle(DateTime utc)
    {
        // Fractional year in radians, referenced to civil year start.
        // Noon UTC is used by caller to keep daily output stable.
        var dayIndex = utc.DayOfYear;
        var annualDenominator = DateTime.IsLeapYear(utc.Year) ? 366.0 : 365.0;
        var gamma = TwoPi * ((dayIndex - 1.0) / annualDenominator);

        var sinGamma = Math.Sin(gamma);
        var cosGamma = Math.Cos(gamma);
        var sin2Gamma = Math.Sin(2.0 * gamma);
        var cos2Gamma = Math.Cos(2.0 * gamma);
        var sin3Gamma = Math.Sin(3.0 * gamma);
        var cos3Gamma = Math.Cos(3.0 * gamma);

        return 0.006918
               - 0.399912 * cosGamma
               + 0.070257 * sinGamma
               - 0.006758 * cos2Gamma
               + 0.000907 * sin2Gamma
               - 0.002697 * cos3Gamma
               + 0.00148 * sin3Gamma;
    }

    private static double DegToRad(double deg) => deg * Math.PI / 180.0;
}

