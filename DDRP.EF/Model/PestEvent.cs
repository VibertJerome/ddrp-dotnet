using DDRP.EF.Model;

namespace DDRP.EF.Model;

/// <summary>
/// Event marker tied to degree-day configuration (e.g., egg hatch, adult emergence).
/// </summary>
public class PestEvent
{
    public int Id { get; set; }
    public int DegreeDayConfigurationId { get; set; }
    public StageKind StageName { get; set; }
    public double StageEventDD { get; set; }
    public bool? IsOverwinterEvent { get; set; }

    public string? StageEventFr { get; set; }
    public string? StageEventEn { get; set; }
    public string? CommentsFr { get; set; }
    public string? CommentsEn { get; set; }
    public virtual DdrpConfiguration DegreeDayConfiguration { get; set; } = null!;
}