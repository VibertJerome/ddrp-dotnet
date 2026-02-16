namespace Ddrp_Dotnet.EF.Model;

/// <summary>
/// Ordered list of stages for a degree-day configuration.
/// </summary>
public class StageOrder
{
    public int Id { get; set; }
    
    public int DegreeDayConfigurationId { get; set; }

    public StageKind StageName { get; set; }

    public int OrderIndex { get; set; }

    public virtual DdrpConfiguration DegreeDayConfiguration { get; set; } = null!;
}