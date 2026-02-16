// Ignore Spelling: distro perc lognormal

using System;
using System.Collections.Generic;
using System.Linq;

namespace Ddrp_Dotnet.Engine.Code;

public static class DDRPExtension
{
    #region Public Methods

    public static (List<double> Means, List<double> Weights, double[,] DDMatrix, List<double> StageDD) ComputeCohortDegreeDayParameters(
        double xDist1, double xDist2, double distroMean, double distroVar, string distroShape, double distro_xi,
        int numberOfCohorts, double perc, PestParameters speciesParams)
    {
        // 1) Build distribution
        var xDist = Enumerable.Range(0, 1000)
            .Select(i => xDist1 + i * (xDist2 - xDist1) / 999D)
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
