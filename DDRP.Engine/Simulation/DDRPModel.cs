using System.Globalization;
using DDRP.Engine.Cohorts;
using DDRP.Engine.DegreeDays;
using DDRP.Engine.Maps;
using DDRP.Engine.Output;
using DDRP.Engine.Photoperiod;
using DDRP.Engine.Simulation;
using DDRP.Engine.Species;
using DDRP.Engine.Weather;
using DDRP.EF.Model;

namespace DDRP.Engine.Simulation;

/// <summary>
/// The main DDRP model class for degree-day calculations and pest development tracking
/// </summary>
public class DDRPModel
{
    #region Private Fields

    private const int LegacyCohortCount = 7;
    private const int UnboundedLogNormalCohortCount = 200;

    private readonly Dictionary<string, ClimateData> climateData;
    private readonly Dictionary<string, Dictionary<int, LocationSimulationState>> cohortLocationStates;

    private readonly Dictionary<string, LocationSimulationState> locationStates;
    private DdrpSynthesisResult _lastSynthesis = new([], [], []);
    private IEnumerable<IChartResult> _chartResults = [];

    private readonly CultureInfo _cultureInfo;

    private List<double> stageDD;

    private List<double> stageLDT;

    // Lower Development Thresholds for EACH stage
    private List<double> stageUDT;

    #endregion Private Fields

    #region Public Constructors

    /// <summary>Preserves the explicit-count constructor signature used by existing engine consumers.</summary>
    public DDRPModel(IEnumerable<PestParameters> pestParameters, int numCohorts, double cohortPerc = CohortData.DefaultPercentage, CultureInfo? cultureInfo = null)
        : this(pestParameters, (int?)numCohorts, cohortPerc, cultureInfo)
    {
    }

    /// <summary>
    /// Constructor for DDRPModel
    /// </summary>
    /// <param name="pestParameters"></param>
    /// <param name="numCohorts">Explicit cohort count, or 200 for an unbounded lognormal distribution and 7 otherwise.</param>
    /// <param name="cohortPerc">Fraction of the bounded emergence distribution covered by cohorts; defaults to <see cref="CohortData.DefaultPercentage"/>.</param>
    /// <param name="cultureInfo"></param>
    public DDRPModel(IEnumerable<PestParameters> pestParameters, int? numCohorts = null, double cohortPerc = CohortData.DefaultPercentage, CultureInfo? cultureInfo = null)
    {
        // TODO: Should be able to load multiple species parameters !
        SpeciesParams = pestParameters.First();
        var cohortCount = numCohorts ?? (SpeciesParams.HasUnboundedLogNormalDistribution
            ? UnboundedLogNormalCohortCount : LegacyCohortCount);
        if (cohortCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(numCohorts));

        locationStates = [];
        climateData = [];
        ModelCohortData = new CohortData(cohortCount, cohortPerc);

        // Initialize the new dictionary
        cohortLocationStates = [];

        _cultureInfo = CultureInfo.GetCultureInfo((cultureInfo ?? CultureInfo.CurrentUICulture).Name, true);

        // Set up stage thresholds
        InitializeStageThresholds();
    }

    /// <summary>Preserves the database constructor signature with an explicit cohort count.</summary>
    public DDRPModel(DdrpConfiguration ddrpConfig, ClimateSuitabilityConfiguration? csConfig, int numCohorts, double cohortPerc = CohortData.DefaultPercentage, CultureInfo? cultureInfo = null)
        : this(ddrpConfig, csConfig, (int?)numCohorts, cohortPerc, cultureInfo)
    {
    }

    /// <summary>
    /// Constructor that initializes DDRPModel from database configuration entities.
    /// </summary>
    /// <param name="ddrpConfig">DDRP degree-day configuration from database.</param>
    /// <param name="csConfig">Optional climate suitability configuration for stress exclusions.</param>
    /// <param name="numCohorts">Explicit cohort count, or automatic precision based on the distribution.</param>
    /// <param name="cohortPerc">Fallback fraction of the bounded distribution when <see cref="DdrpConfiguration.CohortPercentage"/> is null; defaults to <see cref="CohortData.DefaultPercentage"/>.</param>
    /// <param name="cultureInfo">Culture for stage translations and date formatting.</param>
    public DDRPModel(DdrpConfiguration ddrpConfig, ClimateSuitabilityConfiguration? csConfig = null, int? numCohorts = null, double cohortPerc = CohortData.DefaultPercentage, CultureInfo? cultureInfo = null)
        : this([BuildPestParametersFromConfig(ddrpConfig, csConfig)], numCohorts, ddrpConfig.CohortPercentage ?? cohortPerc, cultureInfo)
    {
    }

    #endregion Public Constructors

    #region Public Properties

    /////// <inheritdoc/>
    ////public IEnumerable<ChartResult> ChartResults
    ////{
    ////    get => _chartResults;
    ////    set => _chartResults = value ?? new List<ChartResult>();
    ////}

    /// <summary>Read-only access to daily measurements.</summary>
    public IReadOnlyCollection<DailyWeatherData> DailyData { get; set; } = [];

    /// <summary>
    /// Gets the list of location IDs being modeled.
    /// </summary>
    public List<string> LocationIds
    {
        get { return [.. locationStates.Keys]; }
    }

    /// <summary>
    /// Gets the cohort data used in the model.
    /// </summary>
    public CohortData ModelCohortData { get; }

    /// <summary>
    /// Gets or sets the name of the model.
    /// </summary>
    public string Name { get; set; } = "DDRP Model";

    /// <summary>
    /// Gets the network path where the model is located.
    /// </summary>
    public string NetWorkPath { get; } = string.Empty;

    /// <summary>
    /// Gets or sets the collection of parameter names and values.
    /// </summary>
    /// <remarks>This property is obsolete. Use the Parameters property instead.</remarks>
    [Obsolete("Utiliser plutôt Parameters")]
    public Dictionary<string, string> Parametres { get; set; }

