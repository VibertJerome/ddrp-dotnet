// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum

using System.Collections.Generic;
using DDRP.Engine.Cohorts;

namespace DDRP.Engine.Cohorts;

/// <summary>
/// Cohort means and weights used to represent the overwintering emergence distribution.
/// </summary>
public class CohortData
{
    #region Public Fields

    /// <summary>
    /// Default fraction of the bounded emergence distribution covered by cohorts (0.5% excluded in each tail),
    /// as in R ddrp_v3. Single source of the default: a configuration overrides it with
    /// <c>DdrpConfiguration.CohortPercentage</c>. Unbounded lognormal cohorts ignore it.
    /// </summary>
    public const double DefaultPercentage = 0.99;

    #endregion Public Fields

    #region Public Constructors

    /// <summary>
    /// Creates cohort data for <paramref name="numCohorts"/> cohorts covering <paramref name="perc"/> of the population.
    /// </summary>
    /// <param name="numCohorts">Number of cohorts.</param>
    /// <param name="perc">Fraction of the population covered, greater than 0 and at most 1.</param>
    public CohortData(int numCohorts, double perc)
    {
        if (!double.IsFinite(perc) || perc <= 0 || perc > 1)
            throw new ArgumentOutOfRangeException(nameof(perc), "Cohort percentage must be greater than 0 and at most 1.");

        NumCohorts = numCohorts;
        CohortPercentage = perc;
        Means = [];
        Weights = [];

        // Generate cohort data based on normal distribution
        GenerateCohortDistribution(numCohorts, perc);
    }

    #endregion Public Constructors

    #region Public Properties

    public List<double> Means { get; set; }
    public int NumCohorts { get; set; }
    public List<double> Weights { get; set; }

    /// <summary>
    /// Gets the fraction of the population represented by these cohorts.
    /// </summary>
    public double CohortPercentage { get; }

    #endregion Public Properties

    #region Private Methods

    /// <summary>
    /// Generates the cohort distribution according to a normal law for population modeling.
    /// Calculates the bounds, means, and weights for each cohort.
    /// </summary>
    /// <param name="numStage">Number of cohorts to generate.</param>
    /// <param name="perc">Percentage of the population to include in the distribution (confidence interval).</param>
    private void GenerateCohortDistribution(int numStage, double perc)
    {
        // Simplified version of CohortVals function
        var excludedTailProbability = Math.Max((1 - perc) / 2, 1e-14);
        var low = MathExtension.InverseNormalCDF(excludedTailProbability);
        var high = MathExtension.InverseNormalCDF(1 - excludedTailProbability);

        var bounds = new double[numStage + 1];
        for (var i = 0; i <= numStage; i++)
        {
            bounds[i] = low + (high - low) * i / numStage;
        }

        for (var i = 0; i < numStage; i++)
        {
            var mean = (bounds[i] + bounds[i + 1]) / 2;
            Means.Add(mean);

            var weight = MathExtension.NormalCDF(bounds[i + 1]) - MathExtension.NormalCDF(bounds[i]);
            Weights.Add(weight);
        }
    }

    #endregion Private Methods
}
