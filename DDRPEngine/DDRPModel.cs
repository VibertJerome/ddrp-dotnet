// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum Dotnet
using Ddrp_Dotnet.EF.Model;
using Ddrp_Dotnet.Engine.Code;
using System.Globalization;

namespace Ddrp_Dotnet.Engine;

/// <summary>
/// The main DDRP model class for degree-day calculations and pest development tracking
/// </summary>
public class DDRPModel
{
    #region Private Fields

    private readonly Dictionary<string, ClimateData> climateData;
    private readonly Dictionary<string, Dictionary<int, LocationState>> cohortLocationStates;

    private readonly Dictionary<string, LocationState> locationStates;
    private IEnumerable<IChartResult> _chartResults = new List<IChartResult>();

    private readonly CultureInfo _cultureInfo;

    private List<double> stageDD;

    private List<double> stageLDT;

    // Lower Development Thresholds for EACH stage
    private List<double> stageUDT;

    #endregion Private Fields

    #region Public Constructors

    /// <summary>
    /// Constructor for DDRPModel
    /// </summary>
    /// <param name="pestParameters"></param>
    /// <param name="numCohorts"></param>
    /// <param name="cohortPerc"></param>
    /// <param name="cultureInfo"></param>
    public DDRPModel(IEnumerable<PestParameters> pestParameters, int numCohorts = 7, double cohortPerc = 0.95, CultureInfo? cultureInfo = null)
    {
        ////_ = new PestParameterService();

        // TODO: Should be able to load multiple species parameters !
        SpeciesParams = pestParameters.First();

        locationStates = [];
        climateData = [];
        ModelCohortData = new CohortData(numCohorts, cohortPerc);

        // Initialize the new dictionary
        cohortLocationStates = [];

        _cultureInfo = CultureInfo.GetCultureInfo((cultureInfo ?? CultureInfo.CurrentUICulture).Name, true);

        // Set up stage thresholds
        InitializeStageThresholds();
    }

    /// <summary>
    /// Constructor that initializes DDRPModel from database configuration entities.
    /// </summary>
    /// <param name="ddrpConfig">DDRP degree-day configuration from database.</param>
    /// <param name="csConfig">Optional climate suitability configuration for stress exclusions.</param>
    /// <param name="numCohorts">Number of cohorts for population modeling.</param>
    /// <param name="cohortPerc">Cohort confidence interval percentage.</param>
    /// <param name="cultureInfo">Culture for stage translations and date formatting.</param>
    public DDRPModel(DdrpConfiguration ddrpConfig, ClimateSuitabilityConfiguration? csConfig = null, int numCohorts = 7, double cohortPerc = 0.95, CultureInfo? cultureInfo = null)
        : this([BuildPestParametersFromConfig(ddrpConfig, csConfig)], numCohorts, cohortPerc, cultureInfo)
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

    /// <summary>Accès en lecture seule aux mesures quotidiennes.</summary>
    public IReadOnlyCollection<DailyWeatherData> DailyData { get; set; } = new List<DailyWeatherData>();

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
    public IReadOnlyCollection<GeolocatedWeatherData> GeoLocalizedDailyData { get; set; } = new List<GeolocatedWeatherData>();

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
            locationStates.Add(locationId, new LocationState());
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
        using StreamWriter writer = new StreamWriter(filePath);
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
    public LocationState GetLocationResults(string locationId, int cohort)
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
    public LocationState GetLocationResults(string locationId)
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
    /// Run the model for a given cohort
    /// </summary>
    public void RunModelForCohort(int cohort, double[] cohortStageDD)
    {
        var geoHasher = new GeoHashService();

        foreach (var location in locationStates.Keys)
        {
            var cohortState = new LocationState();

            (var latitude, var longitude) = geoHasher.Decode(location);

            RunDailyLoop(location, cohortStageDD, cohortState, latitude, longitude);

            if (!cohortLocationStates.TryGetValue(location, out var value))
            {
                value = [];
                cohortLocationStates[location] = value;
            }

            value[cohort] = cohortState;
        }
    }

