// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum

using System;

namespace Ddrp_Dotnet.Engine.Output.Code;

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
    public double TMax { get; set; }
    public double TMin { get; set; }

    #endregion Public Properties
}