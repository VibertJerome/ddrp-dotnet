using System;

namespace Ddrp_Dotnet.Engine.Helper;

/// <summary>
/// Calculs de degrés-jours.
/// Méthodes déterministes et unitaires, sans état externe.
/// </summary>
public static class DegreeDayExtension
{
    /// <summary>
    /// Computes daily degree-days using the provided method name.
    /// Supports: "average", "triangle", "singlesine" (case-insensitive, tolerates spaces/underscores).
    /// </summary>
    public static double ComputeDegreeDays(
        double maximumTemperature,
        double minimumTemperature,
        double lowerThreshold,
        double upperThreshold,
        DegreeDayMethod method)
    {
        return method switch
        {
            DegreeDayMethod.Average => ComputeAverageDegreeDays(maximumTemperature, minimumTemperature, lowerThreshold, upperThreshold),
            DegreeDayMethod.Triangle => ComputeTriangleDegreeDays(maximumTemperature, minimumTemperature, lowerThreshold, upperThreshold),
            DegreeDayMethod.SingleSine => ComputeSingleSineDegreeDays(maximumTemperature, minimumTemperature, lowerThreshold, upperThreshold),
            _ => ComputeTriangleDegreeDays(maximumTemperature, minimumTemperature, lowerThreshold, upperThreshold)
        };
    }

    /// <summary>
    /// Méthode de la moyenne avec plafond supérieur horizontal.
    /// </summary>
    public static double ComputeAverageDegreeDays(
        double maximumTemperature,
        double minimumTemperature,
        double lowerThreshold,
        double upperThreshold)
    {
        if (maximumTemperature < lowerThreshold) return 0;
        if (minimumTemperature > upperThreshold) return 0;

        var averageTemperature = (maximumTemperature + minimumTemperature) / 2.0;
        var cappedAverage = Math.Min(averageTemperature, upperThreshold);

        return Math.Max(0, cappedAverage - lowerThreshold);
    }

    /// <summary>
    /// Méthode triangulaire avec plafond supérieur horizontal.
    /// </summary>
    public static double ComputeTriangleDegreeDays(
        double maximumTemperature,
        double minimumTemperature,
        double lowerThreshold,
        double upperThreshold)
    {
        var aboveLower = AverageAboveThresholdTriangle(minimumTemperature, maximumTemperature, lowerThreshold);
        var aboveUpper = AverageAboveThresholdTriangle(minimumTemperature, maximumTemperature, upperThreshold);

        return Math.Max(0, aboveLower - aboveUpper);
    }

    /// <summary>
    /// Méthode sinus simple avec plafond supérieur horizontal.
    /// </summary>
    public static double ComputeSingleSineDegreeDays(
        double maximumTemperature,
        double minimumTemperature,
        double lowerThreshold,
        double upperThreshold)
    {
        var aboveLower = AverageAboveThresholdSine(minimumTemperature, maximumTemperature, lowerThreshold);
        var aboveUpper = AverageAboveThresholdSine(minimumTemperature, maximumTemperature, upperThreshold);

        return Math.Max(0, aboveLower - aboveUpper);
    }

    /// <summary>
    /// Retourne la moyenne de (T - seuil) quand T suit un triangle journalier et dépasse le seuil.
    /// </summary>
    private static double AverageAboveThresholdTriangle(
        double minimumTemperature,
        double maximumTemperature,
        double threshold)
    {
        if (maximumTemperature <= threshold) return 0;

        if (Math.Abs(maximumTemperature - minimumTemperature) < 1e-9)
        {
            return Math.Max(0, maximumTemperature - threshold);
        }

        if (minimumTemperature >= threshold)
        {
            var averageTemperature = (maximumTemperature + minimumTemperature) / 2.0;
            return Math.Max(0, averageTemperature - threshold);
        }

        var span = maximumTemperature - minimumTemperature;
        var headroom = maximumTemperature - threshold;

        return headroom * headroom / (2.0 * span);
    }

    /// <summary>
    /// Retourne la moyenne de (T - seuil) quand T suit un sinus journalier et dépasse le seuil.
    /// </summary>
    private static double AverageAboveThresholdSine(
        double minimumTemperature,
        double maximumTemperature,
        double threshold)
    {
        if (maximumTemperature <= threshold) return 0;

        var averageTemperature = (maximumTemperature + minimumTemperature) / 2.0;
        var amplitude = (maximumTemperature - minimumTemperature) / 2.0;

        if (Math.Abs(amplitude) < 1e-12)
        {
            return Math.Max(0, averageTemperature - threshold);
        }

        if (minimumTemperature >= threshold)
        {
            return Math.Max(0, averageTemperature - threshold);
        }

        var ratio = (threshold - averageTemperature) / amplitude;
        var clampedRatio = Math.Clamp(ratio, -1.0, 1.0);
        var angle = Math.Acos(clampedRatio);

        var area = (averageTemperature - threshold) * angle + amplitude * Math.Sin(angle);

        return area / Math.PI;
    }
}