    /// <inheritdoc/>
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
            Links = Array.Empty<Link>()
        };
    }

    /////// <inheritdoc/>
    ////public void Start()
    ////{
    ////    if (DailyData == null || DailyData.Count == 0)
    ////        throw new InvalidOperationException("Aucune donnée météo quotidienne fournie (DailyData).");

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
        DailyData = input.Weather.Select(w => new DailyWeatherData
        {
            Date = w.Date,
            MinimumTemperature = w.TemperatureMinimale,
            MaximumTemperature = w.TemperatureMaximale,
            AverageTemperature = w.TemperatureMoyenne,
            Precipitation = w.Precipitations
        }).ToList();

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
        var days = Results.ResultatsChronologiques?
            .Select(cr => new DdrpSimulationDayResult(
                cr.Date,
                (float)cr.TMin,
                (float)cr.TMax,
                (float)((cr.TMin + cr.TMax) / 2.0),
                cr.DdAccum - cr.DdTotal + cr.DdTotal, // DailyDegreeDay approximation from accumulated
                cr.DdAccum,
                cr.LifeStage,
                cr.NumGen))
            .ToList() ?? [];

        // Build summary from existing synthesis (filter null values)
        var summary = Results.Synthese
            .Where(kv => kv.Value is not null)
            .ToDictionary(kv => kv.Key, kv => kv.Value!);

        return new DdrpSimulationOutput(
            input.EngineConfigurationId,
            input.Latitude,
            input.Longitude,
            input.CultureUI,
            days,
            summary);
    }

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
            .Select(pe => new PestEventParameter
            {
                StageKey = pe.StageName.ToString(),
                Stage = pe.StageName.ToString(),
                DegreeDays = pe.StageEventDD,
                Label = pe.StageEventEn ?? pe.StageEventFr ?? string.Empty,
                LabelEn = pe.StageEventEn,
                LabelFr = pe.StageEventFr,
                Comment = pe.CommentsEn ?? pe.CommentsFr,
                CommentEn = pe.CommentsEn,
                CommentFr = pe.CommentsFr,
                IsBiofix = pe.IsOverwinterEvent ?? false,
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

            // Emergence distribution
            DistroMean = config.EmergenceDistributionMean ?? 0,
            DistroVar = config.EmergenceDistributionVar ?? 0,
            XDist1 = config.EmergenceDistributionLowerBound ?? 0,
            XDist2 = config.EmergenceDistributionUpperBound ?? 0,
            DistroShape = config.EmergenceDistributionShape ?? string.Empty,

            PEMNumGens = config.PemNumGens ?? 0,

            // Stage name translations
            StageTranslations = DefaultStageTranslations.Translations,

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

        var state = new LocationState();
        var cohortStageDD = stageDD.ToArray();
        RunDailyLoop(geoHash, cohortStageDD, state, latitude, longitude);

        var normalizedCulture = _cultureInfo.TwoLetterISOLanguageName.ToLowerInvariant();

        var chronoResults = state.DailyResults.Select(dr => new ChronologicalResult(dr, SpeciesParams.StageOrder, normalizedCulture, SpeciesParams.StageTranslations)).ToList();
        var synthese = BuildSynthese(state);

        return new ModelResult_DDRP
        {
            IdResults = int.TryParse(UniqueID, out var id) ? id : null,
            Version = string.Empty,
            Synthese = synthese,
            Links = Array.Empty<Link>(),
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
    private Dictionary<string, string?> BuildSynthese(LocationState state)
    {
        var cultureInfo = _cultureInfo;
        var cultureLookup = _cultureInfo.TwoLetterISOLanguageName.ToLowerInvariant();

        var synthese = new Dictionary<string, string?>();

        var currentStageName = SpeciesParams.StageOrder.ElementAtOrDefault(state.LifeStage - 1) ?? string.Empty;
        // Traduire le nom du stage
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

        var eventsWithDates = state.ReachedEvents
            .Select(entry => new { Event = entry.Key, Date = entry.Value })
            .OrderBy(x => x.Date)
            .ToList();

        // -- Events info --
        foreach (var item in eventsWithDates)
        {
            var e = item.Event;
            var stageName = e.Stage;
            var localizedLabel   = cultureLookup == "fr" ? e.LabelFr   ?? e.LabelEn   ?? e.Label
                                                        : e.LabelEn   ?? e.LabelFr   ?? e.Label;
            var localizedComment = cultureLookup == "fr" ? e.CommentFr ?? e.CommentEn ?? e.Comment
                                                        : e.CommentEn ?? e.CommentFr ?? e.Comment;
            var comment   = string.IsNullOrWhiteSpace(localizedComment) ? localizedLabel : localizedComment;
            var keyLabel  = string.IsNullOrWhiteSpace(localizedLabel) ? stageName : localizedLabel;
            var key = string.Create(cultureInfo, $"G{e.Generation} {keyLabel}");
            var dateText = item.Date.ToDateTime(TimeOnly.MinValue).ToString(cultureInfo.DateTimeFormat.ShortDatePattern, cultureInfo);
            synthese[key] = string.Create(cultureInfo, $"{dateText}: {comment}");
        }

        return synthese;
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

    private void ProcessClimateStress(LocationState state, double tmax, double tmin)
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

    private void ProcessLifestageProgression(LocationState state, double lsDD)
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

        if (SpeciesParams.OverwinteringStage == Stages.OverwinteringAdult)
        {
            var lifestage2 = state.LifeStage;
            if (lifestage2 == 1)
            {
                lifestage2 = 5;
            }

            if (progress == 1 && lifestage2 == 5)
            {
                state.NumGen++;
            }
        }
        else
        {
            var adultIndex = SpeciesParams.StageOrder.IndexOf(Stages.Adult) + 1;
            if (progress == 1 && state.LifeStage == adultIndex)
            {
                state.NumGen++;
            }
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

    private void RunDailyLoop(string geoHash, double[] cohortStageDD, LocationState state, double latitude, double longitude)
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
            if (biofixEvent != null && !state.ReachedEvents.ContainsKey(biofixEvent))
            {
                state.ReachedEvents[biofixEvent] = DateOnly.FromDateTime(firstDate);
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

            var previousDdTotal = state.DdTotal;
            var previousDdAccum = state.DdAccum;

            if (!SpeciesParams.PhotoperiodBiofixHours.HasValue || state.BiofixReached)
            {
                state.DdAccum += ddTmp;
                state.DdTotal += ddTmpLarv;
                ProcessLifestageProgression(state, lsDD);

                // Track events that are reached on this day
                foreach (var evt in events)
                {
                    if (state.ReachedEvents.ContainsKey(evt))
                    {
                        continue;
                    }

                    var currentStageIndex = state.LifeStage - 1;
                    var currentStageKey = currentStageIndex >= 0 && currentStageIndex < SpeciesParams.StageOrder.Count
                        ? SpeciesParams.StageOrder[currentStageIndex]
                        : string.Empty;
                    var currentStageDuration = currentStageIndex >= 0 && currentStageIndex < cohortStageDD.Length
                        ? cohortStageDD[currentStageIndex]
                        : 0d;

                    var isStageRelativeEvent = !string.IsNullOrWhiteSpace(evt.StageKey)
                        && evt.StageKey.Equals(currentStageKey, StringComparison.OrdinalIgnoreCase)
                        && evt.DegreeDays <= currentStageDuration;

                    var isReached = isStageRelativeEvent
                        ? previousDdAccum < evt.DegreeDays && state.DdAccum >= evt.DegreeDays
                        : previousDdTotal < evt.DegreeDays && state.DdTotal >= evt.DegreeDays;

                    if (isReached)
                    {
                        evt.Generation = state.NumGen;
                        state.ReachedEvents[evt] = weather.Key;
                    }
                }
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

            if (diapauseEvent != null && !state.ReachedEvents.ContainsKey(diapauseEvent))
            {
                state.ReachedEvents[diapauseEvent] = DateOnly.FromDateTime(lastDate);
            }
        }
    }

    #endregion Private Methods
}