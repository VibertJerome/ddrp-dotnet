using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DDRP.EF.Model;

namespace DDRP.EF.Model;

/// <summary>
/// Climate suitability parameters (stress thresholds and unit caps) for an engine configuration.
/// </summary>
public class ClimateSuitabilityConfiguration 
{
    public int Id { get; set; }
    public int EngineConfigurationId { get; set; }

    // Optional semantic version or tag for climate suitability configuration
    [RegularExpression(@"^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-((?:0|[1-9]\d*|\d*[a-zA-Z-][0-9a-zA-Z-]*)(?:\.(?:0|[1-9]\d*|\d*[a-zA-Z-][0-9a-zA-Z-]*))*))?(?:\+([0-9a-zA-Z-]+(?:\.[0-9a-zA-Z-]+)*))?$", ErrorMessage = "Version must follow semantic versioning (e.g., 1.2.3, 1.2.3-alpha, 1.2.3+build).")]
    [MaxLength(50)]
    public string? Version { get; set; }

    public string? Comments { get; set; }

    /// <summary>
    /// Optional ordering hint when multiple climate suitability configs exist.
    /// </summary>
    public int? Order { get; set; }

    public bool? ExclusionsStressUnits { get; set; }

    public double ColdStressThreshold { get; set; }
    public double ColdStressUnitsMax1 { get; set; }
    public double ColdStressUnitsMax2 { get; set; }

    public double HeatStressThreshold { get; set; }
    public double HeatStressUnitsMax1 { get; set; }
    public double HeatStressUnitsMax2 { get; set; }

    public virtual EngineConfiguration EngineConfiguration { get; set; } = null!;

    /// <summary>
    /// Kind of calculation engine this configuration belongs to. Not mapped to the database.
    /// </summary>
    [NotMapped]
    public CalculationEngineKind CalculationKind => CalculationEngineKind.ClimateSuitability;
}