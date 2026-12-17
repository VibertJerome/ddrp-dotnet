using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using DDRP.EF.Model;

namespace DDRP.EF.Model;

/// <summary>
/// Degree-day (phenology) configuration for an engine configuration.
/// </summary>
public class DdrpConfiguration 
{
    /// <summary>Pattern of a semantic version (SemVer 2.0.0), used by <see cref="Version"/>.</summary>
    public const string VersionPattern = @"^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(?:-((?:0|[1-9]\d*|\d*[a-zA-Z-][0-9a-zA-Z-]*)(?:\.(?:0|[1-9]\d*|\d*[a-zA-Z-][0-9a-zA-Z-]*))*))?(?:\+([0-9a-zA-Z-]+(?:\.[0-9a-zA-Z-]+)*))?$";

    /// <summary>Pattern of a dd/MM start date, used by <see cref="StartDate"/>.</summary>
    public const string StartDatePattern = @"^(0[1-9]|[12][0-9]|3[01])\/(0[1-9]|1[0-2])$";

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
    [RegularExpression(VersionPattern, ErrorMessage = "Version must follow semantic versioning (e.g., 1.2.3, 1.2.3-alpha, 1.2.3+build).")]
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
    [RegularExpression(StartDatePattern, ErrorMessage = "StartDate must be in dd/MM format (e.g., 01/01 or 01/10).")]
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
    /// Total adult duration in degree-days, used by the engine as the adult stage duration.
    /// Not the ddrp_v3 <c>adultDD</c>, which is stored in <see cref="AdultOvipositionPeakDD"/>.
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
    /// Degree-days from adult emergence to the oviposition level given by <see cref="AdultOvipositionPeakPercentage"/>
    /// (original param: ddrp_v3 <c>adultDD</c>, where the next egg generation starts).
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
    /// Arithmetic mean of emergence DD (distro_mean), including for lognormal distributions.
    /// For μ_ln and σ_ln: exp(μ_ln + σ_ln²/2).
    /// </summary>
    public double? EmergenceDistributionMean { get; set; }

    /// <summary>
    /// Variance in DD² (distro_var), rather than the logarithmic standard deviation.
    /// For lognormal distributions: (exp(σ_ln²) − 1) × exp(2μ_ln + σ_ln²).
    /// </summary>
    public double? EmergenceDistributionVar { get; set; }

    /// <summary>
    /// Lower bound in DD; two null bounds indicate an untruncated lognormal distribution.
    /// </summary>
    public double? EmergenceDistributionLowerBound { get; set; }

    /// <summary>
    /// Upper bound in DD; preserve the bounds of legacy configurations.
    /// </summary>
    public double? EmergenceDistributionUpperBound { get; set; }

    /// <summary>
    /// Shape of the emergence distribution (original param: <c>distro_shape</c>).
    /// </summary>
    public string? EmergenceDistributionShape { get; set; }

    /// <summary>
    /// Fraction of the population represented by the configured cohorts, between 0 and 1.
    /// </summary>
    public double? CohortPercentage { get; set; }

    /// <summary>
    /// Number of generations to create phenological event maps (PEMs). Original param: <c>PEMnumgens</c>.
    /// Max value typically 4.
    /// </summary>
    public int? PemNumGens { get; set; }

    /// <summary>
    /// Lifecycle status of this version: <see cref="DdrpConfigurationStatus.Draft"/> (editable, never run by the
    /// simulation routes), <see cref="DdrpConfigurationStatus.Published"/> (read-only, may run) or
    /// <see cref="DdrpConfigurationStatus.Retired"/>. Rows created before versioning are published.
    /// </summary>
    [MaxLength(20)]
    public string Status { get; set; } = DdrpConfigurationStatus.Published;

    /// <summary>
    /// Configuration this draft was copied from, or null for a configuration created from scratch or before versioning.
    /// </summary>
    public int? BasedOnConfigurationId { get; set; }

    /// <summary>
    /// What changed in this version and why, written by the curator when publishing.
    /// </summary>
    public string? Changelog { get; set; }

    /// <summary>
    /// UTC instant of the last change made through the version routes, or null.
    /// </summary>
    public DateTime? UpdatedOn { get; set; }

    /// <summary>
    /// Opaque identifier of the author of the last change, as sent by the client (PMFL sends <c>pmfl-user:{id}</c>);
    /// never an e-mail address or a name.
    /// </summary>
    [MaxLength(100)]
    public string? UpdatedBy { get; set; }

    /// <summary>
    /// Returns the configuration the simulation routes run for an engine configuration: the published configuration
    /// with the lowest <see cref="Order"/> (null last), then the lowest identifier. Drafts and retired versions never
    /// run.
    /// </summary>
    /// <param name="configurations">Configurations of one engine configuration.</param>
    /// <returns>The configuration to run, or null when none is published.</returns>
    public static DdrpConfiguration? SelectForRun(IEnumerable<DdrpConfiguration> configurations)
        => OrderForRun(configurations).FirstOrDefault(c => c.Status == DdrpConfigurationStatus.Published);

    /// <summary>
    /// Orders configurations as the simulation routes consider them: published ones first by <see cref="Order"/>
    /// (null last) then identifier, then the other statuses by identifier.
    /// </summary>
    /// <param name="configurations">Configurations of one engine configuration.</param>
    /// <returns>The ordered configurations.</returns>
    public static IEnumerable<DdrpConfiguration> OrderForRun(IEnumerable<DdrpConfiguration> configurations)
        => configurations
            .OrderBy(c => c.Status == DdrpConfigurationStatus.Published ? 0 : 1)
            .ThenBy(c => c.Status == DdrpConfigurationStatus.Published ? c.Order ?? int.MaxValue : 0)
            .ThenBy(c => c.Id);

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