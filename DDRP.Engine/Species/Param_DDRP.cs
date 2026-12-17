namespace DDRP.Engine.Species;

/// <summary>
/// Represents the parameters required to calculate the photoperiod for a specific geographic location.
/// </summary>
/// <param name="Latitude">The latitude of the location, in decimal degrees. Positive values indicate locations north of the equator; negative
/// values indicate locations south of the equator.</param>
/// <param name="Longitude">The longitude of the location, in decimal degrees. Positive values indicate locations east of the Prime Meridian;
/// negative values indicate locations west of the Prime Meridian.</param>
/// <param name="CultureUI">The culture to use for formatting synthesis output (e.g., "fr", "en"). Defaults to "fr" if not specified.</param>
public class Param_DDRP(double Latitude, double Longitude, string CultureUI = "fr")
{
    public double Latitude { get; } = Latitude;
    public double Longitude { get; } = Longitude;
    public string? CultureUI { get; } = CultureUI;
}