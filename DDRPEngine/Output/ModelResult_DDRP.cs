using Ddrp_Dotnet.Engine.Output.Code;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.Json.Serialization;

namespace Ddrp_Dotnet.Engine.Output;

/// <summary>
/// DDRP model results for a location.
/// </summary>
public class ModelResult_DDRP 
{
    public int? IdResults { get; set; }

    public string Version { get; set; } = string.Empty;


    public IEnumerable<Link> Links { get; set; } = [];

    [DisplayName("synthese")]
    public IDictionary<string, string?> Synthese { get; set; } = new Dictionary<string, string?>();

    /// <summary>
    /// Daily chronological results.
    /// </summary>
    [JsonIgnore]
    [DisplayName("ResultatsChronologiques")]
    public IEnumerable<ChronologicalResult> ResultatsChronologiques { get; set; } = [];

    /// <summary>
    /// Results localized by GeoHash for maps.
    /// </summary>
    [JsonIgnore]
    [DisplayName("LocalizedResults")]
    public IDictionary<string, IEnumerable<IChronological>> GeolocalizedResults { get; set; }

    /// <summary>
    /// Syntheses by location indexed by GeoHash.
    /// </summary>
    public IDictionary<string, IDictionary<string, string?>> Syntheses { get; set; } = new Dictionary<string, IDictionary<string, string?>>();

    /// <summary>
    /// Returns available chronological results.
    /// </summary>
    public IEnumerable<NamedChronologicalSeries> GetChronologicalResults()
    {
        if (ResultatsChronologiques is not null)
        {
            yield return new NamedChronologicalSeries(nameof(ResultatsChronologiques), ResultatsChronologiques);
        }
    }
}