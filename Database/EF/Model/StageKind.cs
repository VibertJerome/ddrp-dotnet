namespace Ddrp_Dotnet.EF.Model;

/// <summary>
/// Represents the biological stages used by DDRP models.
/// </summary>
public enum StageKind
{
    /// <summary>Overwintering egg stage.</summary>
    OverwinteringEgg = 0,

    /// <summary>Overwintering larvae stage.</summary>
    OverwinteringLarvae = 1,

    /// <summary>Overwintering pupae stage.</summary>
    OverwinteringPupae = 2,

    /// <summary>Overwintering adult stage.</summary>
    OverwinteringAdult = 3,

    /// <summary>Adult stage.</summary>
    Adult = 4,

    /// <summary>Egg stage.</summary>
    Egg = 5,

    /// <summary>Larvae stage.</summary>
    Larvae = 6,

    /// <summary>Pupae stage.</summary>
    Pupae = 7,
}
