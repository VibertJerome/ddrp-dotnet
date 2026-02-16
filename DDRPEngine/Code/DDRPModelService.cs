// Ignore Spelling: Perc Tmax Tmin

using System;
using System.Collections.Generic;
using System.Linq;
using Ddrp_Dotnet.Engine;

namespace Ddrp_Dotnet.Engine.Code;

/// <summary>
/// Provides services for initializing, running, and aggregating results from DDRP (Degree-Day Risk Prediction) models.
/// </summary>
/// <remarks>The DDRPModelService class offers static methods to facilitate the setup and execution of DDRP
/// models, as well as to combine cohort-based simulation results for each location. This class is intended for use in
/// scenarios where pest risk modeling and climate data integration are required. All methods are static and
/// thread-safe.</remarks>
public class DDRPModelService
{
    #region Public Methods

    /// <summary>
    /// Combines the results of all cohorts for each location in the DDRP model.
    /// </summary>
    /// <param name="model"></param>
    /// <returns></returns>
    public static Dictionary<string, LocationState> CombineCohortResults(DDRPModel model)
    {
        var combinedResults = new Dictionary<string, LocationState>();

        foreach (var locationId in model.LocationIds)
        {
            var combinedState = new LocationState();
            double lifeStage = 0;
            double numGen = 0;

            for (var cohort = 0; cohort < model.ModelCohortData.NumCohorts; cohort++)
            {
                var cohortState = model.GetLocationResults(locationId, cohort);
                var weight = model.ModelCohortData.Weights[cohort];

                // Combine results using weights
                combinedState.DdAccum += cohortState.DdAccum * weight;
                combinedState.DdTotal += cohortState.DdTotal * weight;
                combinedState.ColdUnitsCum += cohortState.ColdUnitsCum * weight;
                combinedState.HeatUnitsCum += cohortState.HeatUnitsCum * weight;
                lifeStage += cohortState.LifeStage * weight;
                numGen += cohortState.NumGen * weight;
            }
            combinedState.LifeStage = (int)Math.Round(lifeStage);
            combinedState.NumGen = (int)Math.Round(numGen);

            combinedResults[locationId] = combinedState;
        }

        return combinedResults;
    }

    /// <summary>
    /// Initializes and runs the DDRP model for the given pests and Safran climate data.
    /// </summary>
    /// <param name="pests"></param>
    /// <param name="groupedSafranData"></param>
    /// <param name="numberOfCohorts"></param>
    /// <param name="cohortPerc"></param>
    /// <returns></returns>
    public static DDRPModel InitializeAndRunDDRPModel (IEnumerable<PestParameters> pests, Dictionary<string, List<DataRecord>> groupedSafranData,  int numberOfCohorts = 7, double cohortPerc = 0.95)
    {
        #region Initialization
        var distro_xi = 1.5; // Skewness parameter for skewed normal
        #endregion

        //
        var model = new DDRPModel(pests, numberOfCohorts, cohortPerc);

        // Add locations and climate data
        // Add Safran GeoHash locations and climate data to DDRP model
        var geoHasher = new GeoHashService();
        foreach (var geoHashGroup in groupedSafranData)
        {
            var geoHash = geoHashGroup.Key;
            var weatherRecords = geoHashGroup.Value;

            // Add location to the model
            var (lat, lon) = geoHasher.Decode(geoHash);
            model.AddLocation(geoHash);

            // Add daily weather data for the location
            foreach (var record in weatherRecords)
            {
                model.AddClimateData(
                    geoHash,
                    record.DATE,
                    record.TSUP_H_Q, // Tmax
                    record.TINF_H_Q  // Tmin
                );
            }
        }

        var (Means, Weights, DDMatrix, StageDD) = DDRPExtension.ComputeCohortDegreeDayParameters(
            model.SpeciesParams.XDist1, model.SpeciesParams.XDist2, model.SpeciesParams.DistroMean, model.SpeciesParams.DistroVar,
            model.SpeciesParams.DistroShape, distro_xi, numberOfCohorts, cohortPerc, model.SpeciesParams
        );
        _ = Means;
        _ = Weights;
        var ddpar = DDMatrix;
        var stageDD = StageDD;

        // Run the model for all cohorts
        for (var cohort = 0; cohort < model.ModelCohortData.NumCohorts; cohort++)
        {
            // Extract the DDs for this cohort
            var cohortStageDD = new double[stageDD.Count];
            for (var j = 0; j < stageDD.Count; j++)
                cohortStageDD[j] = ddpar[cohort, j];

            // Run the model for this cohort, passing cohortStageDD
            model.RunModelForCohort(cohort, cohortStageDD);
        }

        return model;
    }

    #endregion Public Methods
}
