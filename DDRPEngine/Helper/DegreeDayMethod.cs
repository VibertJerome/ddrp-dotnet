namespace Ddrp_Dotnet.Engine.Helper;

/// <summary>
/// Specifies the method used for degree-day calculation.
/// </summary>
public enum DegreeDayMethod
{
    /// <summary>
    /// Uses the average temperature method.
    /// </summary>
    Average,

    /// <summary>
    /// Uses the triangle method.
    /// </summary>
    Triangle,

    /// <summary>
    /// Uses the single sine method.
    /// </summary>
    SingleSine
}