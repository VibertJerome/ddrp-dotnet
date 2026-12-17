using System.Collections.Generic;
using DDRP.Engine.Maps;
using DDRP.Engine.Output;
using DDRP.Engine.Weather;

namespace DDRP.Engine.Maps;

/// <summary>
/// Interface for DDRP models capable of producing maps.
/// </summary>
public interface IDdrpMapModel
{
    /// <summary>
    /// Localized collection of daily weather data (GeoHash key).
    /// </summary>
    public IReadOnlyCollection<GeolocatedWeatherData> GeoLocalizedDailyData { get; set; }

    /// <summary>
    /// Creates map results for multiple locations.
    /// </summary>
    /// <param name="geoDataList">Geolocated daily weather data.</param>
    /// <returns>Localized results for maps.</returns>
    public ModelResult_DDRP CreateMap(IEnumerable<GeolocatedWeatherData> geoDataList);
}
/// <summary>
/// Daily weather data associated with a GeoHash.
/// </summary>
public record class GeolocatedWeatherData(string GeoHash, IReadOnlyCollection<DailyWeatherData> DailyData);