namespace Ddrp_Dotnet.Engine.Code;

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
}
