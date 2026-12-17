using DDRP.EF.Model;

namespace DDRP.EF.Model;

/// <summary>
/// Lifecycle statuses of a <see cref="DdrpConfiguration"/> version.
/// </summary>
public static class DdrpConfigurationStatus
{
    /// <summary>Editable version under construction; never run by the simulation routes.</summary>
    public const string Draft = "Draft";

    /// <summary>Read-only version that the simulation routes may run.</summary>
    public const string Published = "Published";

    /// <summary>Version kept for traceability only; never run.</summary>
    public const string Retired = "Retired";
}
