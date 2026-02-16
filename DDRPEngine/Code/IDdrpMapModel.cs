using Ddrp_Dotnet.Engine.Output;
using System.Collections.Generic;

namespace Ddrp_Dotnet.Engine.Code;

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
/// Données météo quotidiennes associées à un GeoHash.
/// </summary>
public record class GeolocatedWeatherData(string GeoHash, IReadOnlyCollection<DailyWeatherData> DailyData);