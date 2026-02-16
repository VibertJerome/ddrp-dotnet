using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Ddrp_Dotnet.EF.Model;

namespace Ddrp_Dotnet.EF.Model;

/// <summary>
/// Degree-day (phenology) configuration for an engine configuration.
/// </summary>
public class DdrpConfiguration 
{
    /// <summary>
    /// Primary key identifier.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// FK to the related engine configuration.
    /// </summary>
    public int EngineConfigurationId { get; set; }

    /// <summary>
    /// Degree-day calculation method (e.g., "average" or "triangle").
    /// Original param: <c>calctype</c>.
    /// </summary>
    public string DDCalculationType { get; set; } = string.Empty;

    /// <summary>
    /// Optional semantic version or tag for this degree-day configuration.
    /// </summary>
    [RegularExpression(@"^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-((?:0|[1-9]\d*|\d*[a-zA-Z-][0-9a-zA-Z-]*)(?:\.(?:0|[1-9]\d*|\d*[a-zA-Z-][0-9a-zA-Z-]*))*))?(?:\+([0-9a-zA-Z-]+(?:\.[0-9a-zA-Z-]+)*))?$", ErrorMessage = "Version must follow semantic versioning (e.g., 1.2.3, 1.2.3-alpha, 1.2.3+build).")]
    [MaxLength(50)]
    public string? Version { get; set; }

    /// <summary>
    /// Global lower development threshold (LDT) in °C. When present this value is used
    /// instead of per-stage thresholds (original params: <c>eggLDT</c>, <c>larvaeLDT</c>, <c>pupaeLDT</c>, <c>adultLDT</c>).
    /// </summary>
    public double? LowerDevelopmentThreshold { get; set; }

    /// <summary>
    /// Global upper development threshold (UDT) in °C. Original per-stage names: <c>eggUDT</c>, <c>larvaeUDT</c>, <c>pupaeUDT</c>, <c>adultUDT</c>.
    /// </summary>
    public double? UpperDevelopmentThreshold { get; set; }

    /// <summary>
    /// Optional photoperiod biofix trigger in hours (e.g., 13.5). When null, photoperiod is not used.
    /// Original param: <c>photoperiod</c> (when used in species files).
    /// </summary>
    public double? PhotoperiodBiofixHours { get; set; }

    /// <summary>
    /// When true indicates an obligate diapause for the species.
    /// </summary>
    public bool? ObligateDiapause { get; set; }

    /// <summary>
    /// Overwintering stage (egg, larvae, pupae or adult). Original param: <c>owstage</c> (OE, OL, OP, OA).
    /// </summary>
    public StageKind? OverwinteringStage { get; set; }

    /// <summary>
    /// Start date used by DDRP in dd/MM format (e.g., "01/01"). Defaults to "01/01".
    /// Original param: <c>startdate</c>.
    /// </summary>
    [RegularExpression(@"^(0[1-9]|[12][0-9]|3[01])\/(0[1-9]|1[0-2])$", ErrorMessage = "StartDate must be in dd/MM format (e.g., 01/01 or 01/10).")]
    public string StartDate { get; set; } = "01/01";

    /// <summary>
    /// Degree-days required for egg stage (original param: <c>eggDD</c>).
    /// </summary>
    public double? EggDD { get; set; }

    /// <summary>
    /// Degree-days required for larvae/nymph stage (original param: <c>larvaeDD</c>).
    /// </summary>
    public double? LarvaeDD { get; set; }

    /// <summary>
    /// Optional larvae sub-stage DDs (detailed breakdown). Sum of sub-stages should approximately equal <see cref="LarvaeDD"/>.
    /// </summary>
    public double? LarvaeL1DD { get; set; }

    /// <summary>
    /// Optional larvae sub-stage DDs (L2).
    /// </summary>
    public double? LarvaeL2DD { get; set; }

    /// <summary>
    /// Optional larvae sub-stage DDs (L3).
    /// </summary>
    public double? LarvaeL3DD { get; set; }

    /// <summary>
    /// Optional larvae sub-stage DDs (L4).
    /// </summary>
    public double? LarvaeL4DD { get; set; }

    /// <summary>
    /// Optional larvae sub-stage DDs (L5).
    /// </summary>
    public double? LarvaeL5DD { get; set; }