    /// <summary>
    /// Gets the parameters that define the behavior and characteristics of the pest species.
    /// </summary>
    public PestParameters SpeciesParams { get; }

    /// <inheritdoc/>
    public string UniqueID { get; set; } = Guid.NewGuid().ToString();

    /// <inheritdoc/>
    public Param_DDRP Parameters { get; set; }

    /// <summary>
    /// Model results (one location at a time for now).
    /// </summary>
    public ModelResult_DDRP Results { get; set; } = new ModelResult_DDRP();

    /// <inheritdoc/>
    public IReadOnlyCollection<GeolocatedWeatherData> GeoLocalizedDailyData { get; set; } = [];

    #endregion Public Properties

    #region Public Methods

    /// <summary>
    /// Add climate data for a specific location
    /// </summary>
    public void AddClimateData(string locationId, DateOnly date, double tMax, double tMin)
    {
        if (climateData.TryGetValue(locationId, out var value))
        {
            value.AddDailyData(date, tMax, tMin);
        }
        else
        {
            throw new KeyNotFoundException($"Location {locationId} not found");
        }
    }

    /// <summary>
    /// Add a location to be modeled
    /// </summary>
    public void AddLocation(string locationId)
    {
        if (!locationStates.ContainsKey(locationId))
        {
            locationStates.Add(locationId, new LocationSimulationState());
            climateData.Add(locationId, new ClimateData());
        }
    }

    ///// <summary>
    ///// Add a location to be modeled with known latitude/longitude (enables photoperiod biofix).
    ///// </summary>
    //public void AddLocation(string locationId, double latitude, double longitude)
    //{
    //    if (!locationStates.ContainsKey(locationId))
    //    {
    //        locationStates.Add(locationId, new LocationState() {  });
    //    }
    //    if (!climateData.ContainsKey(locationId))
    //    {
    //        climateData[locationId] = new ClimateData();
    //    }
    //}

    /// <inheritdoc/>
    public bool Clear()
    {
        ////_chartResults = new List<IChartResult>();
        Results = new ModelResult_DDRP();
        return true;
    }

    /// <summary>
    /// Export results to a CSV file
    /// </summary>
    public void ExportResultsToCSV(string filePath)
    {
        using var writer = new StreamWriter(filePath);
        // Write header
        writer.WriteLine("LocationID,DDtotal,LifeStage,NumGen,ColdUnitsCum,HeatUnitsCum,ColdExcl,HeatExcl,AllExcl");

        // Write data for each location
        foreach (var kvp in locationStates)
        {
            var locationId = kvp.Key;
            var state = kvp.Value;

            writer.WriteLine($"{locationId},{state.DdTotal},{state.LifeStage},{state.NumGen}," +
                            $"{state.ColdUnitsCum},{state.HeatUnitsCum},{state.ColdExcl},{state.HeatExcl},{state.AllExcl}");
        }
    }

    // Upper Development Thresholds for EACH stage
    // Degree-days required for EACH stage
    /// <summary>
    /// Get the results for a specific location and cohort
    /// </summary>
    public LocationSimulationState GetLocationResults(string locationId, int cohort)
    {
        if (cohortLocationStates.TryGetValue(locationId, out var value) && value.TryGetValue(cohort, out var value1))
        {
            return value1;
        }
        else
        {
            throw new KeyNotFoundException($"Results for location {locationId} and cohort {cohort} not found");
        }
    }

    /// <summary>
    /// Get the results for a specific location
    /// </summary>
    public LocationSimulationState GetLocationResults(string locationId)
    {
        if (locationStates.TryGetValue(locationId, out var value))
        {
            return value;
        }
        else
        {
            throw new KeyNotFoundException($"Location {locationId} not found");
        }
    }

    /// <summary>
    /// Run the model for a given cohort for a batch of geolocations. This method processes each location's climate data, 
    /// updates the location state for the specified cohort, and stores the results in the cohortLocationStates dictionary 
    /// for later retrieval. 
    /// The method uses the existing RunDailyLoop logic to perform the daily calculations for each location and cohort. 
    /// The cohortStageDD array is passed to RunDailyLoop to ensure that the correct degree-day thresholds are applied for the current cohort being processed.
    /// </summary>
    public void RunModelForCohort(int cohort, double[] cohortStageDD)
    {
        var geoHasher = new GeoHashService();

        foreach (var geoHash in locationStates.Keys)
        {
            var cohortState = new LocationSimulationState();
            (var latitude, _) = geoHasher.Decode(geoHash);

            RunDailyLoop(geoHash, cohortStageDD, cohortState, latitude);

            if (!cohortLocationStates.TryGetValue(geoHash, out var value))
            {
                value = [];
                cohortLocationStates[geoHash] = value;
            }

            value[cohort] = cohortState;
        }
    }

    /// <summary>
    ///  Creates a map of geolocated weather results and syntheses from a collection of geolocated weather data entries.
    /// </summary>
    /// <remarks>The returned model includes mappings for each geohash found in the input data. If an entry's
    /// chronological results are null, only its synthesis is included. The method does not modify the input
    /// collection.</remarks>
    /// <param name="geoDataList">A collection of geolocated weather data entries to process. Each entry must contain a geohash and associated
    /// daily weather data.</param>
    /// <returns>A ModelResult_DDRP object containing geolocated chronological results and syntheses for each geohash in the
    /// input collection.</returns>
    public ModelResult_DDRP CreateMap(IEnumerable<GeolocatedWeatherData> geoDataList)
    {
        var localized = new Dictionary<string, IEnumerable<ChronologicalResult>>();
        var syntheses = new Dictionary<string, IDictionary<string, string?>>();

        foreach (var entry in geoDataList)
        {
            var result = RunSingleLocation(entry.GeoHash, entry.DailyData);
            var latest = result.ResultatsChronologiques;
            if (latest is not null)
            {
                localized[entry.GeoHash] = latest;
            }
            syntheses[entry.GeoHash] = result.Synthese;
        }

        return new ModelResult_DDRP
        {
            GeolocalizedResults = (IDictionary<string, IEnumerable<IChronological>>)localized,
            Syntheses = syntheses,
            Version = string.Empty,
            Synthese = new Dictionary<string, string?>(),
            Links = []
        };
    }

