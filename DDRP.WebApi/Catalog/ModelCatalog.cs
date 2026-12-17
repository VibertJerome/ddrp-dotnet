using System.Globalization;
using Microsoft.EntityFrameworkCore;
using DDRP.WebApi.Catalog;
using DDRP.EF.Model;
using DDRP.EF;

namespace DDRP.WebApi.Catalog;

/// <summary>
/// Summary of one DDRP configuration row, the unit that carries a model version.
/// </summary>
/// <param name="ConfigurationId">Identifier of the DDRP configuration row.</param>
/// <param name="EngineConfigurationId">Identifier of the engine configuration (species entry) that owns the row.</param>
/// <param name="PublicModelId">Public PMFL model identifier, or null when the configuration is not exposed.</param>
/// <param name="TaxonomyId">PMFL taxonomy identifier of the species, if known.</param>
/// <param name="LatinName">Latin name of the species.</param>
/// <param name="FrenchName">French common name.</param>
/// <param name="EnglishName">English common name.</param>
/// <param name="Version">Semantic version of the configuration, or null when it has none.</param>
/// <param name="OverwinteringStage">Overwintering stage (DDRP stage name), if set.</param>
/// <param name="DegreeDayCalculation">Degree-day calculation method.</param>
/// <param name="LowerDevelopmentThreshold">Lower development threshold (°C).</param>
/// <param name="UpperDevelopmentThreshold">Upper development threshold (°C).</param>
/// <param name="Comments">Free comments of the configuration.</param>
/// <param name="VariantRank">
/// Rank among the configurations of the same engine configuration, in the order the simulation routes use
/// (published first, by <c>Order</c> then <c>Id</c>; drafts and retired versions last); 0 is the configuration that
/// runs when it is published.
/// </param>
/// <param name="VariantCount">Number of configurations of the same engine configuration.</param>
/// <param name="Status">Lifecycle status: Draft, Published or Retired (see <see cref="DdrpConfigurationStatus"/>).</param>
public sealed record DdrpModelSummary(
    int ConfigurationId,
    int EngineConfigurationId,
    int? PublicModelId,
    int? TaxonomyId,
    string LatinName,
    string? FrenchName,
    string? EnglishName,
    string? Version,
    string? OverwinteringStage,
    string DegreeDayCalculation,
    double? LowerDevelopmentThreshold,
    double? UpperDevelopmentThreshold,
    string? Comments,
    int VariantRank,
    int VariantCount,
    string Status = DdrpConfigurationStatus.Published);

/// <summary>
/// One named numeric parameter of a DDRP configuration.
/// </summary>
/// <param name="Name">Parameter name, as in the DDRP configuration (for example <c>EggDD</c>).</param>
/// <param name="Value">Parameter value.</param>
public sealed record DdrpModelParameter(string Name, double Value);

/// <summary>
/// One stage of the development order of a DDRP configuration.
/// </summary>
/// <param name="OrderIndex">Position of the stage.</param>
/// <param name="Stage">DDRP stage name.</param>
/// <param name="LabelFr">French label.</param>
/// <param name="LabelEn">English label.</param>
public sealed record DdrpModelStage(int OrderIndex, string Stage, string? LabelFr, string? LabelEn);

/// <summary>
/// One dated pest event of a DDRP configuration.
/// </summary>
/// <param name="Stage">DDRP stage name the event belongs to.</param>
/// <param name="DegreeDays">Degree days into the stage at which the event occurs.</param>
/// <param name="IsOverwinterEvent">Whether the event belongs to the overwintering generation.</param>
/// <param name="LabelFr">French label.</param>
/// <param name="LabelEn">English label.</param>
/// <param name="CommentsFr">French comments.</param>
/// <param name="CommentsEn">English comments.</param>
public sealed record DdrpModelEvent(
    string Stage,
    double DegreeDays,
    bool IsOverwinterEvent,
    string? LabelFr,
    string? LabelEn,
    string? CommentsFr,
    string? CommentsEn);

/// <summary>
/// Climate-suitability configuration used with a DDRP configuration.
/// </summary>
/// <param name="Id">Identifier of the climate-suitability configuration.</param>
/// <param name="Version">Semantic version, or null when it has none.</param>
/// <param name="ColdStressThreshold">Cold stress threshold (°C).</param>
/// <param name="ColdStressUnitsMax1">First cold stress units limit.</param>
/// <param name="ColdStressUnitsMax2">Second cold stress units limit.</param>
/// <param name="HeatStressThreshold">Heat stress threshold (°C).</param>
/// <param name="HeatStressUnitsMax1">First heat stress units limit.</param>
/// <param name="HeatStressUnitsMax2">Second heat stress units limit.</param>
public sealed record DdrpClimateSuitabilitySummary(
    int Id,
    string? Version,
    double ColdStressThreshold,
    double ColdStressUnitsMax1,
    double ColdStressUnitsMax2,
    double HeatStressThreshold,
    double HeatStressUnitsMax1,
    double HeatStressUnitsMax2);

