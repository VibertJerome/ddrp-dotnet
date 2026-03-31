namespace Ddrp_Dotnet.Engine;

/// <summary>
/// Input payload for one DDRP simulation execution.
/// </summary>
public sealed record class DdrpSimulationInput(
    int EngineConfigurationId,
    double Latitude,
    double Longitude,
    string? CultureUI,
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
public sealed record class DdrpSimulationOutput(
    int EngineConfigurationId,
    double Latitude,
    double Longitude,
    string? CultureUI,
    List<DdrpSimulationDayResult> Days,
    IDictionary<string, string> Summary);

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
    int Generation);
