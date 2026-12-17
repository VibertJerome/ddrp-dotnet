// Ignore Spelling: perc

using System;
using System.Collections.Generic;
using System.Linq;

namespace DDRP.Engine.Cohorts;

/// <summary>
/// Provides methods for calculating cohort distributions based on input data.
/// </summary>
public class CohortDistribution
{
    #region Public Methods

    /// <summary>
    /// Calculates the means and weights of cohorts based on the given distribution, number of cohorts, and percentage.
    /// </summary>
    /// <param name="dist">A list of tuples representing the distribution, where each tuple contains an x value and a y value.</param>
    /// <param name="numberOfCohorts">The number of cohorts to divide the distribution into.</param>
    /// <param name="perc">The percentage of the distribution to consider, between 0 and 1.</param>
    /// <returns>
    /// A list of tuples, where each tuple contains:
    /// <list type="bullet">
    /// <item><description>The mean value of the cohort.</description></item>
    /// <item><description>The weight of the cohort.</description></item>
    /// </list>
    /// </returns>
    /// <exception cref="ArgumentException">
    /// Thrown if:
    /// <list type="bullet">
    /// <item><description>The distribution is null or contains fewer than two points.</description></item>
    /// <item><description>The number of cohorts is less than 1.</description></item>
    /// <item><description>The percentage is less than or equal to 0 or greater than 1.</description></item>
    /// <item><description>Any x value in the distribution is negative.</description></item>
    /// <item><description>Any y value in the distribution is less than 0 or greater than 1.</description></item>
    /// <item><description>The sum of y values in the distribution is not positive.</description></item>
    /// <item><description>Appropriate percentile values cannot be found in the distribution.</description></item>
    /// </list>
    /// </exception>
    public static List<(double Mean, double Weight)> CalculateCohortDistribution(List<(double x, double y)> dist, int numberOfCohorts, double perc)
    {
        if (dist == null || dist.Count < 2)
            throw new ArgumentException("Distribution must contain at least two points");

        if (numberOfCohorts < 1)
            throw new ArgumentException("Number of cohorts must be at least 1");

        if (Math.Round(perc, 3) <= 0 || perc > 1)
            throw new ArgumentException("Percentage must be between 0 and 1 (equal to 1 is authorized");

        if (dist.Any(p => p.x < 0))
            throw new ArgumentException("x values must be non-negative");

        if (dist.Any(p => p.y < 0 || p.y > 1))
            throw new ArgumentException("y values must be between 0 and 1");

        // Sort and calculate CDF
        var sortedDist = dist.OrderBy(p => p.x).ToList();
        var sum = sortedDist.Sum(p => p.y);

        if (sum <= 0)
            throw new ArgumentException("Sum of y values must be positive");

        // Calculate CDF
        var cdfValues = new List<(double x, double y, double CDF)>();
        double cumulative = 0;

        foreach (var (x, y) in sortedDist)
        {
            cumulative += y / sum;
            cdfValues.Add((x, y, cumulative));
        }

        // Find CDF value at x - the critical function where the original R code had issues
        double ReturnClosestValue(double xval)
        {
            for (var i = 0; i < cdfValues.Count; i++)
            {
                if (cdfValues[i].x > xval)
                {
                    return cdfValues[i].CDF;
                }
            }

            // If no values greater than xval are found, return the maximum CDF value
            // This avoids the NaN issue in the original code
            return cdfValues.Last().CDF;
        }

        // Calculate bounds
        var low = (1 - perc) / 2;
        var high = 1 - (1 - perc) / 2;

        // Find low and high x values, with error checking
        double lowX;
        double highX;

        try
        {
            lowX = cdfValues.First(p => p.CDF > low).x;
            highX = perc == 1 ? cdfValues.Last().x : cdfValues.First(p => Math.Round(p.CDF, 10) > high).x;
        }
        catch (InvalidOperationException)
        {
            throw new ArgumentException("Cannot find appropriate percentile values in the distribution. Check your data.");
        }

        // Create bounds array with the same floating-point operations as R seq(low, high, length.out = n + 1):
        // from + i * ((to - from) / n). Computing (to - from) * i / n instead can move a bound by one ulp onto a
        // grid point and read the CDF one point away (upstream FCM: 0.0015 of weight between cohorts 3 and 4).
        var bounds = new double[numberOfCohorts + 1];
        var step = (highX - lowX) / numberOfCohorts;
        for (var i = 0; i <= numberOfCohorts; i++)
        {
            bounds[i] = lowX + i * step;
        }

        // Keep the end points exact, like R seq(low, high): a last bound one ulp below highX
        // would read the CDF one grid point early and shrink the last cohort weight.
        bounds[0] = lowX;
        bounds[numberOfCohorts] = highX;

        // Calculate means and weights
        var result = new List<(double Mean, double Weight)>();

        for (var i = 0; i < numberOfCohorts; i++)
        {
            var mean = (bounds[i] + bounds[i + 1]) / 2;
            var cdf1 = ReturnClosestValue(bounds[i]);
            var cdf2 = ReturnClosestValue(bounds[i + 1]);
            var weight = cdf2 - cdf1;

            // Ensure no negative weights (which can be a sign of errors)
            if (weight < 0)
            {
                weight = 0;
            }

            result.Add((mean, weight));
        }

        // Normalize weights to sum to perc (as a final safety check)
        var weightSum = result.Sum(r => r.Weight);
        if (weightSum > 0 && Math.Abs(weightSum - perc) > 0.01)
        {
            var scaleFactor = perc / weightSum;
            result = [.. result.Select(r => (r.Mean, r.Weight * scaleFactor))];
        }

        return result;
    }
    #endregion Public Methods
}