/// <summary>
/// Model card of one DDRP configuration: summary, parameters, stages, events, climate suitability and variants.
/// </summary>
/// <param name="Model">Summary of the configuration.</param>
/// <param name="Parameters">Numeric parameters that have a value.</param>
/// <param name="Stages">Development stages in order.</param>
/// <param name="Events">Pest events in degree-day order.</param>
/// <param name="ClimateSuitability">Climate-suitability configuration used by the simulation routes, if any.</param>
/// <param name="Variants">Other configurations of the same engine configuration.</param>
public sealed record DdrpModelCard(
    DdrpModelSummary Model,
    IReadOnlyList<DdrpModelParameter> Parameters,
    IReadOnlyList<DdrpModelStage> Stages,
    IReadOnlyList<DdrpModelEvent> Events,
    DdrpClimateSuitabilitySummary? ClimateSuitability,
    IReadOnlyList<DdrpModelSummary> Variants);

/// <summary>
/// Read-only catalog of DDRP models: search and model card. Pure functions build the responses from loaded
/// entities; <see cref="MapModelCatalogEndpoints"/> exposes them.
/// </summary>
public static class DdrpModelCatalog
{
    /// <summary>
    /// Builds one summary per DDRP configuration of the given engine configurations.
    /// </summary>
    /// <param name="engineConfigurations">Engine configurations with their DDRP configurations loaded.</param>
    /// <returns>Summaries ordered by Latin name, then variant rank.</returns>
    public static IReadOnlyList<DdrpModelSummary> BuildSummaries(IEnumerable<EngineConfiguration> engineConfigurations)
    {
        ArgumentNullException.ThrowIfNull(engineConfigurations);

        return engineConfigurations
            .SelectMany(engine =>
            {
                var ordered = OrderAsRun(engine.DdrpConfigurations).ToList();
                return ordered.Select((configuration, rank) => ToSummary(engine, configuration, rank, ordered.Count));
            })
            .OrderBy(s => s.LatinName.Trim(), StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.EngineConfigurationId)
            .ThenBy(s => s.VariantRank)
            .ToList();
    }

    /// <summary>
    /// Filters summaries by free text and optional criteria.
    /// </summary>
    /// <param name="summaries">Summaries to filter.</param>
    /// <param name="query">
    /// Free text matched, ignoring case and accents, against the Latin, French and English names and the version.
    /// </param>
    /// <param name="taxonomyId">PMFL taxonomy identifier.</param>
    /// <param name="publicModelId">Public PMFL model identifier.</param>
    /// <param name="overwinteringStage">DDRP overwintering stage name, ignoring case.</param>
    /// <returns>Matching summaries, in their original order.</returns>
    public static IReadOnlyList<DdrpModelSummary> Filter(
        IEnumerable<DdrpModelSummary> summaries,
        string? query,
        int? taxonomyId,
        int? publicModelId,
        string? overwinteringStage)
    {
        ArgumentNullException.ThrowIfNull(summaries);

        var text = query?.Trim();
        return summaries
            .Where(s => taxonomyId is null || s.TaxonomyId == taxonomyId)
            .Where(s => publicModelId is null || s.PublicModelId == publicModelId)
            .Where(s => string.IsNullOrWhiteSpace(overwinteringStage)
                || string.Equals(s.OverwinteringStage, overwinteringStage.Trim(), StringComparison.OrdinalIgnoreCase))
            .Where(s => string.IsNullOrEmpty(text)
                || Contains(s.LatinName, text)
                || Contains(s.FrenchName, text)
                || Contains(s.EnglishName, text)
                || Contains(s.Version, text))
            .ToList();
    }

