// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum Dotnet
namespace DDRP.Engine.Weather;

    /// <summary>
    /// Represents a normalized daily weather measurement for PMFL.
    /// <para>
    /// Alignment and validation rules:
    /// - The Date field must represent the start of the day (midnight, in UTC).
    /// - Measurements must be sorted by ascending date and spaced exactly one day apart.
    /// - Dates are in UTC (no daylight saving time changes).
    /// - Only one measurement per date (no duplicates).
    /// </para>
    /// </summary>
    public record class DailyWeatherData
    {
        /// <summary>
        /// Measurement date.
        /// </summary>
        public DateTimeOffset Date { get; init; }

        /// <summary>
        /// Amount of precipitation fallen in 24 hours (in millimeters, tenths included).
        /// </summary>
        public float Precipitation { get; init; }

        /// <summary>
        /// Minimum temperature in shelter (in degrees Celsius, tenths included).
        /// </summary>
        public float MinimumTemperature { get; init; }

        /// <summary>
        /// Maximum temperature in shelter (in degrees Celsius, tenths included).
        /// </summary>
        public float MaximumTemperature { get; init; }

        /// <summary>
        /// Daily average of hourly temperatures in shelter (in degrees Celsius, tenths included).
        /// </summary>
        public float AverageTemperature { get; init; }
    }