// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum

using Ddrp_Dotnet.Engine.Output;
using System;

namespace Ddrp_Dotnet.Engine.Code;

/// <summary>
/// Simple chart result for DDRP (to be replaced by a real chart)
/// </summary>
public class DDRPChartResult : IChartResult
{
    #region Public Properties

    /// <summary>
    /// Optional photoperiod biofix date for this location (null if not used or not reached).
    /// </summary>
    public DateOnly? BiofixDate { get; set; }
    public bool ShowLegend { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
    public string PlotName { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
    public string Title { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

    #endregion Public Properties
}