    /// <summary>
    /// Builds the model card of one DDRP configuration.
    /// </summary>
    /// <param name="engineConfiguration">
    /// Owning engine configuration with its DDRP configurations (stages and events included) and climate-suitability
    /// configurations loaded.
    /// </param>
    /// <param name="configurationId">Identifier of the DDRP configuration.</param>
    /// <returns>The card, or null when the engine configuration has no such DDRP configuration.</returns>
    public static DdrpModelCard? BuildCard(EngineConfiguration engineConfiguration, int configurationId)
    {
        ArgumentNullException.ThrowIfNull(engineConfiguration);

        var ordered = OrderAsRun(engineConfiguration.DdrpConfigurations).ToList();
        var rank = ordered.FindIndex(c => c.Id == configurationId);
        if (rank < 0)
        {
            return null;
        }

        var configuration = ordered[rank];
        var summaries = ordered.Select((c, i) => ToSummary(engineConfiguration, c, i, ordered.Count)).ToList();
        var climate = engineConfiguration.ClimateSuitabilityConfigurations
            .OrderBy(c => c.Order ?? int.MaxValue)
            .ThenBy(c => c.Id)
            .FirstOrDefault();

        return new DdrpModelCard(
            summaries[rank],
            GetParameters(configuration),
            configuration.StageOrders
                .OrderBy(s => s.OrderIndex)
                .Select(s => new DdrpModelStage(s.OrderIndex, s.StageName.ToString(), s.StageLabelFr, s.StageLabelEn))
                .ToList(),
            configuration.PestEvents
                .OrderBy(e => e.IsOverwinterEvent == true ? 0 : 1)
                .ThenBy(e => e.StageName)
                .ThenBy(e => e.StageEventDD)
                .Select(e => new DdrpModelEvent(
                    e.StageName.ToString(),
                    e.StageEventDD,
                    e.IsOverwinterEvent == true,
                    e.StageEventFr,
                    e.StageEventEn,
                    e.CommentsFr,
                    e.CommentsEn))
                .ToList(),
            climate is null
                ? null
                : new DdrpClimateSuitabilitySummary(
                    climate.Id,
                    NormalizeVersion(climate.Version),
                    climate.ColdStressThreshold,
                    climate.ColdStressUnitsMax1,
                    climate.ColdStressUnitsMax2,
                    climate.HeatStressThreshold,
                    climate.HeatStressUnitsMax1,
                    climate.HeatStressUnitsMax2),
            summaries.Where(s => s.ConfigurationId != configurationId).ToList());
    }

    /// <summary>
    /// Lists the numeric parameters of a configuration that have a value, in a stable order.
    /// </summary>
    /// <param name="configuration">DDRP configuration.</param>
    /// <returns>Named parameters.</returns>
    public static IReadOnlyList<DdrpModelParameter> GetParameters(DdrpConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        (string Name, double? Value)[] values =
        [
            (nameof(DdrpConfiguration.LowerDevelopmentThreshold), configuration.LowerDevelopmentThreshold),
            (nameof(DdrpConfiguration.UpperDevelopmentThreshold), configuration.UpperDevelopmentThreshold),
            (nameof(DdrpConfiguration.OverwinteringEggDD), configuration.OverwinteringEggDD),
            (nameof(DdrpConfiguration.OverwinteringLarvaeDD), configuration.OverwinteringLarvaeDD),
            (nameof(DdrpConfiguration.OverwinteringPupaeDD), configuration.OverwinteringPupaeDD),
            (nameof(DdrpConfiguration.OverwinteringAdultDD), configuration.OverwinteringAdultDD),
            (nameof(DdrpConfiguration.EggDD), configuration.EggDD),
            (nameof(DdrpConfiguration.LarvaeDD), configuration.LarvaeDD),
            (nameof(DdrpConfiguration.LarvaeL1DD), configuration.LarvaeL1DD),
            (nameof(DdrpConfiguration.LarvaeL2DD), configuration.LarvaeL2DD),
            (nameof(DdrpConfiguration.LarvaeL3DD), configuration.LarvaeL3DD),
            (nameof(DdrpConfiguration.LarvaeL4DD), configuration.LarvaeL4DD),
            (nameof(DdrpConfiguration.LarvaeL5DD), configuration.LarvaeL5DD),
            (nameof(DdrpConfiguration.PupaeDD), configuration.PupaeDD),
            (nameof(DdrpConfiguration.AdultDD), configuration.AdultDD),
            (nameof(DdrpConfiguration.AdultPreOvipositionDD), configuration.AdultPreOvipositionDD),
            (nameof(DdrpConfiguration.AdultOvipositionDD), configuration.AdultOvipositionDD),
            (nameof(DdrpConfiguration.AdultPostOvipositionDD), configuration.AdultPostOvipositionDD),
            (nameof(DdrpConfiguration.AdultOvipositionPeakDD), configuration.AdultOvipositionPeakDD),
            (nameof(DdrpConfiguration.AdultOvipositionPeakPercentage), configuration.AdultOvipositionPeakPercentage),
            (nameof(DdrpConfiguration.PhotoperiodBiofixHours), configuration.PhotoperiodBiofixHours),
            (nameof(DdrpConfiguration.EmergenceDistributionMean), configuration.EmergenceDistributionMean),
            (nameof(DdrpConfiguration.EmergenceDistributionVar), configuration.EmergenceDistributionVar),
            (nameof(DdrpConfiguration.EmergenceDistributionLowerBound), configuration.EmergenceDistributionLowerBound),
            (nameof(DdrpConfiguration.EmergenceDistributionUpperBound), configuration.EmergenceDistributionUpperBound),
            (nameof(DdrpConfiguration.CohortPercentage), configuration.CohortPercentage),
            (nameof(DdrpConfiguration.PemNumGens), configuration.PemNumGens),
        ];

        return values
            .Where(v => v.Value is not null)
            .Select(v => new DdrpModelParameter(v.Name, v.Value!.Value))
            .ToList();
    }

