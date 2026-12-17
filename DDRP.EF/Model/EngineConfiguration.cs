using DDRP.EF.Model;

namespace DDRP.EF.Model;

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

    /// <summary>
    /// French common name.
    /// </summary>
    public string? FrenchName { get; set; }

    /// <summary>
    /// English common name.
    /// </summary>
    public string? EnglishName { get; set; }

    /// <summary>
    /// Public PMFL model identifier (nullable in the database).
    /// </summary>
    public int? ModelId { get; set; }

    /// <summary>
    /// Optional taxonomy identifier of the species.
    /// </summary>
    public int? TaxonomyId { get; set; }

    /// <summary>
    /// Forecast flag stored with the configuration.
    /// </summary>
    public bool Forecast { get; set; }

    /// <summary>
    /// Maximum number of weather days stored with the configuration.
    /// </summary>
    public int MaxAllowedWeatherDays { get; set; }

    /// <summary>
    /// Model information in French (Markdown).
    /// </summary>
    public string? MarkdownInformationFr { get; set; }

    /// <summary>
    /// Model information in English (Markdown).
    /// </summary>
    public string? MarkdownInformationEn { get; set; }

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
