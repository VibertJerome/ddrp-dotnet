// Ignore Spelling: distro perc lognormal

using System;
using System.Collections.Generic;
using System.Linq;
using DDRP.Engine.Cohorts;
using DDRP.Engine.Species;

namespace DDRP.Engine.Cohorts;

public static class DDRPExtension
{
    #region Public Methods

    public static (List<double> Means, List<double> Weights, double[,] DDMatrix, List<double> StageDD) ComputeCohortDegreeDayParameters(
        double? xDist1, double? xDist2, double distroMean, double distroVar, string distroShape, double distro_xi,
        int numberOfCohorts, double perc, PestParameters speciesParams)
    {
        if (distroShape == "lognormal" && xDist1 is null && xDist2 is null)
        {
            var (_, sigma) = GetLogNormalParameters(distroMean, distroVar);
            if (numberOfCohorts < 1)
                throw new ArgumentOutOfRangeException(nameof(numberOfCohorts));

            var unboundedMeans = new List<double>(numberOfCohorts);
            var unboundedWeights = new List<double>(numberOfCohorts);
            for (var i = 0; i < numberOfCohorts; i++)
            {
                var lower = MathExtension.InverseNormalCDF((double)i / numberOfCohorts);
                var upper = MathExtension.InverseNormalCDF((double)(i + 1) / numberOfCohorts);
                var weight = 1d / numberOfCohorts;
                // The conditional expectation also includes the tails extending to 0 and positive infinity.
                var mean = distroMean * (MathExtension.NormalCDF(upper - sigma)
                    - MathExtension.NormalCDF(lower - sigma)) / weight;
                if (!double.IsFinite(mean) || mean <= 0)
                    throw new ArgumentException("La loi log-normale ne permet pas de construire des cohortes finies.");
                unboundedMeans.Add(mean);
                unboundedWeights.Add(weight);
            }
            var thresholds = InitializeStageDDThresholds(speciesParams);
            return (unboundedMeans, unboundedWeights, BuildCohortStageMatrix(unboundedMeans, thresholds), thresholds);
        }

        if (xDist1 is not { } lowerBound || xDist2 is not { } upperBound)
            throw new ArgumentException("Les deux bornes doivent être renseignées, ou toutes deux absentes pour une loi log-normale.");

        // 1) Build distribution
        // Same floating-point operations as R seq(xdist1, xdist2, length.out = 1000): c(from, from + i * by, to).
        // Cohort bounds can fall exactly on grid points (Aphis spiraecola: 80..140, mean 107.5, variance 80), where
        // one ulp of difference reads the CDF one point away and moves 0.0025 of weight between cohorts.
        var gridStep = (upperBound - lowerBound) / 999D;
        var xDist = Enumerable.Range(0, 1000)
            .Select(i => i == 0 ? lowerBound : i == 999 ? upperBound : lowerBound + i * gridStep)
            .ToArray();

        double[] yDist;
        switch (distroShape)
        {
            case "normal":
                yDist = [.. xDist.Select(x => MathExtension.NormalDensity(x, distroMean, distroVar))];
                break;

            case "lognormal":
                var (meanlog, sdlog) = MathExtension.NormalToLogNormal(distroMean, Math.Sqrt(distroVar));
                yDist = [.. xDist.Select(x => MathExtension.LogNormalDensity(x, meanlog, sdlog))];
                break;

            case "normal_skewed":
                yDist = [.. xDist.Select(x => MathExtension.SkewedNormalDensity(x, distroMean, Math.Sqrt(distroVar), distro_xi))];
                break;

            default:
                throw new ArgumentException("Invalid distribution shape.");
        }

        var dist = xDist.Zip(yDist, (x, y) => (x, y)).ToList();

        // 2) Cohort distribution
        var cohort = new CohortDistribution();
        var res = CohortDistribution.CalculateCohortDistribution(dist, numberOfCohorts, perc: perc);
        List<double> means = [.. res.Select(m => m.Mean)];
        List<double> weights = [.. res.Select(m => m.Weight)];

        // 3) Degree-day matrix
        var stageDD = InitializeStageDDThresholds(speciesParams);
        var ddpar = BuildCohortStageMatrix(means, stageDD);

        return (means, weights, ddpar, stageDD);
    }

