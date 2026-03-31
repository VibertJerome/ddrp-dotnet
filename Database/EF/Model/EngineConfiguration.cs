namespace Ddrp_Dotnet.EF.Model;

/// <summary>
/// Root configuration entity for DDRP calculation engines.
/// </summary>
public class EngineConfiguration
{
    /// <summary>
    /// Primary key identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Latin name associated with the configuration.
    /// </summary>
    public string LatinName { get; set; } = string.Empty;


    public int ModelId { get; set; }

    /// <summary>
    /// Short species code.
    /// </summary>
    public string? SpeciesCode { get; set; }

    /// <summary>
    /// Optional reference URL.
    /// </summary>
    public string? ReferenceUrl { get; set; }

    /// <summary>
    /// Related DDRP configurations.
    /// </summary>
    public virtual ICollection<DdrpConfiguration> DdrpConfigurations { get; set; } = [];

    /// <summary>
    /// Related climate suitability configurations.
    /// </summary>
    public virtual ICollection<ClimateSuitabilityConfiguration> ClimateSuitabilityConfigurations { get; set; } = [];
}
