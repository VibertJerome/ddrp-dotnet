// Ignore Spelling: perc Longhorned Anoplophora glabripennis Motschulsky Agrilus planipennis leafminer Thaumatotibia leucotreta Parametres Accum Dotnet
using Ddrp_Dotnet.Engine.Output.Code;

namespace Ddrp_Dotnet.Engine;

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
/// Série chronologique nommée pour la sérialisation.
/// </summary>
/// <param name="Name">Nom de l'objet exposé pour la sérialisation.</param>
/// <param name="Series">Série chronologique à sérialiser.</param>
public readonly record struct NamedChronologicalSeries(string Name, IEnumerable<IChronological> Series);