    /////// <inheritdoc/>
    ////public void Start()
    ////{
    ////    if (DailyData == null || DailyData.Count == 0)
    ////        throw new InvalidOperationException("No daily weather data provided (DailyData).");

    ////    var geoHashService = new GeoHashService();
    ////    var geoHash = geoHashService.Encode(((Param_DDRP)Parameters).Latitude, ((Param_DDRP)Parameters).Longitude, 5);

    ////    Results = RunSingleLocation(geoHash.ToString()!, DailyData);

    ////    _chartResults = new List<IChartResult> {
    ////        new DDRPChartResult {
    ////            Title = "DDRP Simulation",
    ////            ShowLegend = true,
    ////            PlotName = string.Empty,
    ////            BiofixDate = Results.Synthese.TryGetValue("BiofixDate", out var biofix) && DateOnly.TryParse(biofix, out var biofixDate)
    ////                ? biofixDate
    ////                : null
    ////        }
    ////    };
    ////}

    /// <summary>
    /// Runs a DDRP simulation from a <see cref="DdrpSimulationInput"/> and returns a <see cref="DdrpSimulationOutput"/>.
    /// Reuses the existing <see cref="RunSingleLocation"/> logic, degree-day calculation, and synthesis.
    /// </summary>
    /// <param name="input">Simulation input containing weather data, coordinates, and culture.</param>
    /// <returns>Simulation output with daily results and summary.</returns>
    public DdrpSimulationOutput Start(DdrpSimulationInput input)
    {
        // Convert input weather to DailyWeatherData used by the engine
        DailyData = [.. input.Weather.Select(w => new DailyWeatherData
        {
            Date = w.Date,
            MinimumTemperature = w.TemperatureMinimale,
            MaximumTemperature = w.TemperatureMaximale,
            AverageTemperature = w.TemperatureMoyenne,
            Precipitation = w.Precipitations
        })];

        Parameters = new Param_DDRP(input.Latitude, input.Longitude, input.CultureUI);

        // Compute geoHash from coordinates (kept as location key)
        var geoHashService = new GeoHashService();
        var geoHash = geoHashService.Encode(input.Latitude, input.Longitude, 5).ToString()!;

        // Run the existing simulation pipeline
        Results = RunSingleLocation(geoHash, DailyData);

        _chartResults =
        [
            new DDRPChartResult
            {
                BiofixDate = Results.Synthese.TryGetValue("BiofixDate", out var biofix) && DateOnly.TryParse(biofix, out var biofixDate)
                    ? biofixDate
                    : null
            }
        ];

        // Convert chronological results to simulation day results
        double previousDdTotal = 0;
        var days = Results.ResultatsChronologiques?
            .Select(cr =>
            {
                var dailyDd = Math.Max(0, cr.DdTotal - previousDdTotal);
                previousDdTotal = cr.DdTotal;

                return new DdrpSimulationDayResult(
                    cr.Date,
                    (float)cr.TMin,
                    (float)cr.TMax,
                    (float)((cr.TMin + cr.TMax) / 2.0),
                    dailyDd,
                    cr.DdAccum,
                    cr.LifeStage,
                    cr.NumGen,
                    cr.StageProgressPercent,
                    OverwinteringFemaleMaturationPercent: DDRPExtension.CalculateOverwinteringFemaleMaturation(
                        SpeciesParams, cr.DdTotal));
            })
            .ToList() ?? [];

        var synthesis = _lastSynthesis;
        var summary = synthesis.Summary
            .Where(kv => kv.Value is not null)
            .ToDictionary(kv => kv.Key, kv => kv.Value!);

        return new DdrpSimulationOutput(
            input.EngineConfigurationId,
            input.Latitude,
            input.Longitude,
            input.CultureUI,
            days,
            summary,
            synthesis.Information,
            synthesis.Events);
    }

    /// <summary>
    /// Builds a localised summary dictionary from an aggregated <see cref="LocationSimulationState"/>.
    /// Exposes the private <see cref="BuildSynthese"/> logic for use by external services (e.g., cohort aggregation).
    /// </summary>
    /// <param name="state">The aggregated location state to summarise.</param>
    /// <returns>A dictionary mapping summary keys to localised string values (stage, generation, degree days, events…).</returns>
    public Dictionary<string, string?> BuildLocationSummary(LocationSimulationState state)
        => BuildSynthese(state);