    /// <summary>Derives μ_ln and σ_ln from the mean in DD and variance in DD².</summary>
    public static (double Mu, double Sigma) GetLogNormalParameters(double mean, double variance)
    {
        if (!double.IsFinite(mean) || mean <= 0 || !double.IsFinite(variance) || variance <= 0)
            throw new ArgumentException("La moyenne et la variance log-normales doivent être finies et strictement positives.");
        var (mu, sigma) = MathExtension.NormalToLogNormal(mean, Math.Sqrt(variance));
        if (!double.IsFinite(mu) || !double.IsFinite(sigma) || sigma <= 0)
            throw new ArgumentException("Les paramètres logarithmiques de la distribution sont invalides.");
        return (mu, sigma);
    }

    /// <summary>
    /// Computes exact cumulative F0 maturation for an unbounded lognormal distribution
    /// of overwintering adults after the photoperiod biofix; null for other models.
    /// </summary>
    public static double? CalculateOverwinteringFemaleMaturation(PestParameters parameters, double degreeDaysSinceBiofix)
    {
        if (!parameters.HasUnboundedLogNormalDistribution
            || parameters.OverwinteringStage != Stages.OverwinteringAdult
            || parameters.StageOrder.FirstOrDefault() != Stages.OverwinteringAdult
            || !parameters.PhotoperiodBiofixHours.HasValue)
            return null;

        var (mu, sigma) = GetLogNormalParameters(parameters.DistroMean, parameters.DistroVar);
        if (!double.IsFinite(degreeDaysSinceBiofix))
            throw new ArgumentOutOfRangeException(nameof(degreeDaysSinceBiofix));
        return degreeDaysSinceBiofix <= 0 ? 0
            : 100d * MathExtension.NormalCDF((Math.Log(degreeDaysSinceBiofix) - mu) / sigma);
    }

    #endregion Public Methods

    #region Private Methods

    // Helper: Build cohort x stage matrix
    private static double[,] BuildCohortStageMatrix(List<double> cohortMeans, List<double> stageDD)
    {
        var nCohorts = cohortMeans.Count;
        var nStages = stageDD.Count;
        var ddpar = new double[nCohorts, nStages];
        for (var i = 0; i < nCohorts; i++)
        {
            ddpar[i, 0] = cohortMeans[i]; // Overwintering stage
            for (var j = 1; j < nStages; j++)
                ddpar[i, j] = stageDD[j];
        }
        return ddpar;
    }

    private static List<double> InitializeStageDDThresholds(PestParameters speciesParams)
    {
        var stageDD = new List<double>();

        // Set thresholds for each stage in the stage order
        foreach (var stage in speciesParams.StageOrder)
        {
            switch (stage)
            {
                case Stages.OverwinteringEgg:
                    stageDD.Add(speciesParams.OWEggDD);
                    break;

                case Stages.OverwinteringLarvae:
                    stageDD.Add(speciesParams.OWLarvaeDD);
                    break;

                case Stages.OverwinteringPupae:
                    stageDD.Add(speciesParams.OWPupaeDD);
                    break;

                case Stages.OverwinteringAdult:
                    stageDD.Add(speciesParams.OWAdultDD);
                    break;

                case Stages.Egg:
                    stageDD.Add(speciesParams.EggDD);
                    break;

                case Stages.Larvae:
                    stageDD.Add(speciesParams.LarvaeDD);
                    break;

                case Stages.Pupae:
                    stageDD.Add(speciesParams.PupDD);
                    break;

                case Stages.Adult:
                    stageDD.Add(speciesParams.AdultDD);
                    break;

                default:
                    throw new NotImplementedException("This stage is missing in the parameters");
            }
        }
        return stageDD;
    }

    #endregion Private Methods
}
