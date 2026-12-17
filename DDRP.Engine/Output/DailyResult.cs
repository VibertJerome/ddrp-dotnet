// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum

using System;
using DDRP.Engine.Simulation;

namespace DDRP.Engine.Output;

// Class to store daily intermediate results
public class DailyResult
{
    #region Public Properties

    public double ColdStress { get; set; }
    public DateOnly Date { get; set; }
    public double DdAccum { get; set; }
    public double DdTotal { get; set; }
    public double HeatStress { get; set; }
    public int LifeStage { get; set; }
    public int NumGen { get; set; }
    /// <summary>Thermal progress within the current stage (0-100), or null when its duration is undefined.</summary>
    public double? StageProgressPercent { get; set; }
    /// <summary>Degree-days required to complete the current stage (cohort-specific for the overwintering stage).</summary>
    public double? StageDurationDegreeDays { get; set; }
    /// <summary>Relative population shares, available when cohort results have been combined.</summary>
    public IReadOnlyList<DdrpStageAbundance>? StageAbundances { get; set; }
    public double TMax { get; set; }
    public double TMin { get; set; }

    #endregion Public Properties
}