    /// <summary>
    /// Degree-days required for pupal stage (original param: <c>pupaeDD</c>).
    /// </summary>
    public double? PupaeDD { get; set; }

    /// <summary>
    /// Degree-days required for adult stage (original param: <c>adultDD</c>).
    /// </summary>
    public double? AdultDD { get; set; }

    /// <summary>
    /// Degree-days for adult pre-oviposition period (optional detailed breakdown).
    /// </summary>
    public double? AdultPreOvipositionDD { get; set; }

    /// <summary>
    /// Degree-days for adult oviposition period.
    /// </summary>
    public double? AdultOvipositionDD { get; set; }

    /// <summary>
    /// Degree-days for adult post-oviposition period.
    /// </summary>
    public double? AdultPostOvipositionDD { get; set; }

    /// <summary>
    /// Degree-days at which oviposition peaks (optional).
    /// </summary>
    public double? AdultOvipositionPeakDD { get; set; }

    /// <summary>
    /// Percentage of individuals at the oviposition peak (0-100).
    /// </summary>
    public double? AdultOvipositionPeakPercentage { get; set; }

    /// <summary>
    /// Degree-days for overwintering adult stage (original params related to <c>OWstageDD</c> / stage-specific OW DDs).
    /// </summary>
    public double? OverwinteringAdultDD { get; set; }

    /// <summary>
    /// Degree-days for overwintering larvae stage.
    /// </summary>
    public double? OverwinteringLarvaeDD { get; set; }

    /// <summary>
    /// Degree-days for overwintering egg stage.
    /// </summary>
    public double? OverwinteringEggDD { get; set; }

    /// <summary>
    /// Degree-days for overwintering pupae stage.
    /// </summary>
    public double? OverwinteringPupaeDD { get; set; }

    /// <summary>
    /// Free-form notes about the degree-day configuration or species (original param: <c>comments</c> / <c>fullname</c> and <c>pestof</c> are managed elsewhere).
    /// </summary>
    public string? Comments { get; set; }

    /// <summary>
    /// Optional ordering hint when multiple DDRP configs exist for an engine entry.
    /// </summary>
    public int? Order { get; set; }

    /// <summary>
    /// Mean of the distribution of degree-days to emergence (original param: <c>distro_mean</c>).
    /// </summary>
    public double? EmergenceDistributionMean { get; set; }

    /// <summary>
    /// Variance of the distribution of degree-days to emergence (original param: <c>distro_var</c>).
    /// </summary>
    public double? EmergenceDistributionVar { get; set; }

    /// <summary>
    /// Minimum DDs to emergence (original param: <c>xdist1</c>).
    /// </summary>
    public double? EmergenceDistributionLowerBound { get; set; }

    /// <summary>
    /// Maximum DDs to emergence (original param: <c>xdist2</c>).
    /// </summary>
    public double? EmergenceDistributionUpperBound { get; set; }

    /// <summary>
    /// Shape of the emergence distribution (original param: <c>distro_shape</c>).
    /// </summary>
    public string? EmergenceDistributionShape { get; set; }

    /// <summary>
    /// Number of generations to create phenological event maps (PEMs). Original param: <c>PEMnumgens</c>.
    /// Max value typically 4.
    /// </summary>
    public int? PemNumGens { get; set; }

    /// <summary>
    /// Kind of calculation engine this configuration belongs to. Not mapped to the database.
    /// </summary>
    [NotMapped]
    public CalculationEngineKind CalculationKind => CalculationEngineKind.DdrpPest;

    /// <summary>
    /// Navigation property to the related engine configuration.
    /// </summary>
    public virtual EngineConfiguration EngineConfiguration { get; set; } = null!;

    /// <summary>
    /// Collection of phenological/pest events (maps to event parameters such as <c>eggEventDD</c>, <c>eggEventLabel</c>, etc.).
    /// </summary>
    public virtual ICollection<PestEvent> PestEvents { get; set; } = new List<PestEvent>();

    /// <summary>
    /// Stage order definitions; original param: <c>stgorder</c> (order begins with the overwintering stage).
    /// </summary>
    public virtual ICollection<StageOrder> StageOrders { get; set; } = new List<StageOrder>();
}