// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum

using System.Collections.Generic;

namespace Ddrp_Dotnet.Engine.Code;

// Cohort weights for population modeling
public class CohortData
{
    #region Public Constructors

    public CohortData(int numCohorts, double perc)
    {
        NumCohorts = numCohorts;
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
        var low = MathExtension.InverseNormalCDF((1 - perc) / 2);
        var high = MathExtension.InverseNormalCDF(1 - (1 - perc) / 2);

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
