using System.ComponentModel.DataAnnotations;
using DDRP.EF.Model;

namespace DDRP.EF.Model;

/// <summary>
/// Common contract implemented by all configuration entities attached to an EngineConfiguration.
/// This standardizes core metadata fields across DDRP, ClimateSuitability, Disease, PlantGrowth, etc.
/// </summary>
public interface IConfiguration
{
    /// <summary>
    /// Primary key of the configuration row.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Foreign key to the owning EngineConfiguration.
    /// </summary>
    public int EngineConfigurationId { get; set; }

    /// <summary>
    /// Optional semantic version string for the configuration.
    /// Must follow SemVer (e.g., 1.2.3, 1.2.3-alpha, 1.2.3+build).
    /// </summary>
    [RegularExpression(
        @"^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-((?:0|[1-9]\d*|\d*[a-zA-Z-][0-9a-zA-Z-]*)(?:\.(?:0|[1-9]\d*|\d*[a-zA-Z-][0-9a-zA-Z-]*))*))?(?:\+([0-9a-zA-Z-]+(?:\.[0-9a-zA-Z-]+)*))?$",
        ErrorMessage = "Version must follow semantic versioning (e.g., 1.2.3, 1.2.3-alpha, 1.2.3+build).")]
    [MaxLength(50)]
    public string? Version { get; set; }

    /// <summary>
    /// Optional human-readable notes.
    /// </summary>
    public string? Comments { get; set; }

    /// <summary>
    /// Optional ordering hint when multiple configurations exist for the same engine entry.
    /// Lower values come first. Null means unspecified.
    /// </summary>
    public int? Order { get; set; }

    /// <summary>
    /// Navigation to the owning EngineConfiguration.
    /// </summary>
    public EngineConfiguration EngineConfiguration { get; set; }

    /// <summary>
    /// Kind of calculation engine this configuration belongs to. Not mapped to the database.
    /// </summary>
    public CalculationEngineKind CalculationKind { get; }
}