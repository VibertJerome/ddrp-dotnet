// Ignore Spelling: Perc Tmax Tmin

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DDRP.Engine.Cohorts;
using DDRP.Engine.Maps;
using DDRP.Engine.Simulation;
using DDRP.Engine.Species;
using DDRP.Engine.Weather;
using DDRP.EF.Model;

namespace DDRP.Engine.Simulation;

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
    /// Combines the final state of all cohorts for each location as weighted means, like R ddrp_v3 (<c>weighted.mean</c>).
    /// Weights are divided by their sum: a bounded distribution covers <see cref="CohortData.DefaultPercentage"/> of the
    /// population, so its raw weights sum to about 0.99, not 1.
    /// The biofix is shared by every cohort; each pest event is dated by the weighted mean of the cohorts that reached it
    /// (R <c>weighted.mean(..., na.rm = TRUE)</c>).
    /// </summary>
    /// <param name="model">Model whose cohorts have been run for every location.</param>
    /// <returns>The combined state of each location, keyed by location ID.</returns>
    public static Dictionary<string, LocationSimulationState> CombineCohortResults(DDRPModel model)
    {
        var totalWeight = CohortWeightSum(model);
        var combinedResults = new Dictionary<string, LocationSimulationState>();

        foreach (var locationId in model.LocationIds)
        {
            var cohortStates = new List<(LocationSimulationState State, double Weight)>(model.ModelCohortData.NumCohorts);
            for (var cohort = 0; cohort < model.ModelCohortData.NumCohorts; cohort++)
                cohortStates.Add((model.GetLocationResults(locationId, cohort), model.ModelCohortData.Weights[cohort]));

            double WeightedMean(Func<LocationSimulationState, double> value)
                => cohortStates.Sum(cohort => value(cohort.State) * cohort.Weight) / totalWeight;

            combinedResults[locationId] = new LocationSimulationState
            {
                DdAccum = WeightedMean(state => state.DdAccum),
                DdTotal = WeightedMean(state => state.DdTotal),
                ColdUnitsCum = WeightedMean(state => state.ColdUnitsCum),
                HeatUnitsCum = WeightedMean(state => state.HeatUnitsCum),
                LifeStage = (int)Math.Round(WeightedMean(state => state.LifeStage)),
                NumGen = (int)Math.Round(WeightedMean(state => state.NumGen)),
                BiofixReached = cohortStates.Any(cohort => cohort.State.BiofixReached),
                BiofixDate = cohortStates.Min(cohort => cohort.State.BiofixDate),
                ReachedEvents = CombineReachedEvents(cohortStates),
            };
        }

        return combinedResults;
    }

    /// <summary>
    /// Initializes a reduced-precision, multi-location DDRP run for Safran/map data.
    /// Cohorts are set up exactly as for point simulations (<see cref="TryRunCohorts"/>): means, weights and stage
    /// degree-days all come from the configured emergence distribution.
    /// </summary>
    /// <param name="pests">Species parameters; the first one is simulated.</param>
    /// <param name="groupedSafranData">Daily SAFRAN weather grouped by geohash.</param>
    /// <param name="numberOfCohorts">Map precision: 10 by default; pass 5 for a lighter run. Independent of point-simulation defaults.</param>
    /// <param name="cohortPerc">Fraction of the bounded emergence distribution covered by cohorts; defaults to <see cref="CohortData.DefaultPercentage"/>.</param>
    /// <returns>The model with every cohort run for every location.</returns>
    /// <exception cref="ArgumentException">The species has no usable emergence distribution.</exception>
    public static DDRPModel InitializeAndRunDDRPModel(IEnumerable<PestParameters> pests, Dictionary<string, List<DataRecord>> groupedSafranData, int numberOfCohorts = 10, double cohortPerc = CohortData.DefaultPercentage)
    {
        var model = new DDRPModel(pests, numberOfCohorts, cohortPerc);

        // Add Safran GeoHash locations and climate data to DDRP model
        foreach (var geoHashGroup in groupedSafranData)
        {
            var geoHash = geoHashGroup.Key;
            var weatherRecords = geoHashGroup.Value;

            // Add location to the model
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

        // Same cohort setup as point simulations: weights of the configured distribution, not the default
        // standard-normal weights of CohortData, so weights and cohort degree-days describe the same distribution.
        if (!TryRunCohorts(model))
            throw new ArgumentException("A usable emergence distribution is required for map simulation.", nameof(pests));

        return model;
    }

    /// <summary>Preserves the existing three-argument point-simulation entry point.</summary>
    public static DdrpSimulationOutput RunSimulation(DdrpSimulationInput input, EngineConfiguration engineConfiguration, DdrpConfiguration ddrpConfiguration)
        => RunSimulation(input, engineConfiguration, ddrpConfiguration, numberOfCohorts: null);

    /// <summary>
    /// Builds and runs a DDRP simulation from database configuration entities, adding relative stage population
    /// shares when a usable emergence distribution is configured. The existing single-trajectory results are preserved.
    /// Constructs the <see cref="DDRPModel"/> from the provided configurations and delegates execution
    /// to the instance-level <see cref="DDRPModel.Start(DdrpSimulationInput)"/> method.
    /// Placed here rather than on <see cref="DDRPModel"/> to avoid the awkward pattern of a class
    /// instantiating itself from a static method, and to keep <see cref="DDRPModel"/> free of
    /// DDRP.WebApi contract types (<see cref="DdrpSimulationInput"/>, <see cref="DdrpSimulationOutput"/>).
    /// </summary>
    /// <param name="input">Simulation input with weather, coordinates, and culture.</param>
    /// <param name="engineConfiguration">Engine configuration (used for climate suitability).</param>
    /// <param name="ddrpConfiguration">DDRP degree-day configuration.</param>
    /// <param name="numberOfCohorts">Explicit precision for comparison, or automatic selection based on the distribution.</param>
    /// <returns>Simulation output with daily results and summary.</returns>
    public static DdrpSimulationOutput RunSimulation(DdrpSimulationInput input, EngineConfiguration engineConfiguration, DdrpConfiguration ddrpConfiguration, int? numberOfCohorts = null)
    {
        var csConfig = engineConfiguration.ClimateSuitabilityConfigurations
            .OrderBy(c => c.Order ?? int.MaxValue)
            .ThenBy(c => c.Id)
            .FirstOrDefault();

        var culture = !string.IsNullOrWhiteSpace(input.CultureUI)
            ? CultureInfo.GetCultureInfo(input.CultureUI)
            : null;

        var model = new DDRPModel(ddrpConfiguration, csConfig, numberOfCohorts, cultureInfo: culture);
        var output = model.Start(input);
        if (output.Days.Count == 0 || !TryRunCohorts(model))
            return WithConfigurationVersion(output, ddrpConfiguration, csConfig);

        var geoHash = model.LocationIds.Single();
        var cohortDays = CombineCohortDailyResults(model, geoHash, culture);
        var abundancesByDate = cohortDays.ToDictionary(day => day.Date, day => day.StageAbundances);
        return WithConfigurationVersion(output, ddrpConfiguration, csConfig) with
        {
            CohortDays = GetCohortDailyResults(model, geoHash, culture),
            Days = output.Days.Select(day => day with
            {
                StageAbundances = abundancesByDate.GetValueOrDefault(DateOnly.FromDateTime(day.Date.Date))
            }).ToList()
        };
    }

    /// <summary>Preserves the existing three-argument cohort-simulation entry point.</summary>
    public static DdrpSimulationOutput RunSimulationWithCohorts(DdrpSimulationInput input, EngineConfiguration engineConfiguration, DdrpConfiguration ddrpConfiguration)
        => RunSimulationWithCohorts(input, engineConfiguration, ddrpConfiguration, numberOfCohorts: null);

    /// <summary>
    /// Simulates cohorts, then weights their states and daily results.
    /// By default, uses 200 cohorts over the full unbounded lognormal distribution,
    /// or the 7 legacy cohorts over the configured bounded population percentage.
    /// Each cohort is computed by <see cref="DDRPModel.RunModelForCohort"/>.
    /// </summary>
    /// <param name="input">Simulation input with weather, coordinates, and culture.</param>
    /// <param name="engineConfiguration">Engine configuration (used for climate suitability).</param>
    /// <param name="ddrpConfiguration">DDRP degree-day configuration including emergence distribution parameters.</param>
    /// <param name="numberOfCohorts">Explicit precision for comparison, or automatic selection based on the distribution.</param>
    /// <returns>Simulation output with cohort-weighted daily results and summary.</returns>
    public static DdrpSimulationOutput RunSimulationWithCohorts(DdrpSimulationInput input, EngineConfiguration engineConfiguration, DdrpConfiguration ddrpConfiguration, int? numberOfCohorts = null)
    {
        var csConfig = engineConfiguration.ClimateSuitabilityConfigurations
            .OrderBy(c => c.Order ?? int.MaxValue)
            .ThenBy(c => c.Id)
            .FirstOrDefault();

        var culture = !string.IsNullOrWhiteSpace(input.CultureUI)
            ? CultureInfo.GetCultureInfo(input.CultureUI)
            : null;

        var model = new DDRPModel(ddrpConfiguration, csConfig, numberOfCohorts, cultureInfo: culture);

        // Register location and feed weather data
        var geoHashService = new GeoHashService();
        var geoHash = geoHashService.Encode(input.Latitude, input.Longitude, 5).ToString()!;
        model.AddLocation(geoHash);

        foreach (var w in input.Weather)
        {
            model.AddClimateData(
                geoHash,
                DateOnly.FromDateTime(w.Date.Date),
                w.TemperatureMaximale,
                w.TemperatureMinimale);
        }

        // Steps 1 and 2 – compute and run the configured emergence distribution.
        if (!TryRunCohorts(model))
            throw new ArgumentException("A usable emergence distribution is required for cohort simulation.", nameof(ddrpConfiguration));

        // Step 3 – aggregate results across cohorts
        var aggregatedStates = CombineCohortResults(model);
        var aggregatedDailyResults = CombineCohortDailyResults(model, geoHash, culture);

        // Step 4 – build DdrpSimulationDayResult list from the weighted daily series
        var cultureLookup = culture?.TwoLetterISOLanguageName.ToLowerInvariant() ?? "en";
        if (cultureLookup == "iv" || cultureLookup == "") cultureLookup = "en";

        var days = new List<DdrpSimulationDayResult>(aggregatedDailyResults.Count);
        double previousDdTotal = 0;
        foreach (var dr in aggregatedDailyResults)
        {
            var dailyDd = Math.Max(0, dr.DdTotal - previousDdTotal);
            previousDdTotal = dr.DdTotal;
            var stageOrder = model.SpeciesParams.StageOrder;
            var stageKey = dr.LifeStage >= 1 && dr.LifeStage <= stageOrder.Count
                ? stageOrder[dr.LifeStage - 1]
                : dr.LifeStage.ToString(System.Globalization.CultureInfo.InvariantCulture);
            // Translate stage name to match the culture of the simple Start() path
            var stageName = model.SpeciesParams.StageTranslations.TryGetValue(stageKey, out var translations)
                && translations.TryGetValue(cultureLookup, out var translation)
                ? translation
                : stageKey;
            days.Add(new DdrpSimulationDayResult(
                dr.Date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                (float)dr.TMin,
                (float)dr.TMax,
                (float)((dr.TMin + dr.TMax) / 2.0),
                dailyDd,
                dr.DdAccum,
                stageName,
                dr.NumGen,
                dr.StageProgressPercent,
                dr.StageAbundances,
                DDRPExtension.CalculateOverwinteringFemaleMaturation(model.SpeciesParams, dr.DdTotal)));
        }

        // Step 5 – build localised summary from the aggregated final state
        var finalState = aggregatedStates[geoHash];
        var synthesis = model.BuildLocationSynthesis(finalState);
        var summary = synthesis.Summary
            .Where(kv => kv.Value is not null)
            .ToDictionary(kv => kv.Key, kv => kv.Value!);

        return WithConfigurationVersion(
            new DdrpSimulationOutput(
                input.EngineConfigurationId,
                input.Latitude,
                input.Longitude,
                input.CultureUI,
                days,
                summary,
                synthesis.Information,
                synthesis.Events,
                GetCohortDailyResults(model, geoHash, culture)),
            ddrpConfiguration,
            csConfig);
    }

    /// <summary>
    /// Stamps an output with the configuration rows and versions that produced it, so a caller can store the
    /// model version with its result instead of reading a version that may change later.
    /// </summary>
    /// <param name="output">Simulation output to stamp.</param>
    /// <param name="ddrpConfiguration">Executed DDRP configuration.</param>
    /// <param name="climateSuitabilityConfiguration">Climate-suitability configuration used, if any.</param>
    /// <returns>The output with configuration identifiers and versions.</returns>
    public static DdrpSimulationOutput WithConfigurationVersion(
        DdrpSimulationOutput output,
        DdrpConfiguration ddrpConfiguration,
        ClimateSuitabilityConfiguration? climateSuitabilityConfiguration)
        => output with
        {
            DdrpConfigurationId = ddrpConfiguration.Id,
            ModelVersion = string.IsNullOrWhiteSpace(ddrpConfiguration.Version) ? null : ddrpConfiguration.Version.Trim(),
            ClimateSuitabilityConfigurationId = climateSuitabilityConfiguration?.Id,
            ClimateSuitabilityVersion = string.IsNullOrWhiteSpace(climateSuitabilityConfiguration?.Version)
                ? null
                : climateSuitabilityConfiguration.Version.Trim(),
        };

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Returns the sum of the cohort weights, the denominator of every weighted mean across cohorts.
    /// </summary>
    /// <exception cref="InvalidOperationException">The weights do not have a positive finite sum.</exception>
    private static double CohortWeightSum(DDRPModel model)
    {
        var total = model.ModelCohortData.Weights.Take(model.ModelCohortData.NumCohorts).Sum();
        if (!double.IsFinite(total) || total <= 0)
            throw new InvalidOperationException("Cohort weights must have a positive finite sum.");
        return total;
    }

    /// <summary>
    /// Dates each pest event of each generation by the weighted mean of the cohorts that reached it, ignoring the others
    /// (R ddrp_v3 <c>weighted.mean(PEM_r, relpopsize, na.rm = TRUE)</c>), rounded to the nearest day.
    /// </summary>
    private static Dictionary<PestEventOccurrence, DateOnly> CombineReachedEvents(
        IReadOnlyList<(LocationSimulationState State, double Weight)> cohortStates)
    {
        var combined = new Dictionary<PestEventOccurrence, DateOnly>();
        foreach (var pestEvent in cohortStates.SelectMany(cohort => cohort.State.ReachedEvents.Keys).Distinct())
        {
            double weightedDay = 0, reachedWeight = 0;
            foreach (var (state, weight) in cohortStates)
            {
                if (!state.ReachedEvents.TryGetValue(pestEvent, out var date))
                    continue;
                weightedDay += date.DayNumber * weight;
                reachedWeight += weight;
            }

            if (reachedWeight > 0)
                combined[pestEvent] = DateOnly.FromDayNumber((int)Math.Round(weightedDay / reachedWeight));
        }

        return combined;
    }

    /// <summary>Simulates cohorts over the configured emergence distribution and population percentage.</summary>
    private static bool TryRunCohorts(DDRPModel model)
    {
        var parameters = model.SpeciesParams;
        if (parameters.DistroShape == "lognormal"
            && (parameters.XDist1.HasValue != parameters.XDist2.HasValue))
            throw new ArgumentException("Une loi log-normale requiert deux bornes ou aucune.");

        var unbounded = parameters.HasUnboundedLogNormalDistribution;
        if (unbounded)
            _ = DDRPExtension.GetLogNormalParameters(parameters.DistroMean, parameters.DistroVar);

        if (!double.IsFinite(parameters.DistroMean) || !double.IsFinite(parameters.DistroVar)
            || (!unbounded && (parameters.XDist1 is not { } lower || parameters.XDist2 is not { } upper
                || !double.IsFinite(lower) || !double.IsFinite(upper) || lower < 0 || upper <= lower))
            || parameters.DistroVar <= 0
            || parameters.DistroShape is not ("normal" or "normal_skewed" or "lognormal")
            || (parameters.DistroShape == "lognormal" && parameters.DistroMean <= 0))
            return false;

        List<double> means, weights, stageDD;
        double[,] ddMatrix;
        try
        {
            (means, weights, ddMatrix, stageDD) = DDRPExtension.ComputeCohortDegreeDayParameters(
                parameters.XDist1, parameters.XDist2, parameters.DistroMean, parameters.DistroVar,
                parameters.DistroShape, 1.5, model.ModelCohortData.NumCohorts,
                model.ModelCohortData.CohortPercentage, parameters);
        }
        catch (ArgumentException) when (!unbounded)
        {
            // A degenerate distribution cannot provide abundance; thermal progress remains available.
            return false;
        }

        if (weights.Any(weight => !double.IsFinite(weight) || weight < 0) || weights.Sum() <= 0)
            return false;

        // Use the weights of the configured distribution rather than the default standard-normal weights.
        model.ModelCohortData.Means = means;
        model.ModelCohortData.Weights = weights;
        for (var cohort = 0; cohort < model.ModelCohortData.NumCohorts; cohort++)
        {
            var cohortStageDD = new double[stageDD.Count];
            for (var stage = 0; stage < stageDD.Count; stage++)
                cohortStageDD[stage] = ddMatrix[cohort, stage];
            model.RunModelForCohort(cohort, cohortStageDD);
        }
        return true;
    }

    private static IReadOnlyList<DdrpCohortDayResult> GetCohortDailyResults(
        DDRPModel model, string locationId, CultureInfo? culture)
    {
        var results = new List<DdrpCohortDayResult>();
        var totalWeight = model.ModelCohortData.Weights.Sum();
        for (var cohort = 0; cohort < model.ModelCohortData.NumCohorts; cohort++)
        {
            var weight = model.ModelCohortData.Weights[cohort] / totalWeight;
            foreach (var day in model.GetLocationResults(locationId, cohort).DailyResults)
            {
                var (stageKey, stageName) = GetStage(model, day.LifeStage, culture);
                results.Add(new DdrpCohortDayResult(
                    day.Date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
                    cohort + 1,
                    day.NumGen,
                    stageKey,
                    stageName,
                    day.StageProgressPercent,
                    weight,
                    day.DdAccum,
                    day.StageDurationDegreeDays));
            }
        }

        return results.OrderBy(day => day.Date).ThenBy(day => day.CohortId).ToArray();
    }

    private static (string Key, string Label) GetStage(DDRPModel model, int lifeStage, CultureInfo? culture)
    {
        var stageKey = model.SpeciesParams.StageOrder[lifeStage - 1];
        var language = (culture ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName.ToLowerInvariant();
        if (language is "iv" or "") language = "en";
        var stageName = model.SpeciesParams.StageTranslations.TryGetValue(stageKey, out var translations)
            && translations.TryGetValue(language, out var translation) ? translation : stageKey;
        return (stageKey, stageName);
    }

    /// <summary>
    /// Produces a weighted-average daily result series from all cohort simulations for a single location.
    /// Each day's <see cref="DDRP.Engine.Output.DailyResult"/> is the weighted mean across cohorts
    /// (weighted sum divided by the sum of <see cref="CohortData.Weights"/>), like R ddrp_v3 <c>weighted.mean</c>.
    /// </summary>
    /// <param name="model">The model whose cohort results have already been populated by <see cref="DDRPModel.RunModelForCohort"/>.</param>
    /// <param name="locationId">The geo-hash identifier of the location to aggregate.</param>
    /// <param name="culture">Culture used to translate the stage labels in the population breakdown.</param>
    /// <returns>A list of daily results representing the population-weighted phenology trajectory.</returns>
    private static List<DDRP.Engine.Output.DailyResult> CombineCohortDailyResults(DDRPModel model, string locationId, CultureInfo? culture)
    {
        // Collect each cohort's daily series and corresponding weight
        var cohortDailySeries = new List<(List<DDRP.Engine.Output.DailyResult> Days, double Weight)>(model.ModelCohortData.NumCohorts);
        for (var cohort = 0; cohort < model.ModelCohortData.NumCohorts; cohort++)
        {
            var days = model.GetLocationResults(locationId, cohort).DailyResults;
            var weight = model.ModelCohortData.Weights[cohort];
            cohortDailySeries.Add((days, weight));
        }

        if (cohortDailySeries.Count == 0 || cohortDailySeries[0].Days.Count == 0)
            return [];

        var numDays = cohortDailySeries[0].Days.Count;
        var result = new List<DDRP.Engine.Output.DailyResult>(numDays);
        // Weighted means divide by the weight sum (about 0.99 for bounded distributions), like R weighted.mean.
        var totalWeight = CohortWeightSum(model);

        for (var d = 0; d < numDays; d++)
        {
            double ddAccum = 0, ddTotal = 0, tMin = 0, tMax = 0, coldStress = 0, heatStress = 0;
            double lifeStage = 0, numGen = 0;
            var stageWeights = new Dictionary<(int LifeStage, int Generation), double>();

            foreach (var (days, weight) in cohortDailySeries)
            {
                var day = days[d];
                ddAccum += day.DdAccum * weight;
                ddTotal += day.DdTotal * weight;
                tMin += day.TMin * weight;
                tMax += day.TMax * weight;
                coldStress += day.ColdStress * weight;
                heatStress += day.HeatStress * weight;
                lifeStage += day.LifeStage * weight;
                numGen += day.NumGen * weight;
                if (weight > 0)
                {
                    var key = (day.LifeStage, day.NumGen);
                    stageWeights[key] = stageWeights.GetValueOrDefault(key) + weight;
                }
            }

            result.Add(new DDRP.Engine.Output.DailyResult
            {
                Date = cohortDailySeries[0].Days[d].Date,
                DdAccum = ddAccum / totalWeight,
                DdTotal = ddTotal / totalWeight,
                TMin = tMin / totalWeight,
                TMax = tMax / totalWeight,
                ColdStress = coldStress / totalWeight,
                HeatStress = heatStress / totalWeight,
                LifeStage = (int)Math.Round(lifeStage / totalWeight),
                NumGen = (int)Math.Round(numGen / totalWeight),
                StageAbundances = stageWeights.OrderBy(entry => entry.Key.Generation)
                    .ThenBy(entry => entry.Key.LifeStage)
                    .Select(entry =>
                    {
                        var (stageKey, stageName) = GetStage(model, entry.Key.LifeStage, culture);
                        return new DdrpStageAbundance(stageKey, stageName, entry.Key.Generation,
                            100d * entry.Value / totalWeight);
                    }).ToList(),
            });
        }

        return result;
    }

    #endregion Private Methods
}
