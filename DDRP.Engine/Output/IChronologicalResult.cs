using DDRP.Engine.Output;

namespace DDRP.Engine.Output;

/// <summary>
/// Contract for a basic chronological result.
/// </summary>
public interface IChronological
{
    /// <summary>
    /// Date of the chronological element.
    /// </summary>
    DateTimeOffset Date { get; }
}


/// <summary>
/// Named time series for serialization.
/// </summary>
/// <param name="Name">Name of the object exposed for serialization.</param>
/// <param name="Series">Time series to serialize.</param>
public readonly record struct NamedChronologicalSeries(string Name, IEnumerable<IChronological> Series);
