namespace Ddrp_Dotnet.EF.Model;

/// <summary>
/// Represents the type of calculation engine.
/// </summary>
public enum CalculationEngineKind
{
    /// <summary>No calculation engine specified.</summary>
    Unknown = 0,

    /// <summary>DDRP engine for pests.</summary>
    DdrpPest = 1,

    /// <summary>Climate suitability engine.</summary>
    ClimateSuitability = 8,
}
