using System;
using System.Collections.Generic;
using System.Linq;
using DDRP.Engine.Output;

namespace DDRP.Engine.Output;


/// <summary>
/// DDRP chronological result for a day.
/// </summary>
public class ChronologicalResult : IChronological
{
    /// <inheritdoc/>
    public DateTimeOffset Date { get; set; }
    public double TMax { get; set; }
    public double TMin { get; set; }
    public double DdAccum { get; set; }
    public double DdTotal { get; set; }
    public string LifeStage { get; set; } = string.Empty;
    public int NumGen { get; set; }
    /// <summary>Thermal progress within the current stage (0-100), or null when undefined.</summary>
    public double? StageProgressPercent { get; set; }
    public double ColdStress { get; set; }
    public double HeatStress { get; set; }

    public ChronologicalResult()
    {
    }

    public ChronologicalResult(DailyResult dr, IEnumerable<string>? stageOrder = null, string? cultureUI = null, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? stageTranslations = null)
    {
        Date = dr.Date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        TMax = dr.TMax;
        TMin = dr.TMin;
        DdAccum = dr.DdAccum;
        DdTotal = dr.DdTotal;
        var stageName = stageOrder?.ElementAtOrDefault(dr.LifeStage - 1) ?? dr.LifeStage.ToString();
        LifeStage = TranslateStage(stageName, cultureUI ?? "en", stageTranslations);
        NumGen = dr.NumGen;
        StageProgressPercent = dr.StageProgressPercent;
        ColdStress = dr.ColdStress;
        HeatStress = dr.HeatStress;
    }

    private static string TranslateStage(string stageName, string culture, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? stageTranslations)
    {
        // Look for the translation in the injected dictionary
        if (stageTranslations != null &&
            stageTranslations.TryGetValue(stageName, out var translations) &&
            translations.TryGetValue(culture, out var translation))
        {
            return translation;
        }

        // Fallback: display the English stage name
        return stageName;
    }
}
