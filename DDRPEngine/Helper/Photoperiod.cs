using System;

namespace Ddrp_Dotnet.Engine.Helper;

/// <summary>
/// Provides methods to calculate photoperiod (day length) based on date and latitude using the NOAA Excel algorithm.
/// </summary>
/// <remarks>
/// This implementation is a direct translation of the NOAA Solar Calculator Excel algorithm:
/// https://gml.noaa.gov/grad/solcalc/calcdetails.html
/// It computes day length using Julian Day, solar declination, hour angle, and sunlight duration.
/// No external dependencies required.
/// </remarks>
public static class PhotoperiodCalculator
{
    /// <summary>
    /// Returns the first and last date (inclusive) in a year where daylength is at or above the target threshold.
    /// If the threshold is never met, returns null.
    /// </summary>
    /// <param name="year">Calendar year.</param>
    /// <param name="latitudeDeg">Latitude in degrees [-90, +90].</param>
    /// <param name="targetHours">Target day length threshold in hours.</param>
    /// <param name="zenithDeg">Zenith angle in degrees (default 90.833).</param>
    /// <returns>Tuple of first and last matching date if at least one day meets the threshold; otherwise null.</returns>
    public static (DateTime First, DateTime Last)? RangeAtOrAbove(int year, double latitudeDeg,
        double targetHours,
        double zenithDeg = StandardSunriseSunsetZenithDeg)
    {
        if (targetHours > 24.0)
            return null;

        DateTime start = new(year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        int days = DateTime.IsLeapYear(year) ? 366 : 365;

        if (targetHours <= 0.0)
            return (start, start.AddDays(days - 1));

        DateTime? first = null;
        DateTime? last = null;

        for (int i = 0; i < days; i++)
        {
            var d = start.AddDays(i);
            var dl = DayLengthHours(latitudeDeg, d, zenithDeg);
            if (dl >= targetHours && first == null) first = d.Date;
            if (dl >= targetHours) last = d.Date;
        }

        return first.HasValue ? (first.Value, last!.Value) : null;
    }

    /// <summary>
    /// Standard zenith angle (degrees) for sunrise/sunset definition (90.833 = apparent sunrise/sunset).
    /// </summary>
    public const double StandardSunriseSunsetZenithDeg = 90.833;

    /// <summary>
    /// Converts fractional hours to a TimeOnly instance.
    /// </summary>
    /// <param name="hours">Fractional hours (e.g., 13.5 = 13:30:00).</param>
    /// <returns>TimeOnly representing the time.</returns>
    public static TimeOnly TimeOnlyFromHours(double hours)
    {
        int h = (int)hours;
        int m = (int)((hours - h) * 60);
        int s = (int)(((hours - h) * 60 - m) * 60);
        return new TimeOnly(h, m, s);
    }

    /// <summary>
    /// Overload that accepts longitude but ignores it (day length does not depend on longitude).
    /// </summary>
    /// <param name="latitudeDeg">Latitude in degrees [-90, +90].</param>
    /// <param name="longitudeDeg">Longitude in degrees (ignored).</param>
    /// <param name="date">Date for calculation.</param>
    /// <param name="zenithDeg">Zenith angle in degrees (default 90.833).</param>
    /// <returns>Day length in hours.</returns>
    public static double DayLengthHours(double latitudeDeg, double longitudeDeg, DateTime date, double zenithDeg = StandardSunriseSunsetZenithDeg)
        => DayLengthHours(latitudeDeg, date, zenithDeg);

    /// <summary>
    /// Returns day length in hours for the given date and latitude using the NOAA algorithm.
    /// </summary>
    /// <param name="latitudeDeg">Latitude in degrees [-90, +90].</param>
    /// <param name="date">Date for calculation.</param>
    /// <param name="zenithDeg">Zenith angle in degrees (default 90.833).</param>
    /// <returns>Day length in hours, from 0 to 24.</returns>
    /// <remarks>
    /// Implements the algorithm from NOAA Solar Calculator :
    /// - Julian Day -> Julian Century
    /// - Sun declination (via apparent longitude and obliquity correction)
    /// - Hour Angle Sunrise
    /// - Sunlight Duration (minutes) = 8 * HA Sunrise (deg)
    /// - Daylength = minutes / 60
    /// </remarks>
    public static double DayLengthHours(double latitudeDeg, DateTime date, double zenithDeg = StandardSunriseSunsetZenithDeg)
    {
        if (latitudeDeg < -90.0 || latitudeDeg > 90.0)
            throw new ArgumentOutOfRangeException(nameof(latitudeDeg), latitudeDeg, "Latitude must be in the range [-90, 90] degrees.");

        // For daily daylength, use ~solar noon (fractional day 0.5).
        double jd = JulianDay(date.Date, 0.5);
        double t = (jd - 2451545.0) / 36525.0; // Julian Century

        // --- NOAA spreadsheet chain ---
        double L0 = Mod(280.46646 + t * (36000.76983 + t * 0.0003032), 360.0);               // Geom Mean Long Sun (deg)
        double M = 357.52911 + t * (35999.05029 - 0.0001537 * t);                           // Geom Mean Anom Sun (deg)
        double e = 0.016708634 - t * (0.000042037 + 0.0000001267 * t);                      // Eccent Earth Orbit

        double C =
            SinD(M) * (1.914602 - t * (0.004817 + 0.000014 * t))
          + SinD(2 * M) * (0.019993 - 0.000101 * t)
          + SinD(3 * M) * 0.000289;                                                          // Sun Eq of Ctr

        double trueLong = L0 + C;                                                             // Sun True Long (deg)

        // Sun App Long (deg): trueLong - 0.00569 - 0.00478*sin(omega)
        double omega = 125.04 - 1934.136 * t;
        double lambda = trueLong - 0.00569 - 0.00478 * SinD(omega);

        // Mean Obliq Ecliptic (deg)
        double meanObliq =
            23.0 + (26.0 + (21.448 - t * (46.815 + t * (0.00059 - t * 0.001813))) / 60.0) / 60.0;

        // Obliq Corr (deg): meanObliq + 0.00256*cos(omega)
        double obliqCorr = meanObliq + 0.00256 * CosD(omega);

        // Sun Declin (deg): asin(sin(obliqCorr)*sin(lambda))
        double declDeg = AsinD(SinD(obliqCorr) * SinD(lambda));

        // --- HA Sunrise (deg) ---
        // W = DEGREES(ACOS(COS(zenith) / (COS(lat)*COS(decl)) - TAN(lat)*TAN(decl)))
        // Excel formula structure:
        // ACOS( COS(Z) / (COS(lat)*COS(decl)) - TAN(lat)*TAN(decl) )
        double latRad = Deg2Rad(latitudeDeg);
        double declRad = Deg2Rad(declDeg);
        double zRad = Deg2Rad(zenithDeg);

        double arg = (Math.Cos(zRad) / (Math.Cos(latRad) * Math.Cos(declRad))) - (Math.Tan(latRad) * Math.Tan(declRad));

        // Numeric safety (prevents NaN due to rounding)
        arg = Math.Max(-1.0, Math.Min(1.0, arg));

        double haRad = Math.Acos(arg);
        double haDeg = Rad2Deg(haRad);

        // Sunlight Duration (minutes) = 8 * HA Sunrise (deg)
        double sunlightMinutes = 8.0 * haDeg;

        // Polar safety (Excel doesn’t clamp explicitly; this avoids weird results at high latitudes)
        if (sunlightMinutes < 0) return 0;
        if (sunlightMinutes > 1440) return 24;

        return sunlightMinutes / 60.0;
    }

    /// <summary>
    /// Computes the Julian Day for a given date and fractional day.
    /// </summary>
    /// <param name="date">Date (UTC).</param>
    /// <param name="timeFractionDays">Fractional day (e.g., 0.5 = noon).</param>
    /// <returns>Julian Day number.</returns>
    private static double JulianDay(DateTime date, double timeFractionDays)
    {
        int y = date.Year;
        int m = date.Month;
        double d = date.Day + timeFractionDays;

        if (m <= 2) { y -= 1; m += 12; }

        int A = y / 100;
        int B = 2 - A + (A / 4);

        double jd =
            Math.Floor(365.25 * (y + 4716))
          + Math.Floor(30.6001 * (m + 1))
          + d + B - 1524.5;

        return jd;
    }

    /// <summary>
    /// Computes a positive modulus (Excel-like).
    /// </summary>
    private static double Mod(double a, double m)
    {
        double r = a % m;
        return (r < 0) ? r + m : r;
    }

    /// <summary>
    /// Converts degrees to radians.
    /// </summary>
    private static double Deg2Rad(double d) => d * Math.PI / 180.0;

    /// <summary>
    /// Converts radians to degrees.
    /// </summary>
    private static double Rad2Deg(double r) => r * 180.0 / Math.PI;

    /// <summary>
    /// Sine of angle in degrees.
    /// </summary>
    private static double SinD(double deg) => Math.Sin(Deg2Rad(deg));

    /// <summary>
    /// Cosine of angle in degrees.
    /// </summary>
    private static double CosD(double deg) => Math.Cos(Deg2Rad(deg));

    /// <summary>
    /// Tangent of angle in degrees.
    /// </summary>
    private static double TanD(double deg) => Math.Tan(Deg2Rad(deg));

    /// <summary>
    /// Arcsine in degrees, clamps input to [-1, 1].
    /// </summary>
    private static double AsinD(double x) => Rad2Deg(Math.Asin(Math.Max(-1.0, Math.Min(1.0, x))));
}

