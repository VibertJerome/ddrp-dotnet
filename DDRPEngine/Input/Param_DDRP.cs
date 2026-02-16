namespace Ddrp_Dotnet.Engine.Input;

/// <summary>
/// Represents the parameters required to calculate the photoperiod for a specific geographic location.
/// </summary>
/// <param name="Latitude">The latitude of the location, in decimal degrees. Positive values indicate locations north of the equator; negative
/// values indicate locations south of the equator.</param>
/// <param name="Longitude">The longitude of the location, in decimal degrees. Positive values indicate locations east of the Prime Meridian;
/// negative values indicate locations west of the Prime Meridian.</param>
/// <param name="CultureUI">The culture to use for formatting synthesis output (e.g., "fr", "en"). Defaults to "fr" if not specified.</param>
public class Param_DDRP
{
    public Param_DDRP(double Latitude, double Longitude, string? CultureUI = "fr")
    {
        this.Latitude = Latitude;
        this.Longitude = Longitude;
        this.CultureUI = CultureUI;
    }

    public double Latitude { get; }
    public double Longitude { get; }
    public string? CultureUI { get; }
}