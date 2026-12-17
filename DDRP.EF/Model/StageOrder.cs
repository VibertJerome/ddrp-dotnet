using DDRP.EF.Model;

namespace DDRP.EF.Model;

/// <summary>
/// Ordered list of stages for a degree-day configuration.
/// </summary>
public class StageOrder
{
    /// <summary>Primary key.</summary>
    public int Id { get; set; }

    /// <summary>DDRP configuration this stage belongs to.</summary>
    public int DegreeDayConfigurationId { get; set; }

    /// <summary>Engine stage (invariant key such as <c>Pupae</c>).</summary>
    public StageKind StageName { get; set; }

    /// <summary>Position of the stage in the life cycle, starting at 0 for the overwintering stage.</summary>
    public int OrderIndex { get; set; }

    /// <summary>
    /// Optional species-specific French display label of the stage (for example "Pré-oviposition" for the pupae stage
    /// of a hemimetabolous species). Null: the engine default label is used.
    /// </summary>
    public string? StageLabelFr { get; set; }

    /// <summary>Optional species-specific English display label of the stage. Null: the engine default label is used.</summary>
    public string? StageLabelEn { get; set; }

    /// <summary>Owning DDRP configuration.</summary>
    public virtual DdrpConfiguration DegreeDayConfiguration { get; set; } = null!;
}
