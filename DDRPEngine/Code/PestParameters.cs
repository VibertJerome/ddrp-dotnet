// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum

using System;
using System.Collections.Generic;

namespace Ddrp_Dotnet.Engine.Code;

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

    public double XDist1 { get; set; }

    public double XDist2 { get; set; }

    // Photoperiod biofix parameters
    public double? PhotoperiodBiofixHours { get; set; }

    // Reproduction timing parameters (optional, not yet used in core loop)
    public double PreOvipositionDD { get; set; }

    public double PeakOvipositionAdultDD { get; set; }

    /// <summary>
    /// Évènements du modèle issus de la base de données.
    /// </summary>
    public IReadOnlyCollection<PestEventParameter> PestEvents { get; set; } = Array.Empty<PestEventParameter>();

    /// <summary>
    /// Traductions des noms de stades (clé: nom anglais du stade, valeur: dictionnaire culture->traduction).
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> StageTranslations { get; set; } = new Dictionary<string, IReadOnlyDictionary<string, string>>();

    #endregion Public Properties
}

public class PestEventParameter
{
    public int Generation { get; set; } = 1;
    /// <summary>
    /// Clé interne du stade (nom anglais sans traduction) utilisée pour les comparaisons.
    /// </summary>
    public string StageKey { get; set; } = string.Empty;
    public string Stage { get; set; } = string.Empty;
    public double DegreeDays { get; set; }
    /// <summary>English event label (fallback).</summary>
    public string Label { get; set; } = string.Empty;
    /// <summary>English event label.</summary>
    public string? LabelEn { get; set; }
    /// <summary>French event label.</summary>
    public string? LabelFr { get; set; }
    public bool IsBiofix { get; set; }
    public string? Comment { get; set; }
    /// <summary>English comment.</summary>
    public string? CommentEn { get; set; }
    /// <summary>French comment.</summary>
    public string? CommentFr { get; set; }

    /// <summary>
    /// Génère un code de hachage unique basé sur les propriétés du paramètre d'événement.
    /// </summary>
    public override int GetHashCode()
    {
        return HashCode.Combine(Stage, DegreeDays, Label, IsBiofix);
    }

    /// <summary>
    /// Détermine l'égalité entre deux paramètres d'événement.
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
