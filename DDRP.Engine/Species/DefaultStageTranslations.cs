using DDRP.Engine.Species;

namespace DDRP.Engine.Species;

/// <summary>
/// Provides default French and English translations for the standard DDRP biological stage names.
/// </summary>
public static class DefaultStageTranslations
{
    /// <summary>
    /// Maps each stage name (English key) to a dictionary of culture → translated label.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Translations =
        new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            [Stages.OverwinteringEgg]    = new Dictionary<string, string> { ["en"] = "Overwintering egg",    ["fr"] = "Œuf hivernant" },
            [Stages.OverwinteringLarvae] = new Dictionary<string, string> { ["en"] = "Overwintering larvae", ["fr"] = "Larve hivernante" },
            [Stages.OverwinteringPupae]  = new Dictionary<string, string> { ["en"] = "Overwintering pupae",  ["fr"] = "Nymphe hivernante" },
            [Stages.OverwinteringAdult]  = new Dictionary<string, string> { ["en"] = "Overwintering adult",  ["fr"] = "Adulte hivernant" },
            [Stages.Egg]                 = new Dictionary<string, string> { ["en"] = "Egg",                  ["fr"] = "Œuf" },
            [Stages.Larvae]              = new Dictionary<string, string> { ["en"] = "Larvae",               ["fr"] = "Larve" },
            [Stages.Pupae]               = new Dictionary<string, string> { ["en"] = "Pupae",                ["fr"] = "Nymphe" },
            [Stages.Adult]               = new Dictionary<string, string> { ["en"] = "Adult",                ["fr"] = "Adulte" },
        };

    /// <summary>
    /// Returns the default translations with species-specific labels applied. A blank label keeps the default for its
    /// culture; without any label, the shared default dictionary is returned unchanged.
    /// </summary>
    /// <param name="labels">Stage key with its optional French and English display labels.</param>
    public static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> WithOverrides(
        IEnumerable<(string StageKey, string? Fr, string? En)> labels)
    {
        Dictionary<string, IReadOnlyDictionary<string, string>>? result = null;
        foreach (var (stageKey, fr, en) in labels)
        {
            if (string.IsNullOrWhiteSpace(fr) && string.IsNullOrWhiteSpace(en))
                continue;

            result ??= new Dictionary<string, IReadOnlyDictionary<string, string>>(Translations, StringComparer.OrdinalIgnoreCase);
            var stage = result.TryGetValue(stageKey, out var defaults)
                ? new Dictionary<string, string>(defaults)
                : new Dictionary<string, string>();
            if (!string.IsNullOrWhiteSpace(fr)) stage["fr"] = fr.Trim();
            if (!string.IsNullOrWhiteSpace(en)) stage["en"] = en.Trim();
            result[stageKey] = stage;
        }

        return result ?? Translations;
    }
}