    /// <summary>
    /// Builds the canonical typed synthesis for a location.
    /// </summary>
    public DdrpSynthesisResult BuildLocationSynthesis(LocationSimulationState state)
        => BuildSynthesis(state);

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Builds a <see cref="PestParameters"/> instance from database configuration entities.
    /// This allows the existing engine logic to work unchanged with database-sourced configurations.
    /// </summary>
    /// <param name="config">DDRP degree-day configuration.</param>
    /// <param name="csConfig">Optional climate suitability configuration.</param>
    /// <returns>A fully populated <see cref="PestParameters"/> matching the database configuration.</returns>
    private static PestParameters BuildPestParametersFromConfig(DdrpConfiguration config, ClimateSuitabilityConfiguration? csConfig)
    {
        var stageOrder = config.StageOrders
            .OrderBy(s => s.OrderIndex)
            .Select(s => s.StageName.ToString())
            .ToList();

        var calcType = config.DDCalculationType?.ToLowerInvariant() switch
        {
            "average" => DegreeDayMethod.Average,
            "triangle" => DegreeDayMethod.Triangle,
            "singlesine" or "single_sine" => DegreeDayMethod.SingleSine,
            _ => DegreeDayMethod.Average,
        };

        var ldt = config.LowerDevelopmentThreshold ?? 0;
        var udt = config.UpperDevelopmentThreshold ?? 999;

        var overwinteringStage = config.OverwinteringStage?.ToString() ?? string.Empty;

        // Map DB pest events to engine event parameters
        var pestEvents = config.PestEvents
            .Select(pe =>
            {
                var labels = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(pe.StageEventEn)) labels["en"] = pe.StageEventEn;
                if (!string.IsNullOrEmpty(pe.StageEventFr)) labels["fr"] = pe.StageEventFr;

                var comments = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(pe.CommentsEn)) comments["en"] = pe.CommentsEn;
                if (!string.IsNullOrEmpty(pe.CommentsFr)) comments["fr"] = pe.CommentsFr;

                return new PestEventParameter
                {
                    StageKey = pe.StageName.ToString(),
                    Stage = pe.StageName.ToString(),
                    DegreeDays = pe.StageEventDD,
                    Label = pe.StageEventEn ?? pe.StageEventFr ?? string.Empty,
                    Comment = pe.CommentsEn ?? pe.CommentsFr,
                    IsBiofix = pe.IsOverwinterEvent ?? false,
                    LabelTranslations = labels,
                    CommentTranslations = comments
                };
            })
            .ToArray();

        return new PestParameters
        {
            CalcType = calcType,
            StageOrder = stageOrder,
            OverwinteringStage = overwinteringStage,
            ObligateDiapause = config.ObligateDiapause ?? false,
            PhotoperiodBiofixHours = config.PhotoperiodBiofixHours,

            // Per-stage thresholds (use global fallback)
            EggLDT = ldt,
            EggUDT = udt,
            LarvaeLDT = ldt,
            LarvaeUDT = udt,
            PupaeLDT = ldt,
            PupaeUDT = udt,
            AdultLDT = ldt,
            AdultUDT = udt,

            // Degree-days per stage
            EggDD = config.EggDD ?? 0,
            LarvaeDD = config.LarvaeDD ?? 0,
            PupDD = config.PupaeDD ?? 0,
            AdultDD = config.AdultDD ?? 0,

            // Overwintering degree-days
            OWEggDD = config.OverwinteringEggDD ?? 0,
            OWLarvaeDD = config.OverwinteringLarvaeDD ?? 0,
            OWPupaeDD = config.OverwinteringPupaeDD ?? 0,
            OWAdultDD = config.OverwinteringAdultDD ?? 0,

            // Reproduction timing
            PreOvipositionDD = config.AdultPreOvipositionDD ?? 0,
            PeakOvipositionAdultDD = config.AdultOvipositionPeakDD ?? 0,

            // Pest events
            PestEvents = pestEvents,

            // Stage translations: species-specific labels of the stage order override the defaults.
            StageTranslations = DefaultStageTranslations.WithOverrides(config.StageOrders
                .Select(s => (s.StageName.ToString(), s.StageLabelFr, s.StageLabelEn))),

            // Emergence distribution
            DistroMean = config.EmergenceDistributionMean ?? 0,
            DistroVar = config.EmergenceDistributionVar ?? 0,
            XDist1 = config.EmergenceDistributionLowerBound,
            XDist2 = config.EmergenceDistributionUpperBound,
            DistroShape = config.EmergenceDistributionShape ?? string.Empty,

            PEMNumGens = config.PemNumGens ?? 0,

            // Climate suitability (from separate configuration entity)
            ExclusionsStressUnits = csConfig?.ExclusionsStressUnits ?? false,
            ColdStressThreshold = csConfig?.ColdStressThreshold ?? 0,
            ColdStressUnitsMax1 = csConfig?.ColdStressUnitsMax1 ?? 0,
            ColdStressUnitsMax2 = csConfig?.ColdStressUnitsMax2 ?? 0,
            HeatStressThreshold = csConfig?.HeatStressThreshold ?? 0,
            HeatStressUnitsMax1 = csConfig?.HeatStressUnitsMax1 ?? 0,
            HeatStressUnitsMax2 = csConfig?.HeatStressUnitsMax2 ?? 0,
        };
    }

    /// <summary>
    /// Processes daily meteorological data for a single geographic location and generates a DDRP model result
    /// containing chronological and summary information.
    /// </summary>
    /// <remarks>The method normalizes culture information for localization of stage translations. If the
    /// specified GeoHash is not present in the internal climate data, it will be added automatically. The method
    /// determines biofix dates based on photoperiod thresholds if configured in species parameters.</remarks>
    /// <param name="geoHash">The GeoHash string representing the geographic location to process. Must be a valid GeoHash that can be decoded
    /// to latitude and longitude.
    /// Warning : GeoHash is used as a key to access to climateData. Don't modify this behavior, the map creation may fail. </param>
    /// <param name="dailyData">A read-only collection of daily meteorological records for the specified location. Each record should contain
    /// the date and temperature data required for model calculations.</param>
    /// <returns>A ModelResult_DDRP object containing the chronological results and summary synthesis for the specified location.
    /// The result includes calculated biofix dates, stage progression, and localized stage translations.</returns>
    private ModelResult_DDRP RunSingleLocation(string geoHash, IReadOnlyCollection<DailyWeatherData> dailyData)
    {
        var geoHasher = new GeoHashService();
        (var latitude, var longitude) = geoHasher.Decode(geoHash);

        if (!climateData.ContainsKey(geoHash))
            AddLocation(geoHash);

        climateData[geoHash].WeatherRecords.Clear();
        foreach (var entry in dailyData)
        {
            // Use .Date to preserve the calendar date without timezone conversion
            // Avoid .UtcDateTime which causes date shift due to timezone offset
            climateData[geoHash].AddDailyData(DateOnly.FromDateTime(entry.Date.Date), entry.MaximumTemperature, entry.MinimumTemperature);
        }

        var state = new LocationSimulationState();
        var cohortStageDD = stageDD.ToArray();
        RunDailyLoop(geoHash, cohortStageDD, state, latitude);
        _lastSynthesis = BuildSynthesis(state);

        var normalizedCulture = _cultureInfo.TwoLetterISOLanguageName.ToLowerInvariant();
        if (normalizedCulture == "iv" || normalizedCulture == "") normalizedCulture = "en";

        var chronoResults = state.DailyResults
                                                    .Select(dr => new ChronologicalResult(dr, SpeciesParams.StageOrder, normalizedCulture, SpeciesParams.StageTranslations))
                                                    .ToList();
        return new ModelResult_DDRP
        {
            IdResults = int.TryParse(UniqueID, out var id) ? id : null,
            Version = string.Empty,
            Synthese = _lastSynthesis.Summary,
            Links = [],
            ResultatsChronologiques = chronoResults
        };
    }

    /// <summary>
    /// Builds a summary dictionary containing key information about the current location state, including stage,
    /// generation, degree days, biofix date, and reached events, formatted and translated according to the specified
    /// cultures.
    /// </summary>
    /// <remarks>The returned dictionary uses the specified UI culture for formatting numeric and date values,
    /// and the normalized culture for translation lookups. If a translation is not found for a stage or event, the
    /// original value is used. The dictionary may contain null values if certain state properties are not
    /// set.</remarks>
    /// <param name="state">The current location state from which to extract summary information.</param>
    /// <returns>A dictionary mapping summary keys to their corresponding string values, formatted and translated according to
    /// the specified cultures. Keys include stage, generation, degree days, biofix date, and event information.</returns>
    private Dictionary<string, string?> BuildSynthese(LocationSimulationState state)
    {
        var cultureInfo = _cultureInfo;
        var cultureLookup = _cultureInfo.TwoLetterISOLanguageName.ToLowerInvariant();
        // Fallback to "en" if culture is invariant or not supported in translations
        if (cultureLookup == "iv" || cultureLookup == "")
        {
            cultureLookup = "en";
        }

        var synthese = new Dictionary<string, string?>();

        var currentStageName = SpeciesParams.StageOrder.ElementAtOrDefault(state.LifeStage - 1) ?? string.Empty;
        // Translate the stage name
        var translatedStage = currentStageName;
        if (SpeciesParams.StageTranslations.TryGetValue(currentStageName, out var stageTranslations) &&
            stageTranslations.TryGetValue(cultureLookup, out var translation))
        {
            translatedStage = translation;
        }

        // -- Header info --
        synthese["StadeActuel"] = translatedStage;
        synthese["GenerationActuelle"] = state.NumGen.ToString(cultureInfo);
        synthese["DdTotal"] = state.DdTotal.ToString("N2", cultureInfo);
        // Format date in user's culture (short date pattern)
        synthese["BiofixDate"] = state.BiofixDate?.ToDateTime(TimeOnly.MinValue).ToString(cultureInfo.DateTimeFormat.ShortDatePattern, cultureInfo);
        if (state.BiofixDate is { } biofixDate
            && DDRPExtension.CalculateOverwinteringFemaleMaturation(SpeciesParams, 0).HasValue)
        {
            synthese["BiofixDateIso"] = biofixDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        var eventsWithDates = state.ReachedEvents
            .Select(entry => new { entry.Key.Event, entry.Key.Generation, Date = entry.Value })
            .OrderBy(x => x.Date)
            .ToList();

        // -- Events info --
        foreach (var item in eventsWithDates)
        {
            var e = item.Event;
            
            // Localized labels and comments
            var label = e.LabelTranslations.TryGetValue(cultureLookup, out var l) ? l : e.Label;
            var commentText = e.CommentTranslations.TryGetValue(cultureLookup, out var c) ? c : e.Comment;
            var stageName = e.Stage;

            // Translate stage name for display
            var translatedStageName = stageName;
            if (SpeciesParams.StageTranslations.TryGetValue(stageName, out var stageTrans) &&
                stageTrans.TryGetValue(cultureLookup, out var stageTranslation))
            {
                translatedStageName = stageTranslation;
            }

            var finalComment = string.IsNullOrWhiteSpace(commentText) ? label : commentText;
            var keyLabel = string.IsNullOrWhiteSpace(label) ? translatedStageName : label;

            var key = string.Create(cultureInfo, $"G{item.Generation} {keyLabel}");
            var dateText = item.Date.ToDateTime(TimeOnly.MinValue).ToString(cultureInfo.DateTimeFormat.ShortDatePattern, cultureInfo);
            synthese[key] = string.Create(cultureInfo, $"{dateText}: {finalComment}");
        }

        return synthese;
    }

    private DdrpSynthesisResult BuildSynthesis(LocationSimulationState state)
    {
        var cultureLookup = _cultureInfo.TwoLetterISOLanguageName.ToLowerInvariant();
        if (cultureLookup is "iv" or "")
        {
            cultureLookup = "en";
        }

        var cultureInfo = _cultureInfo;
        var currentStageName = SpeciesParams.StageOrder.ElementAtOrDefault(state.LifeStage - 1) ?? string.Empty;
        var translatedStage = SpeciesParams.StageTranslations.TryGetValue(currentStageName, out var stageTranslations)
            && stageTranslations.TryGetValue(cultureLookup, out var stageTranslation)
            ? stageTranslation
            : currentStageName;

        var information = new List<DdrpInformationEntry>
        {
            new("StadeActuel", translatedStage),
            new("GenerationActuelle", state.NumGen.ToString(cultureInfo)),
            new("DdTotal", state.DdTotal.ToString("N2", cultureInfo)),
        };

        if (state.BiofixDate.HasValue)
        {
            information.Add(new DdrpInformationEntry(
                "BiofixDate",
                state.BiofixDate.Value.ToDateTime(TimeOnly.MinValue).ToString(
                    cultureInfo.DateTimeFormat.ShortDatePattern,
                    cultureInfo)));
            if (DDRPExtension.CalculateOverwinteringFemaleMaturation(SpeciesParams, 0).HasValue)
            {
                information.Add(new DdrpInformationEntry(
                    "BiofixDateIso",
                    state.BiofixDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
            }
        }

        var eventIssues = GetPestEventConfigurationIssues();
        if (eventIssues.Count > 0)
            information.Add(new DdrpInformationEntry("PestEventConfigurationIssues", string.Join(" | ", eventIssues)));

        var events = state.ReachedEvents
            .Select(entry =>
            {
                var modelEvent = entry.Key.Event;
                var label = modelEvent.LabelTranslations.TryGetValue(cultureLookup, out var translatedLabel)
                    ? translatedLabel
                    : modelEvent.Label;
                var comment = modelEvent.CommentTranslations.TryGetValue(cultureLookup, out var translatedComment)
                    ? translatedComment
                    : modelEvent.Comment;
                var description = string.IsNullOrWhiteSpace(comment) ? label : comment;
                var date = new DateTimeOffset(entry.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
                return new DdrpEventDate(date, description, entry.Key.Generation, modelEvent.StageKey,
                    EventDegreeDays(modelEvent));
            })
            .OrderBy(entry => entry.Date)
            .ToList();

        return new DdrpSynthesisResult(
            BuildSynthese(state),
            information,
            events);
    }

    /// <summary>
    /// Lists the pest events that can never be reached as configured: unknown stage, degree-days above the duration of
    /// the stage, or an overwintering-stage fraction outside 0-1. Photoperiod events (negative degree-days) are ignored.
    /// </summary>
    public IReadOnlyList<string> GetPestEventConfigurationIssues()
    {
        var issues = new List<string>();
        foreach (var pestEvent in SpeciesParams.PestEvents ?? [])
        {
            if (pestEvent.DegreeDays < 0)
                continue;
            var name = string.IsNullOrWhiteSpace(pestEvent.Label) ? pestEvent.StageKey : pestEvent.Label;
            var stageIndex = SpeciesParams.StageOrder.FindIndex(
                stage => stage.Equals(pestEvent.StageKey, StringComparison.OrdinalIgnoreCase));
            if (stageIndex < 0)
                issues.Add(string.Create(CultureInfo.InvariantCulture,
                    $"'{name}': stage {pestEvent.StageKey} is not in the stage order."));
            else if (stageIndex == 0 && pestEvent.DegreeDays > 1)
                issues.Add(string.Create(CultureInfo.InvariantCulture,
                    $"'{name}': {pestEvent.DegreeDays} is not a fraction (0-1) of the overwintering stage."));
            else if (stageIndex > 0 && pestEvent.DegreeDays > stageDD[stageIndex])
                issues.Add(string.Create(CultureInfo.InvariantCulture,
                    $"'{name}': {pestEvent.DegreeDays} DD exceeds the {stageDD[stageIndex]} DD of stage {pestEvent.StageKey}."));
        }

        return issues;
    }

    /// <summary>Event threshold in degree-days since the start of its stage; null for photoperiod events.</summary>
    private double? EventDegreeDays(PestEventParameter pestEvent)
    {
        if (pestEvent.DegreeDays < 0)
            return null;
        var isOverwinteringStage = SpeciesParams.StageOrder.Count > 0
            && pestEvent.StageKey.Equals(SpeciesParams.StageOrder[0], StringComparison.OrdinalIgnoreCase);
        return isOverwinteringStage ? pestEvent.DegreeDays * stageDD[0] : pestEvent.DegreeDays;
    }

    private void InitializeStageThresholds()
    {
        stageLDT = [];
        stageUDT = [];
        stageDD = [];

        foreach (var stage in SpeciesParams.StageOrder)
        {
            switch (stage)
            {
                case Stages.OverwinteringEgg:
                    stageLDT.Add(SpeciesParams.EggLDT);
                    stageUDT.Add(SpeciesParams.EggUDT);
                    stageDD.Add(SpeciesParams.OWEggDD);
                    break;

                case Stages.OverwinteringLarvae:
                    stageLDT.Add(SpeciesParams.LarvaeLDT);
                    stageUDT.Add(SpeciesParams.LarvaeUDT);
                    stageDD.Add(SpeciesParams.OWLarvaeDD);
                    break;

                case Stages.OverwinteringPupae:
                    stageLDT.Add(SpeciesParams.PupaeLDT);
                    stageUDT.Add(SpeciesParams.PupaeUDT);
                    stageDD.Add(SpeciesParams.OWPupaeDD);
                    break;

                case Stages.OverwinteringAdult:
                    stageLDT.Add(SpeciesParams.AdultLDT);
                    stageUDT.Add(SpeciesParams.AdultUDT);
                    stageDD.Add(SpeciesParams.OWAdultDD);
                    break;

                case Stages.Egg:
                    stageLDT.Add(SpeciesParams.EggLDT);
                    stageUDT.Add(SpeciesParams.EggUDT);
                    stageDD.Add(SpeciesParams.EggDD);
                    break;

                case Stages.Larvae:
                    stageLDT.Add(SpeciesParams.LarvaeLDT);
                    stageUDT.Add(SpeciesParams.LarvaeUDT);
                    stageDD.Add(SpeciesParams.LarvaeDD);
                    break;

                case Stages.Pupae:
                    stageLDT.Add(SpeciesParams.PupaeLDT);
                    stageUDT.Add(SpeciesParams.PupaeUDT);
                    stageDD.Add(SpeciesParams.PupDD);
                    break;

                case Stages.Adult:
                    stageLDT.Add(SpeciesParams.AdultLDT);
                    stageUDT.Add(SpeciesParams.AdultUDT);
                    stageDD.Add(SpeciesParams.AdultDD);
                    break;

                default:
                    throw new NotImplementedException("This stage is missing in the parameters");
            }
        }
    }

    private void ProcessClimateStress(LocationSimulationState state, double tmax, double tmin)
    {
        state.ColdMask = tmin < SpeciesParams.ColdStressThreshold ? 1 : 0;
        state.ColdStress = state.ColdMask * Math.Abs(SpeciesParams.ColdStressThreshold - tmin);
        state.ColdUnitsCum += state.ColdStress;

        if (state.ColdUnitsCum >= SpeciesParams.ColdStressUnitsMax2)
        {
            state.ColdExcl = -2;
        }
        else if (state.ColdUnitsCum >= SpeciesParams.ColdStressUnitsMax1)
        {
            state.ColdExcl = -1;
        }
        else
        {
            state.ColdExcl = 0;
        }

        state.HeatMask = tmax > SpeciesParams.HeatStressThreshold ? 1 : 0;
        state.HeatStress = state.HeatMask * Math.Abs(tmax - SpeciesParams.HeatStressThreshold);
        state.HeatUnitsCum += state.HeatStress;

        if (state.HeatUnitsCum >= SpeciesParams.HeatStressUnitsMax2)
        {
            state.HeatExcl = -2;
        }
        else if (state.HeatUnitsCum >= SpeciesParams.HeatStressUnitsMax1)
        {
            state.HeatExcl = -1;
        }
        else
        {
            state.HeatExcl = 0;
        }

        if (state.ColdExcl == 0 && state.HeatExcl == 0)
        {
            state.AllExcl = 0;
        }
        else if ((state.ColdExcl == -1 && state.HeatExcl >= -1) || (state.ColdExcl >= -1 && state.HeatExcl == -1))
        {
            state.AllExcl = -1;
        }
        else
        {
            state.AllExcl = -2;
        }
    }

    private void ProcessLifestageProgression(LocationSimulationState state, double lsDD)
    {
        var progress = 0;

        if (SpeciesParams.ObligateDiapause)
        {
            switch (SpeciesParams.OverwinteringStage)
            {
                case Stages.OverwinteringLarvae:
                    var larvaeIndex = SpeciesParams.StageOrder.IndexOf(Stages.Larvae) + 1;
                    if (state.NumGen <= 1 && state.LifeStage != larvaeIndex && state.DdAccum >= lsDD)
                    {
                        progress = 1;
                    }
                    break;

                case Stages.OverwinteringPupae:
                    var pupaeIndex = SpeciesParams.StageOrder.IndexOf(Stages.Pupae) + 1;
                    if (state.NumGen <= 1 && state.LifeStage != pupaeIndex && state.DdAccum >= lsDD)
                    {
                        progress = 1;
                    }
                    break;

                case Stages.OverwinteringAdult:
                    var adultIndex = SpeciesParams.StageOrder.IndexOf(Stages.Adult) + 1;
                    if (state.NumGen <= 1 && state.LifeStage != adultIndex && state.DdAccum >= lsDD)
                    {
                        progress = 1;
                    }
                    break;

                case Stages.OverwinteringEgg:
                    var eggIndex = SpeciesParams.StageOrder.IndexOf(Stages.Egg) + 1;
                    if (state.NumGen <= 1 && state.LifeStage != eggIndex && state.DdAccum >= lsDD)
                    {
                        progress = 1;
                    }
                    break;
            }
        }
        else
        {
            progress = state.DdAccum >= lsDD ? 1 : 0;
        }

        var adultStageIndex = SpeciesParams.StageOrder.IndexOf(Stages.Adult) + 1;
        if (progress == 1
            && (state.LifeStage == adultStageIndex
                || (SpeciesParams.OverwinteringStage == Stages.OverwinteringAdult && state.LifeStage == 1)))
        {
            state.NumGen++;
        }

        state.LifeStage += progress;

        if (progress == 1)
        {
            state.DdAccum -= lsDD;
        }

        if (state.LifeStage == SpeciesParams.StageOrder.Count + 1)
        {
            state.LifeStage = 2;
        }
    }

    /// <summary>
    /// Processes daily weather data for a specific geographic location, updating the location state with degree-day accumulation, life 
    /// stage progression, and event tracking based on the provided cohort stage degree-day thresholds and photoperiod biofix if configured. 
    /// The method iterates through each day's weather data, computes degree-days, updates the location state accordingly, and records daily 
    /// results for later analysis. 
    /// It also handles climate stress calculations if exclusions are enabled in species parameters. 
    /// </summary>
    /// <param name="geoHash"></param>
    /// <param name="cohortStageDD"></param>
    /// <param name="state"></param>
    /// <param name="latitude"></param>
    private void RunDailyLoop(string geoHash, double[] cohortStageDD, LocationSimulationState state, double latitude)
    {
        var climate = climateData[geoHash];
        var events = SpeciesParams.PestEvents?.OrderBy(e => e.DegreeDays).ToList() ?? [];

        // Compute photoperiod date range for biofix and diapause only if photoperiod is configured
        var photoperiodRange = SpeciesParams.PhotoperiodBiofixHours.HasValue
            ? PhotoperiodCalculator.RangeAtOrAbove(
                climate.WeatherRecords.First().Key.Year,
                latitude,
                SpeciesParams.PhotoperiodBiofixHours.Value)
            : null;

        // If photoperiod is configured => Add this in the PestEvents
        if (photoperiodRange.HasValue)
        {
            var (firstDate, lastDate) = photoperiodRange.Value;
            var biofixEvent = events.FirstOrDefault(evt => evt.IsBiofix && evt.DegreeDays < 0);
            if (biofixEvent != null)
            {
                state.ReachedEvents.TryAdd(new PestEventOccurrence(biofixEvent, 0), DateOnly.FromDateTime(firstDate));
            }
        }

        foreach (var weather in climate.WeatherRecords)
        {
            var tmax = weather.Value.TMax;
            var tmin = weather.Value.TMin;

            if (photoperiodRange.HasValue && !state.BiofixReached)
            {
                if (weather.Key >= DateOnly.FromDateTime(photoperiodRange.Value.First))
                {
                    state.BiofixReached = true;
                    state.BiofixDate = weather.Key;
                }
            }

            var lsLDT = stageLDT[state.LifeStage - 1];
            var lsUDT = stageUDT[state.LifeStage - 1];
            var lsDD = cohortStageDD[state.LifeStage - 1];

            var larvaeIndex = SpeciesParams.StageOrder.IndexOf(Stages.Larvae);
            var larvLDT = stageLDT[larvaeIndex];
            var larvUDT = stageUDT[larvaeIndex];

            var ddTmp = DegreeDayExtension.ComputeDegreeDays(tmax, tmin, lsLDT, lsUDT, SpeciesParams.CalcType);
            var ddTmpLarv = DegreeDayExtension.ComputeDegreeDays(tmax, tmin, larvLDT, larvUDT, SpeciesParams.CalcType);

            if (SpeciesParams.ExclusionsStressUnits)
            {
                ProcessClimateStress(state, tmax, tmin);
            }

            if (!SpeciesParams.PhotoperiodBiofixHours.HasValue || state.BiofixReached)
            {
                state.DdAccum += ddTmp;
                state.DdTotal += ddTmpLarv;
                // As R ddrp_v3: events are tested before today's stage progression.
                RecordReachedEvents(state, events, cohortStageDD, weather.Key);
                ProcessLifestageProgression(state, lsDD);
            }

            state.DailyResults.Add(new DailyResult
            {
                Date = weather.Key,
                TMax = tmax,
                TMin = tmin,
                DdAccum = state.DdAccum,
                DdTotal = state.DdTotal,
                LifeStage = state.LifeStage,
                NumGen = state.NumGen,
                StageDurationDegreeDays = cohortStageDD[state.LifeStage - 1],
                // Progress must use the threshold of the stage recorded AFTER today's transition.
                StageProgressPercent = cohortStageDD[state.LifeStage - 1] > 0
                    ? Math.Clamp(100d * state.DdAccum / cohortStageDD[state.LifeStage - 1], 0d, 100d)
                    : null,
                ColdStress = state.ColdStress,
                HeatStress = state.HeatStress
            });
        }

        // Record the last photoperiod date as diapause trigger if photoperiod is configured
        if (photoperiodRange.HasValue)
        {
            //TODO: Create the label in LabelService.
            var (firstDate, lastDate) = photoperiodRange.Value;
            var diapauseEvent = events.FirstOrDefault(evt => !string.IsNullOrWhiteSpace(evt.Label) &&
                evt.Label.Contains("Diapause", StringComparison.OrdinalIgnoreCase));

            if (diapauseEvent != null && !state.ReachedEvents.Keys.Any(reached => reached.Event.Equals(diapauseEvent)))
            {
                state.ReachedEvents[new PestEventOccurrence(diapauseEvent, state.NumGen)] = DateOnly.FromDateTime(lastDate);
            }
        }
    }

    /// <summary>
    /// Records the pest events reached today, with the R ddrp_v3 pest event map rule: an event belongs to one stage and is
    /// reached, once per generation, on the first day the cohort is in that stage with at least the event degree-days
    /// accumulated since the start of the stage. An event of the overwintering stage is a fraction (0-1) of the cohort's
    /// overwintering duration (R <c>OWEventP</c>).
    /// </summary>
    private void RecordReachedEvents(
        LocationSimulationState state, IReadOnlyList<PestEventParameter> events, double[] cohortStageDD, DateOnly date)
    {
        var stageKey = SpeciesParams.StageOrder[state.LifeStage - 1];
        var isOverwinteringStage = state.LifeStage == 1;
        foreach (var evt in events)
        {
            // Negative degree-days mark the CTIFL photoperiod events, dated outside this rule.
            if (evt.DegreeDays < 0 || !evt.StageKey.Equals(stageKey, StringComparison.OrdinalIgnoreCase))
                continue;
            if (!isOverwinteringStage && state.NumGen == 0 && !FollowsOverwinteringStage(stageKey))
                continue;

            var threshold = isOverwinteringStage ? evt.DegreeDays * cohortStageDD[0] : evt.DegreeDays;
            if (state.DdAccum >= threshold)
                state.ReachedEvents.TryAdd(new PestEventOccurrence(evt, state.NumGen), date);
        }
    }

    /// <summary>
    /// Tells whether a stage of the overwintering generation develops after the overwintering stage (egg, larvae, pupae,
    /// adult order). R ddrp_v3 maps generation-0 events only for those stages.
    /// </summary>
    private bool FollowsOverwinteringStage(string stageKey)
    {
        static int Rank(string stage) => stage switch
        {
            Stages.OverwinteringEgg or Stages.Egg => 0,
            Stages.OverwinteringLarvae or Stages.Larvae => 1,
            Stages.OverwinteringPupae or Stages.Pupae => 2,
            Stages.OverwinteringAdult or Stages.Adult => 3,
            _ => -1
        };

        var (stage, overwintering) = (Rank(stageKey), Rank(SpeciesParams.OverwinteringStage));
        return stage < 0 || overwintering < 0 || stage > overwintering;
    }

    #endregion Private Methods
}