    /// <summary>
    /// Maps <c>GET /models</c> (search) and <c>GET /models/{configurationId}</c> (model card) on the given group.
    /// </summary>
    /// <param name="api">The <c>/api</c> route group.</param>
    /// <returns>The same group.</returns>
    public static RouteGroupBuilder MapModelCatalogEndpoints(this RouteGroupBuilder api)
    {
        ArgumentNullException.ThrowIfNull(api);

        var models = api.MapGroup("/models").WithTags("Models");

        models.MapGet("/", async (
                string? q,
                int? taxonomyId,
                int? publicModelId,
                string? overwinteringStage,
                bool? includeDrafts,
                IDbContextFactory<DdrpContext> dbFactory,
                CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
                var engines = await db.EngineConfigurations
                    .AsNoTracking()
                    .Include(e => e.DdrpConfigurations)
                    .Where(e => e.DdrpConfigurations.Any())
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);

                var summaries = Filter(BuildSummaries(engines), q, taxonomyId, publicModelId, overwinteringStage);
                return Results.Ok(includeDrafts == true
                    ? summaries
                    : summaries.Where(s => s.Status != DdrpConfigurationStatus.Draft).ToList());
            })
            .WithName("SearchModels")
            .WithSummary("Searches DDRP models")
            .WithDescription("Lists DDRP configurations, one per model version, filtered by name, taxonomy, public model or overwintering stage. Drafts are listed only with includeDrafts=true.")
            .Produces<IReadOnlyList<DdrpModelSummary>>(StatusCodes.Status200OK);

        models.MapGet("/{configurationId:int}", async (
                int configurationId,
                IDbContextFactory<DdrpContext> dbFactory,
                CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
                var engine = await db.EngineConfigurations
                    .AsNoTracking()
                    .Include(e => e.DdrpConfigurations)
                        .ThenInclude(c => c.StageOrders)
                    .Include(e => e.DdrpConfigurations)
                        .ThenInclude(c => c.PestEvents)
                    .Include(e => e.ClimateSuitabilityConfigurations)
                    .AsSplitQuery()
                    .FirstOrDefaultAsync(e => e.DdrpConfigurations.Any(c => c.Id == configurationId), cancellationToken)
                    .ConfigureAwait(false);

                var card = engine is null ? null : BuildCard(engine, configurationId);
                return card is null
                    ? Results.NotFound($"DDRP configuration {configurationId} was not found.")
                    : Results.Ok(card);
            })
            .WithName("GetModel")
            .WithSummary("Gets a DDRP model card")
            .WithDescription("Returns the parameters, stages, events, climate suitability and variants of one DDRP configuration.")
            .Produces<DdrpModelCard>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        return api;
    }

    private static IEnumerable<DdrpConfiguration> OrderAsRun(IEnumerable<DdrpConfiguration> configurations)
        => DdrpConfiguration.OrderForRun(configurations);

    private static DdrpModelSummary ToSummary(EngineConfiguration engine, DdrpConfiguration configuration, int rank, int count)
        => new(
            configuration.Id,
            engine.Id,
            engine.ModelId is { } modelId && PublicModelId.IsExposed(modelId) ? modelId : null,
            engine.TaxonomyId,
            engine.LatinName.Trim(),
            engine.FrenchName,
            engine.EnglishName,
            NormalizeVersion(configuration.Version),
            configuration.OverwinteringStage?.ToString(),
            configuration.DDCalculationType,
            configuration.LowerDevelopmentThreshold,
            configuration.UpperDevelopmentThreshold,
            configuration.Comments,
            rank,
            count,
            configuration.Status);

    private static string? NormalizeVersion(string? version)
        => string.IsNullOrWhiteSpace(version) ? null : version.Trim();

    private static bool Contains(string? source, string value)
        => source is not null
            && CultureInfo.InvariantCulture.CompareInfo.IndexOf(
                source,
                value,
                CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
