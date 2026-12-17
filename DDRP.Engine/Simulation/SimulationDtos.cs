using DDRP.Engine.Simulation;

namespace DDRP.Engine.Simulation;

/// <summary>
/// Input payload for one DDRP simulation execution.
/// </summary>
public sealed record class DdrpSimulationInput(
    int EngineConfigurationId,
    double Latitude,
    double Longitude,
    string CultureUI,
    List<DdrpWeatherDayInput> Weather);

/// <summary>
/// Daily weather input used by the simulation endpoint.
/// </summary>
public sealed record class DdrpWeatherDayInput(
    DateTimeOffset Date,
    float TemperatureMinimale,
    float TemperatureMaximale,
    float TemperatureMoyenne,
    float Precipitations = 0f);

/// <summary>
/// Output payload of one DDRP simulation execution.
/// </summary>
/// <param name="EngineConfigurationId">Public PMFL model identifier received in the input.</param>
/// <param name="Latitude">Simulated latitude.</param>
/// <param name="Longitude">Simulated longitude.</param>
/// <param name="CultureUI">Culture used for labels.</param>
/// <param name="Days">Daily results.</param>
/// <param name="Summary">Legacy synthesis dictionary.</param>
/// <param name="Information">Typed synthesis information.</param>
/// <param name="Events">Dated pest events.</param>
/// <param name="CohortDays">Per-cohort trajectories, or null without a usable emergence distribution.</param>
/// <param name="DdrpConfigurationId">Identifier of the DDRP configuration row that was executed.</param>
/// <param name="ModelVersion">Semantic version of that configuration, or null when it has none.</param>
/// <param name="ClimateSuitabilityConfigurationId">Identifier of the climate-suitability configuration used, if any.</param>
/// <param name="ClimateSuitabilityVersion">Semantic version of that climate-suitability configuration, if any.</param>
public sealed record class DdrpSimulationOutput(
    int EngineConfigurationId,
    double Latitude,
    double Longitude,
    string? CultureUI,
    List<DdrpSimulationDayResult> Days,
    Dictionary<string, string> Summary,
    List<DdrpInformationEntry> Information,
    List<DdrpEventDate> Events,
    IReadOnlyList<DdrpCohortDayResult>? CohortDays = null,
    int? DdrpConfigurationId = null,
    string? ModelVersion = null,
    int? ClimateSuitabilityConfigurationId = null,
    string? ClimateSuitabilityVersion = null);

/// <summary>
/// Daily trajectory of a cohort, before any stage or generation aggregation.
/// The weight is normalized across modeled cohorts; it does not represent a population count.
/// </summary>
public sealed record DdrpCohortDayResult(
    DateTimeOffset Date,
    int CohortId,
    int Generation,
    string StageKey,
    string Stage,
    double? StageProgressPercent,
    double CohortWeight,
    double? StageDegreeDays = null,
    double? StageDurationDegreeDays = null);

/// <summary>
/// Typed synthesis information compatible with the PMFL synthesis contract.
/// </summary>
public sealed record class DdrpInformationEntry(string Name, string? Value);

/// <summary>
/// Typed synthesis event compatible with the PMFL event-date contract.
/// </summary>
/// <param name="Date">Date the event is reached.</param>
/// <param name="Description">Localized event comment, or its label.</param>
/// <param name="Generation">Generation that reached the event (0 = overwintering generation).</param>
/// <param name="StageKey">Invariant key of the event stage.</param>
/// <param name="DegreeDays">
/// Event threshold in degree-days since the start of its stage (for an overwintering-stage event, its fraction applied
/// to the nominal overwintering duration); null for photoperiod events.
/// </param>
public sealed record class DdrpEventDate(
    DateTimeOffset Date,
    string? Description,
    int? Generation = null,
    string? StageKey = null,
    double? DegreeDays = null);

public sealed record class DdrpSynthesisResult(
    Dictionary<string, string?> Summary,
    List<DdrpInformationEntry> Information,
    List<DdrpEventDate> Events);

/// <summary>
/// Simulated daily result for one day.
/// </summary>
public sealed record class DdrpSimulationDayResult(
    DateTimeOffset Date,
    float TemperatureMinimale,
    float TemperatureMaximale,
    float TemperatureMoyenne,
    double DailyDegreeDay,
    double AccumulatedDegreeDay,
    string Stage,
    int Generation,
    double? StageProgressPercent = null,
    IReadOnlyList<DdrpStageAbundance>? StageAbundances = null,
    double? OverwinteringFemaleMaturationPercent = null);

/// <summary>
/// Share of the modeled cohort population in one stage and generation, normalized to 100% per day.
/// StageKey is invariant; Stage is localized. This is a relative phenology estimate, without mortality or reproduction.
/// </summary>
public sealed record DdrpStageAbundance(string StageKey, string Stage, int Generation, double AbundancePercent);
