// Ignore Spelling: distro Erf Acklam Acklam's

using System;

namespace Ddrp_Dotnet.Engine.Code;

/// <summary>
/// Provides mathematical extension methods for various calculations, including normal and log-normal distributions.
/// </summary>
public static class MathExtension
{
    /// <summary>
    /// Converts parameters of a normal distribution to a log-normal distribution.
    /// </summary>
    /// <param name="mean">The mean of the normal distribution.</param>
    /// <param name="sd">The standard deviation of the normal distribution.</param>
    /// <returns>A tuple containing the mean and standard deviation of the log-normal distribution.</returns>
    public static (double meanlog, double sdlog) NormalToLogNormal(double mean, double sd)
    {
        var meanlog = Math.Log(mean * mean / Math.Sqrt(mean * mean + sd * sd));
        var sdlog = Math.Sqrt(Math.Log(1 + sd * sd / (mean * mean)));
        return (meanlog, sdlog);
    }

    /// <summary>
    /// Calculates the probability density function (PDF) of a normal distribution.
    /// </summary>
    /// <param name="x">The value for which the density is calculated.</param>
    /// <param name="mean">The mean of the normal distribution.</param>
    /// <param name="distroVar">The variance of the normal distribution.</param>
    /// <returns>The probability density at the given value.</returns>
    /// <exception cref="ArgumentException">Thrown if the variance is less than or equal to zero.</exception>
    public static double NormalDensity(double x, double mean, double distroVar)
    {
        var stdDev = Math.Sqrt(distroVar); // Standard deviation is the square root of variance
        return 1 / (stdDev * Math.Sqrt(2 * Math.PI)) * Math.Exp(-0.5 * Math.Pow((x - mean) / stdDev, 2));
    }



    /// <summary>
    /// Calculates the probability density function (PDF) of a log-normal distribution.
    /// </summary>
    /// <param name="x">The value for which the density is calculated.</param>
    /// <param name="meanLog">The mean of the log-normal distribution in log space.</param>
    /// <param name="sdLog">The standard deviation of the log-normal distribution in log space.</param>
    /// <returns>The probability density at the given value.</returns>
    public static double LogNormalDensity(double x, double meanLog, double sdLog)
    {
        if (x <= 0) return 0;
        return 1 / (x * sdLog * Math.Sqrt(2 * Math.PI)) * Math.Exp(-0.5 * Math.Pow((Math.Log(x) - meanLog) / sdLog, 2));
    }

    /// <summary>
    /// Placeholder for calculating the probability density function (PDF) of a skewed normal distribution.
    /// </summary>
    /// <param name="x">The value for which the density is calculated.</param>
    /// <param name="mean">The mean of the skewed normal distribution.</param>
    /// <param name="sd">The standard deviation of the skewed normal distribution.</param>
    /// <param name="xi">The skewness parameter of the skewed normal distribution.</param>
    /// <returns>The probability density at the given value.</returns>
    public static double SkewedNormalDensity(double x, double mean, double sd, double xi)
    {
        // Placeholder for skewed normal density function
        // Implement using a library or custom formula
        return 0;
    }

    /// <summary>
    /// Approximates the error function (erf) using a numerical approximation.
    /// </summary>
    /// <param name="x">The value for which the error function is calculated.</param>
    /// <returns>The approximate value of the error function at the given value.</returns>
    public static double Erf(double x)
    {
        // Approximation of the error function
        var t = 1.0 / (1.0 + 0.5 * Math.Abs(x));
        var tau = t * Math.Exp(-x * x - 1.26551223 +
                                  1.00002368 * t +
                                  0.37409196 * Math.Pow(t, 2) +
                                  0.09678418 * Math.Pow(t, 3) -
                                  0.18628806 * Math.Pow(t, 4) +
                                  0.27886807 * Math.Pow(t, 5) -
                                  1.13520398 * Math.Pow(t, 6) +
                                  1.48851587 * Math.Pow(t, 7) -
                                  0.82215223 * Math.Pow(t, 8) +
                                  0.17087277 * Math.Pow(t, 9));
        return x >= 0 ? 1 - tau : tau - 1;
    }

    /// <summary>
    /// Calculates the inverse cumulative distribution function (CDF) of a normal distribution using Acklam's method.
    /// </summary>
    /// <param name="p">The probability value for which the inverse CDF is calculated.</param>
    /// <returns>The value corresponding to the given probability in the normal distribution.</returns>
    public static double InverseNormalCDF(double p)
    {
        if (p <= 0 || p <= 0.000000000000001) return double.NegativeInfinity;
        if (p >= 1 || p >= 0.999999999999999) return double.PositiveInfinity;

        // Coefficients for the rational approximation
        double[] a = [-3.969683028665376e+01, 2.209460984245205e+02, -2.759285104469687e+02, 1.383577518672690e+02, -3.066479806614716e+01, 2.506628277459239e+00];
        double[] b = [-5.447609879822406e+01, 1.615858368580409e+02, -1.556989798598866e+02, 6.680131188771972e+01, -1.328068155288572e+01];
        double[] c = [-7.784894002430293e-03, -3.223964580411365e-01, -2.400758277161838e+00, -2.549732539343734e+00, 4.374664141464968e+00, 2.938163982698783e+00];
        double[] d = [7.784695709041462e-03, 3.224671290700398e-01, 2.445134137142996e+00, 3.754408661907416e+00];

        // Define break-points
        var plow = 0.02425;
        var phigh = 1 - plow;

        double q, r;

        // Lower region
        if (p < plow)
        {
            q = Math.Sqrt(-2 * Math.Log(p));
            return (((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5]) /
                   ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1);
        }

        // Upper region
        if (phigh < p)
        {
            q = Math.Sqrt(-2 * Math.Log(1 - p));
            return -(((((c[0] * q + c[1]) * q + c[2]) * q + c[3]) * q + c[4]) * q + c[5]) /
                    ((((d[0] * q + d[1]) * q + d[2]) * q + d[3]) * q + 1);
        }

        // Central region
        q = p - 0.5;
        r = q * q;
        return (((((a[0] * r + a[1]) * r + a[2]) * r + a[3]) * r + a[4]) * r + a[5]) * q /
               (((((b[0] * r + b[1]) * r + b[2]) * r + b[3]) * r + b[4]) * r + 1);
    }

    /// <summary>
    /// Calculates the cumulative distribution function (CDF) of a normal distribution.
    /// </summary>
    /// <param name="x">The value for which the CDF is calculated.</param>
    /// <returns>The cumulative probability up to the given value.</returns>
    public static double NormalCDF(double x)
    {
        // Use the manually implemented Erf function
        return 0.5 * (1 + Erf(x / Math.Sqrt(2)));
    }
}
