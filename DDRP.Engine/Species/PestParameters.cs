// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum

using System;
using System.Collections.Generic;
using DDRP.Engine.DegreeDays;
using DDRP.Engine.Species;

namespace DDRP.Engine.Species;

public class PestParameters
{
    #region Public Properties

    public double AdultDD { get; set; }
    public double AdultEventDD { get; set; }
    public string AdultEventLabel { get; set; } = string.Empty;
    public double AdultLDT { get; set; }
    public double AdultUDT { get; set; }
    public DegreeDayMethod CalcType { get; set; } = DegreeDayMethod.Average;

    // Climate suitability parameters
    public double ColdStressThreshold { get; set; }

    public double ColdStressUnitsMax1 { get; set; }
    public double ColdStressUnitsMax2 { get; set; }
    public double HeatStressThreshold { get; set; }
    public double HeatStressUnitsMax1 { get; set; }
    public double HeatStressUnitsMax2 { get; set; }

    // Emergence distribution parameters
    public double DistroMean { get; set; }

    public string DistroShape { get; set; } = string.Empty;
    public double DistroVar { get; set; }
    public double EggDD { get; set; }
    public double EggEventDD { get; set; }
    public string EggEventLabel { get; set; } = string.Empty;

    // Lower Development Thresholds by stage
    public double EggLDT { get; set; }

    // Upper Development Thresholds by stage
    public double EggUDT { get; set; }

    public bool ExclusionsStressUnits { get; set; }
    public string FullName { get; set; } = string.Empty;

    public double LarvaeDD { get; set; }
    public double LarvaeEventDD { get; set; }
    public string LarvaeEventLabel { get; set; } = string.Empty;
    public double LarvaeLDT { get; set; }
    public double LarvaeUDT { get; set; }
    public bool ObligateDiapause { get; set; }
    public string OverwinteringStage { get; set; } = string.Empty;

    // Degree-days required for each stage
    public double OWAdultDD { get; set; }

    public double OWEggDD { get; set; }
    public double OWLarvaeDD { get; set; }
    public double OWPupaeDD { get; set; }
    public string OWEventLabel { get; set; } = string.Empty;
    public double OWEventP { get; set; }

    // Pest Event Map parameters
    public int PEMNumGens { get; set; }

    public List<string> PestOf { get; set; } = [];
    public double PupaeEventDD { get; set; }
    public string? PupaeEventLabel { get; set; }
    public double PupaeLDT { get; set; }
    public double PupaeUDT { get; set; }
    public double PupDD { get; set; }
    public List<string> StageOrder { get; set; } = [];

    public double? XDist1 { get; set; }

    public double? XDist2 { get; set; }

    /// <summary>Indicates a full lognormal distribution without truncation in thermal time.</summary>
    public bool HasUnboundedLogNormalDistribution =>
        DistroShape == "lognormal" && XDist1 is null && XDist2 is null;

    // Photoperiod biofix parameters
    public double? PhotoperiodBiofixHours { get; set; }

    // Reproduction timing parameters (optional, not yet used in core loop)
    public double PreOvipositionDD { get; set; }

    public double PeakOvipositionAdultDD { get; set; }

    /// <summary>
    /// Model events loaded from the database.
    /// </summary>
    public IReadOnlyCollection<PestEventParameter> PestEvents { get; set; } = Array.Empty<PestEventParameter>();

    /// <summary>
    /// Stage name translations (key: English stage name; value: dictionary mapping cultures to translations).
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> StageTranslations { get; set; } = DefaultStageTranslations.Translations;

    public PestParameters()
    {
        // Force initialization to avoid any issues with property initializers in some contexts
        StageTranslations = DefaultStageTranslations.Translations;
        PestEvents = Array.Empty<PestEventParameter>();
        PestOf = [];
        StageOrder = [];
    }

    #endregion Public Properties
}

/// <summary>A pest event reached by one generation (0 = overwintering generation).</summary>
/// <param name="Event">Event definition.</param>
/// <param name="Generation">Generation that reached the event.</param>
public readonly record struct PestEventOccurrence(PestEventParameter Event, int Generation);

/// <summary>
/// Pest event of one life stage, as the R ddrp_v3 pest event maps: reached once per generation when the degree-days
/// accumulated since the start of the stage reach <see cref="DegreeDays"/>.
/// </summary>
public class PestEventParameter
{
    /// <summary>
    /// Internal stage key (untranslated English name) used for comparisons.
    /// </summary>
    public string StageKey { get; set; } = string.Empty;
    /// <summary>Stage name of the event.</summary>
    public string Stage { get; set; } = string.Empty;
    /// <summary>
    /// Degree-days since the start of the stage. For the overwintering stage: fraction (0-1) of the cohort's
    /// overwintering duration (R <c>OWEventP</c>). Negative: CTIFL photoperiod marker, dated outside the degree-day rule.
    /// </summary>
    public double DegreeDays { get; set; }
    /// <summary>Default event label.</summary>
    public string Label { get; set; } = string.Empty;
    /// <summary>True for an event of the overwintering generation (database <c>IsOverwinterEvent</c>).</summary>
    public bool IsBiofix { get; set; }
    /// <summary>Default event comment.</summary>
    public string? Comment { get; set; }

    /// <summary>
    /// Event label translations (culture -> translation).
    /// </summary>
    public IReadOnlyDictionary<string, string> LabelTranslations { get; set; } = new Dictionary<string, string>();

    /// <summary>
    /// Event comment translations (culture -> translation).
    /// </summary>
    public IReadOnlyDictionary<string, string> CommentTranslations { get; set; } = new Dictionary<string, string>();

    /// <summary>
    /// Generates a hash code based on the event parameter properties.
    /// </summary>
    public override int GetHashCode()
    {
        return HashCode.Combine(Stage, DegreeDays, Label, IsBiofix);
    }

    /// <summary>
    /// Determines whether two event parameters are equal.
    /// </summary>
    public override bool Equals(object? obj)
    {
        if (obj is not PestEventParameter other)
            return false;

        return Stage == other.Stage
            && Math.Abs(DegreeDays - other.DegreeDays) < 0.0001
            && Label == other.Label
            && IsBiofix == other.IsBiofix;
    }
}
