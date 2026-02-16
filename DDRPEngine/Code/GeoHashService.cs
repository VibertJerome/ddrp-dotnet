// Ignore Spelling: geohashes geohash Geohasher Voronoi

using Geohash;

namespace Ddrp_Dotnet.Engine.Code;

/// <summary>
/// Provides services for encoding and decoding geohashes, as well as grouping Voronoi cells by geohash.
/// </summary>
public class GeoHashService
{
    #region Private Fields

    /// <summary>
    /// Instance of the Geohasher used for encoding and decoding geohashes.
    /// </summary>
    private readonly Geohasher _geohasher = new();

    #endregion Private Fields

    #region Public Methods

    /// <summary>
    /// Decodes a geohash into its corresponding latitude and longitude.
    /// </summary>
    /// <param name="geoHash">The geohash to decode.</param>
    /// <returns>A tuple containing the latitude and longitude.</returns>
    public (double Lat, double Lon) Decode(string geoHash)
    {
        var (latitude, longitude) = _geohasher.Decode(geoHash);
        return (latitude, longitude);
    }

    /// <summary>
    /// Encodes a latitude and longitude into a geohash with the specified precision.
    /// </summary>
    /// <param name="latitude">The latitude to encode.</param>
    /// <param name="longitude">The longitude to encode.</param>
    /// <param name="precision">The precision of the geohash.</param>
    /// <returns>The encoded geohash.</returns>
    public string Encode(double latitude, double longitude, int precision)
    {
        return _geohasher.Encode(latitude, longitude, precision);
    }

    #endregion Public Methods
}
