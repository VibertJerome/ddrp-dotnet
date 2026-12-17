using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using DDRP.WebApi.Catalog;
using DDRP.EF.Model;
using DDRP.EF;

namespace DDRP.WebApi.Catalog;

/// <summary>
/// Editable values of a DDRP model version: degree-day parameters, emergence distribution, stage order and pest
/// events. Property names match <see cref="DdrpConfiguration"/>.
/// </summary>
public sealed class DdrpModelVersionValues
{
    /// <summary>Degree-day calculation method: average, triangle or SingleSine.</summary>
    public string DegreeDayCalculation { get; set; } = "average";

    /// <summary>Lower development threshold (°C).</summary>
    public double? LowerDevelopmentThreshold { get; set; }

    /// <summary>Upper development threshold (°C).</summary>
    public double? UpperDevelopmentThreshold { get; set; }

    /// <summary>Photoperiod biofix (hours), or null when the biofix is the start date.</summary>
    public double? PhotoperiodBiofixHours { get; set; }

    /// <summary>Whether the species has an obligate diapause.</summary>
    public bool? ObligateDiapause { get; set; }

    /// <summary>Overwintering stage (<see cref="StageKind"/> name).</summary>
    public string? OverwinteringStage { get; set; }

    /// <summary>Start date, dd/MM.</summary>
    public string StartDate { get; set; } = "01/01";

    /// <summary>Overwintering egg degree-days.</summary>
    public double? OverwinteringEggDD { get; set; }

    /// <summary>Overwintering larvae degree-days.</summary>
    public double? OverwinteringLarvaeDD { get; set; }

    /// <summary>Overwintering pupae degree-days.</summary>
    public double? OverwinteringPupaeDD { get; set; }

    /// <summary>Overwintering adult degree-days.</summary>
    public double? OverwinteringAdultDD { get; set; }

    /// <summary>Egg degree-days.</summary>
    public double? EggDD { get; set; }

    /// <summary>Larvae degree-days.</summary>
    public double? LarvaeDD { get; set; }

    /// <summary>First instar degree-days.</summary>
    public double? LarvaeL1DD { get; set; }

    /// <summary>Second instar degree-days.</summary>
    public double? LarvaeL2DD { get; set; }

    /// <summary>Third instar degree-days.</summary>
    public double? LarvaeL3DD { get; set; }

    /// <summary>Fourth instar degree-days.</summary>
    public double? LarvaeL4DD { get; set; }

    /// <summary>Fifth instar degree-days.</summary>
    public double? LarvaeL5DD { get; set; }

    /// <summary>Pupae degree-days.</summary>
    public double? PupaeDD { get; set; }

    /// <summary>Adult degree-days.</summary>
    public double? AdultDD { get; set; }

    /// <summary>Adult pre-oviposition degree-days.</summary>
    public double? AdultPreOvipositionDD { get; set; }

    /// <summary>Adult oviposition degree-days.</summary>
    public double? AdultOvipositionDD { get; set; }

    /// <summary>Adult post-oviposition degree-days.</summary>
    public double? AdultPostOvipositionDD { get; set; }

    /// <summary>Degree-days of the oviposition peak.</summary>
    public double? AdultOvipositionPeakDD { get; set; }

    /// <summary>Percentage of eggs laid at the oviposition peak.</summary>
    public double? AdultOvipositionPeakPercentage { get; set; }

    /// <summary>Arithmetic mean of emergence (DD).</summary>
    public double? EmergenceDistributionMean { get; set; }

    /// <summary>Variance of emergence (DD²).</summary>
    public double? EmergenceDistributionVar { get; set; }

    /// <summary>Lower bound of emergence (DD).</summary>
    public double? EmergenceDistributionLowerBound { get; set; }

    /// <summary>Upper bound of emergence (DD).</summary>
    public double? EmergenceDistributionUpperBound { get; set; }

    /// <summary>Emergence distribution shape: normal, normal_skewed or lognormal.</summary>
    public string? EmergenceDistributionShape { get; set; }

    /// <summary>Fraction of the population represented by the cohorts, in ]0, 1].</summary>
    public double? CohortPercentage { get; set; }

    /// <summary>Number of generations of phenological event maps.</summary>
    public int? PemNumGens { get; set; }

    /// <summary>Free comments.</summary>
    public string? Comments { get; set; }

    /// <summary>Target semantic version of a draft, or the version of a published configuration.</summary>
    public string? Version { get; set; }

    /// <summary>What changes in this version and why.</summary>
    public string? Changelog { get; set; }

    /// <summary>Development stages in order, starting with the overwintering stage.</summary>
    public List<DdrpModelVersionStage> Stages { get; set; } = [];

    /// <summary>Pest events.</summary>
    public List<DdrpModelVersionEvent> Events { get; set; } = [];
}

/// <summary>One development stage of a version.</summary>
/// <param name="OrderIndex">Position, from 1.</param>
/// <param name="Stage"><see cref="StageKind"/> name.</param>
/// <param name="LabelFr">French label.</param>
/// <param name="LabelEn">English label.</param>
public sealed record DdrpModelVersionStage(int OrderIndex, string Stage, string? LabelFr, string? LabelEn);

/// <summary>One pest event of a version.</summary>
/// <param name="Stage"><see cref="StageKind"/> name.</param>
/// <param name="DegreeDays">Degree-days since the start of the stage.</param>
/// <param name="IsOverwinterEvent">Whether the event belongs to the overwintering generation.</param>
/// <param name="LabelFr">French label.</param>
/// <param name="LabelEn">English label.</param>
/// <param name="CommentsFr">French comments.</param>
/// <param name="CommentsEn">English comments.</param>
public sealed record DdrpModelVersionEvent(
    string Stage,
    double DegreeDays,
    bool IsOverwinterEvent,
    string? LabelFr,
    string? LabelEn,
    string? CommentsFr,
    string? CommentsEn);

/// <summary>A model version with its values and lifecycle data.</summary>
/// <param name="ConfigurationId">Identifier of the DDRP configuration row.</param>
/// <param name="EngineConfigurationId">Owning engine configuration.</param>
/// <param name="LatinName">Latin name of the species.</param>
/// <param name="PublicModelId">Public PMFL model identifier, or null.</param>
/// <param name="TaxonomyId">PMFL taxonomy identifier, or null.</param>
/// <param name="Status">Draft, Published or Retired.</param>
/// <param name="BasedOnConfigurationId">Configuration the draft was copied from, or null.</param>
/// <param name="RunsNow">Whether the simulation routes run this configuration today.</param>
/// <param name="UpdatedOn">UTC instant of the last change through the version routes.</param>
/// <param name="UpdatedBy">Opaque identifier of the author of the last change.</param>
/// <param name="SiblingVersions">Versions already used by the other configurations of the same engine configuration.</param>
/// <param name="Values">Editable values.</param>
public sealed record DdrpModelVersion(
    int ConfigurationId,
    int EngineConfigurationId,
    string LatinName,
    int? PublicModelId,
    int? TaxonomyId,
    string Status,
    int? BasedOnConfigurationId,
    bool RunsNow,
    DateTimeOffset? UpdatedOn,
    string? UpdatedBy,
    IReadOnlyList<string> SiblingVersions,
    DdrpModelVersionValues Values);

/// <summary>Request to copy a configuration into a new draft.</summary>
/// <param name="BasedOnConfigurationId">Configuration to copy.</param>
/// <param name="UpdatedBy">Opaque identifier of the author.</param>
public sealed record DdrpCreateDraftRequest(int BasedOnConfigurationId, string? UpdatedBy);

/// <summary>Request to save the values of a draft.</summary>
/// <param name="Values">New values.</param>
/// <param name="UpdatedBy">Opaque identifier of the author.</param>
public sealed record DdrpSaveDraftRequest(DdrpModelVersionValues Values, string? UpdatedBy);

/// <summary>Request to publish a draft.</summary>
/// <param name="Version">Semantic version, unique within the engine configuration.</param>
/// <param name="Changelog">What changed and why.</param>
/// <param name="UpdatedBy">Opaque identifier of the author.</param>
public sealed record DdrpPublishRequest(string? Version, string? Changelog, string? UpdatedBy);

/// <summary>Error of a version route: a code and the field it refers to.</summary>
/// <param name="Error">Error code, such as <c>invalid</c> or <c>not-draft</c>.</param>
/// <param name="Field">Field or path in error (for example <c>Events[2].DegreeDays</c>), or null.</param>
public sealed record DdrpVersionProblem(string Error, string? Field = null);

/// <summary>
/// Draft versions of DDRP models: copy a configuration into a draft, edit it, delete it, publish it. Published
/// versions are never modified by these routes, so results computed with them stay reproducible; a published draft
/// becomes the configuration the simulation routes run for its engine configuration.
/// </summary>
public static class DdrpModelVersions
{
    /// <summary>Error code of a write on a version that is not a draft.</summary>
    public const string NotDraftError = "not-draft";

    /// <summary>Error code of an invalid value.</summary>
    public const string InvalidError = "invalid";

    /// <summary>Error code of a missing value.</summary>
    public const string RequiredError = "required";

    /// <summary>Error code of a version already used in the same engine configuration.</summary>
    public const string DuplicateVersionError = "duplicate-version";

    /// <summary>Error code of a lower threshold that is not below the upper one.</summary>
    public const string ThresholdOrderError = "threshold-order";

    /// <summary>
    /// Error code of a pest event beyond the duration of its stage, or above 1 on the first stage, where the value
    /// is a fraction of the stage.
    /// </summary>
    public const string EventBeyondStageError = "event-beyond-stage";

    /// <summary>Accepted degree-day calculation methods.</summary>
    public static readonly IReadOnlyList<string> CalculationMethods = ["average", "triangle", "SingleSine"];

    /// <summary>Accepted emergence distribution shapes.</summary>
    public static readonly IReadOnlyList<string> DistributionShapes = ["normal", "normal_skewed", "lognormal"];

    private static readonly Regex SemVer = new(DdrpConfiguration.VersionPattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    private static readonly Regex StartDateFormat = new(DdrpConfiguration.StartDatePattern, RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    /// <summary>Reads the editable values of a configuration.</summary>
    /// <param name="configuration">Configuration with its stages and events loaded.</param>
    /// <returns>The values.</returns>
    public static DdrpModelVersionValues ToValues(DdrpConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return new DdrpModelVersionValues
        {
            DegreeDayCalculation = configuration.DDCalculationType,
            LowerDevelopmentThreshold = configuration.LowerDevelopmentThreshold,
            UpperDevelopmentThreshold = configuration.UpperDevelopmentThreshold,
            PhotoperiodBiofixHours = configuration.PhotoperiodBiofixHours,
            ObligateDiapause = configuration.ObligateDiapause,
            OverwinteringStage = configuration.OverwinteringStage?.ToString(),
            StartDate = configuration.StartDate,
            OverwinteringEggDD = configuration.OverwinteringEggDD,
            OverwinteringLarvaeDD = configuration.OverwinteringLarvaeDD,
            OverwinteringPupaeDD = configuration.OverwinteringPupaeDD,
            OverwinteringAdultDD = configuration.OverwinteringAdultDD,
            EggDD = configuration.EggDD,
            LarvaeDD = configuration.LarvaeDD,
            LarvaeL1DD = configuration.LarvaeL1DD,
            LarvaeL2DD = configuration.LarvaeL2DD,
            LarvaeL3DD = configuration.LarvaeL3DD,
            LarvaeL4DD = configuration.LarvaeL4DD,
            LarvaeL5DD = configuration.LarvaeL5DD,
            PupaeDD = configuration.PupaeDD,
            AdultDD = configuration.AdultDD,
            AdultPreOvipositionDD = configuration.AdultPreOvipositionDD,
            AdultOvipositionDD = configuration.AdultOvipositionDD,
            AdultPostOvipositionDD = configuration.AdultPostOvipositionDD,
            AdultOvipositionPeakDD = configuration.AdultOvipositionPeakDD,
            AdultOvipositionPeakPercentage = configuration.AdultOvipositionPeakPercentage,
            EmergenceDistributionMean = configuration.EmergenceDistributionMean,
            EmergenceDistributionVar = configuration.EmergenceDistributionVar,
            EmergenceDistributionLowerBound = configuration.EmergenceDistributionLowerBound,
            EmergenceDistributionUpperBound = configuration.EmergenceDistributionUpperBound,
            EmergenceDistributionShape = configuration.EmergenceDistributionShape,
            CohortPercentage = configuration.CohortPercentage,
            PemNumGens = configuration.PemNumGens,
            Comments = configuration.Comments,
            Version = configuration.Version,
            Changelog = configuration.Changelog,
            Stages = configuration.StageOrders
                .OrderBy(s => s.OrderIndex)
                .Select(s => new DdrpModelVersionStage(s.OrderIndex, s.StageName.ToString(), s.StageLabelFr, s.StageLabelEn))
                .ToList(),
            Events = configuration.PestEvents
                .OrderBy(e => e.IsOverwinterEvent == true ? 0 : 1)
                .ThenBy(e => e.StageName)
                .ThenBy(e => e.StageEventDD)
                .Select(e => new DdrpModelVersionEvent(
                    e.StageName.ToString(),
                    e.StageEventDD,
                    e.IsOverwinterEvent == true,
                    e.StageEventFr,
                    e.StageEventEn,
                    e.CommentsFr,
                    e.CommentsEn))
                .ToList(),
        };
    }

    /// <summary>
    /// Checks the values of a draft: methods, thresholds, start date, distribution, stage order and events (an event
    /// may not occur after the end of its stage, DDRP pest-event rule).
    /// </summary>
    /// <param name="values">Values to check.</param>
    /// <returns>The first problem found, or null when the values are valid.</returns>
    public static DdrpVersionProblem? Validate(DdrpModelVersionValues values)
    {
        ArgumentNullException.ThrowIfNull(values);

        if (!CalculationMethods.Contains(values.DegreeDayCalculation, StringComparer.OrdinalIgnoreCase))
        {
            return new(InvalidError, nameof(values.DegreeDayCalculation));
        }

        if (values.LowerDevelopmentThreshold is { } ldt && values.UpperDevelopmentThreshold is { } udt && ldt >= udt)
        {
            return new(ThresholdOrderError, nameof(values.UpperDevelopmentThreshold));
        }

        if (string.IsNullOrWhiteSpace(values.StartDate) || !StartDateFormat.IsMatch(values.StartDate))
        {
            return new(InvalidError, nameof(values.StartDate));
        }

        if (values.OverwinteringStage is { } stage && !Enum.TryParse<StageKind>(stage, out _))
        {
            return new(InvalidError, nameof(values.OverwinteringStage));
        }

        if (values.PhotoperiodBiofixHours is { } hours && (hours <= 0 || hours >= 24))
        {
            return new(InvalidError, nameof(values.PhotoperiodBiofixHours));
        }

        if (values.EmergenceDistributionShape is { } shape && !DistributionShapes.Contains(shape))
        {
            return new(InvalidError, nameof(values.EmergenceDistributionShape));
        }

        if (values.CohortPercentage is { } cohort && (cohort <= 0 || cohort > 1))
        {
            return new(InvalidError, nameof(values.CohortPercentage));
        }

        if (values.EmergenceDistributionVar is { } variance && variance < 0)
        {
            return new(InvalidError, nameof(values.EmergenceDistributionVar));
        }

        if (values.EmergenceDistributionLowerBound is { } lower && values.EmergenceDistributionUpperBound is { } upper && lower >= upper)
        {
            return new(InvalidError, nameof(values.EmergenceDistributionUpperBound));
        }

        foreach (var (name, value) in DegreeDays(values))
        {
            if (value is < 0)
            {
                return new(InvalidError, name);
            }
        }

        if (values.Version is { Length: > 0 } version && !SemVer.IsMatch(version.Trim()))
        {
            return new(InvalidError, nameof(values.Version));
        }

        for (var i = 0; i < values.Stages.Count; i++)
        {
            if (!Enum.TryParse<StageKind>(values.Stages[i].Stage, out _))
            {
                return new(InvalidError, $"Stages[{i}].Stage");
            }
        }

        if (values.Stages.Select(s => s.Stage).Distinct().Count() != values.Stages.Count)
        {
            return new(InvalidError, nameof(values.Stages));
        }

        var firstStage = values.Stages.OrderBy(s => s.OrderIndex).Select(s => s.Stage).FirstOrDefault();
        for (var i = 0; i < values.Events.Count; i++)
        {
            var pestEvent = values.Events[i];
            if (!Enum.TryParse<StageKind>(pestEvent.Stage, out var eventStage))
            {
                return new(InvalidError, $"Events[{i}].Stage");
            }

            if (double.IsNaN(pestEvent.DegreeDays) || double.IsInfinity(pestEvent.DegreeDays))
            {
                return new(InvalidError, $"Events[{i}].DegreeDays");
            }

            // A negative value marks an event dated by the photoperiod (biofix), which the engine does not place
            // by degree-days.
            if (pestEvent.DegreeDays < 0)
            {
                continue;
            }

            // On the first stage of the order, the engine reads the value as a fraction of that stage's duration.
            var limit = pestEvent.Stage == firstStage ? 1d : StageDuration(values, eventStage);
            if (limit is { } max && pestEvent.DegreeDays > max)
            {
                return new(EventBeyondStageError, $"Events[{i}].DegreeDays");
            }
        }

        return null;
    }

    /// <summary>Copies values into a configuration, replacing its stages and events.</summary>
    /// <param name="values">Validated values.</param>
    /// <param name="configuration">Draft configuration with its stages and events loaded.</param>
    public static void Apply(DdrpModelVersionValues values, DdrpConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(configuration);

        configuration.DDCalculationType = CalculationMethods.First(m => string.Equals(m, values.DegreeDayCalculation, StringComparison.OrdinalIgnoreCase));
        configuration.LowerDevelopmentThreshold = values.LowerDevelopmentThreshold;
        configuration.UpperDevelopmentThreshold = values.UpperDevelopmentThreshold;
        configuration.PhotoperiodBiofixHours = values.PhotoperiodBiofixHours;
        configuration.ObligateDiapause = values.ObligateDiapause;
        configuration.OverwinteringStage = values.OverwinteringStage is { } stage ? Enum.Parse<StageKind>(stage) : null;
        configuration.StartDate = values.StartDate;
        configuration.OverwinteringEggDD = values.OverwinteringEggDD;
        configuration.OverwinteringLarvaeDD = values.OverwinteringLarvaeDD;
        configuration.OverwinteringPupaeDD = values.OverwinteringPupaeDD;
        configuration.OverwinteringAdultDD = values.OverwinteringAdultDD;
        configuration.EggDD = values.EggDD;
        configuration.LarvaeDD = values.LarvaeDD;
        configuration.LarvaeL1DD = values.LarvaeL1DD;
        configuration.LarvaeL2DD = values.LarvaeL2DD;
        configuration.LarvaeL3DD = values.LarvaeL3DD;
        configuration.LarvaeL4DD = values.LarvaeL4DD;
        configuration.LarvaeL5DD = values.LarvaeL5DD;
        configuration.PupaeDD = values.PupaeDD;
        configuration.AdultDD = values.AdultDD;
        configuration.AdultPreOvipositionDD = values.AdultPreOvipositionDD;
        configuration.AdultOvipositionDD = values.AdultOvipositionDD;
        configuration.AdultPostOvipositionDD = values.AdultPostOvipositionDD;
        configuration.AdultOvipositionPeakDD = values.AdultOvipositionPeakDD;
        configuration.AdultOvipositionPeakPercentage = values.AdultOvipositionPeakPercentage;
        configuration.EmergenceDistributionMean = values.EmergenceDistributionMean;
        configuration.EmergenceDistributionVar = values.EmergenceDistributionVar;
        configuration.EmergenceDistributionLowerBound = values.EmergenceDistributionLowerBound;
        configuration.EmergenceDistributionUpperBound = values.EmergenceDistributionUpperBound;
        configuration.EmergenceDistributionShape = string.IsNullOrWhiteSpace(values.EmergenceDistributionShape) ? null : values.EmergenceDistributionShape;
        configuration.CohortPercentage = values.CohortPercentage;
        configuration.PemNumGens = values.PemNumGens;
        configuration.Comments = string.IsNullOrWhiteSpace(values.Comments) ? null : values.Comments.Trim();
        configuration.Version = string.IsNullOrWhiteSpace(values.Version) ? null : values.Version.Trim();
        configuration.Changelog = string.IsNullOrWhiteSpace(values.Changelog) ? null : values.Changelog.Trim();

        configuration.StageOrders.Clear();
        foreach (var (versionStage, index) in values.Stages.Select((s, i) => (s, i)))
        {
            configuration.StageOrders.Add(new StageOrder
            {
                OrderIndex = index + 1,
                StageName = Enum.Parse<StageKind>(versionStage.Stage),
                StageLabelFr = versionStage.LabelFr,
                StageLabelEn = versionStage.LabelEn,
            });
        }

        configuration.PestEvents.Clear();
        foreach (var pestEvent in values.Events)
        {
            configuration.PestEvents.Add(new PestEvent
            {
                StageName = Enum.Parse<StageKind>(pestEvent.Stage),
                StageEventDD = pestEvent.DegreeDays,
                IsOverwinterEvent = pestEvent.IsOverwinterEvent,
                StageEventFr = pestEvent.LabelFr,
                StageEventEn = pestEvent.LabelEn,
                CommentsFr = pestEvent.CommentsFr,
                CommentsEn = pestEvent.CommentsEn,
            });
        }
    }

    /// <summary>Creates a draft copy of a configuration, its stages and events included.</summary>
    /// <param name="source">Configuration with its stages and events loaded.</param>
    /// <param name="updatedBy">Opaque identifier of the author.</param>
    /// <param name="now">Current UTC instant.</param>
    /// <returns>The new, unsaved draft.</returns>
    public static DdrpConfiguration CopyAsDraft(DdrpConfiguration source, string? updatedBy, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(source);
        var draft = new DdrpConfiguration
        {
            EngineConfigurationId = source.EngineConfigurationId,
            Status = DdrpConfigurationStatus.Draft,
            BasedOnConfigurationId = source.Id,
            UpdatedBy = Truncate(updatedBy, 100),
            UpdatedOn = now,
        };
        var values = ToValues(source);
        values.Version = null;
        values.Changelog = null;
        Apply(values, draft);
        return draft;
    }

    /// <summary>Checks a publication: draft status, semantic version unique in the engine configuration, changelog.</summary>
    /// <param name="draft">Configuration to publish.</param>
    /// <param name="siblingVersions">Versions of the other configurations of the same engine configuration.</param>
    /// <param name="request">Publication request.</param>
    /// <returns>The first problem found, or null.</returns>
    public static DdrpVersionProblem? ValidatePublication(DdrpConfiguration draft, IEnumerable<string?> siblingVersions, DdrpPublishRequest request)
    {
        ArgumentNullException.ThrowIfNull(draft);
        ArgumentNullException.ThrowIfNull(request);
        if (draft.Status != DdrpConfigurationStatus.Draft)
        {
            return new(NotDraftError);
        }

        var version = request.Version?.Trim();
        if (string.IsNullOrEmpty(version))
        {
            return new(RequiredError, nameof(request.Version));
        }

        if (!SemVer.IsMatch(version))
        {
            return new(InvalidError, nameof(request.Version));
        }

        if (siblingVersions.Any(v => string.Equals(v?.Trim(), version, StringComparison.OrdinalIgnoreCase)))
        {
            return new(DuplicateVersionError, nameof(request.Version));
        }

        if (string.IsNullOrWhiteSpace(request.Changelog))
        {
            return new(RequiredError, nameof(request.Changelog));
        }

        return draft.StageOrders.Count == 0 ? new(RequiredError, "Stages") : null;
    }

    /// <summary>
    /// Returns the <see cref="DdrpConfiguration.Order"/> that makes a newly published version run before every other
    /// configuration of its engine configuration.
    /// </summary>
    /// <param name="siblingOrders">Orders of the other configurations.</param>
    /// <returns>The order to give the published version.</returns>
    public static int FirstOrder(IEnumerable<int?> siblingOrders)
        => Math.Min(siblingOrders.OfType<int>().DefaultIfEmpty(1).Min(), 1) - 1;

    /// <summary>Maps <c>/model-versions</c> routes on the given group.</summary>
    /// <param name="api">The <c>/api</c> route group.</param>
    /// <returns>The same group.</returns>
    public static RouteGroupBuilder MapModelVersionEndpoints(this RouteGroupBuilder api)
    {
        ArgumentNullException.ThrowIfNull(api);
        var versions = api.MapGroup("/model-versions").WithTags("Model versions");

        versions.MapGet("/{configurationId:int}", async (int configurationId, IDbContextFactory<DdrpContext> dbFactory, CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
                var version = await LoadVersionAsync(db, configurationId, cancellationToken).ConfigureAwait(false);
                return version is null ? Results.NotFound() : Results.Ok(version);
            })
            .WithName("GetModelVersion")
            .WithSummary("Gets a model version with its editable values")
            .Produces<DdrpModelVersion>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        versions.MapPost("/", async (DdrpCreateDraftRequest request, IDbContextFactory<DdrpContext> dbFactory, CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
                var source = await db.DdrpConfigurations
                    .Include(c => c.StageOrders)
                    .Include(c => c.PestEvents)
                    .AsSplitQuery()
                    .FirstOrDefaultAsync(c => c.Id == request.BasedOnConfigurationId, cancellationToken)
                    .ConfigureAwait(false);
                if (source is null)
                {
                    return Results.NotFound();
                }

                var draft = CopyAsDraft(source, request.UpdatedBy, DateTime.UtcNow);
                db.DdrpConfigurations.Add(draft);
                await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return Results.Ok(await LoadVersionAsync(db, draft.Id, cancellationToken).ConfigureAwait(false));
            })
            .WithName("CreateModelDraft")
            .WithSummary("Copies a configuration into a new draft")
            .WithDescription("The draft keeps the parameters, stages and events of the source, has no version yet and never runs until it is published.")
            .Produces<DdrpModelVersion>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        versions.MapPut("/{configurationId:int}", async (int configurationId, DdrpSaveDraftRequest request, IDbContextFactory<DdrpContext> dbFactory, CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
                var draft = await db.DdrpConfigurations
                    .Include(c => c.StageOrders)
                    .Include(c => c.PestEvents)
                    .AsSplitQuery()
                    .FirstOrDefaultAsync(c => c.Id == configurationId, cancellationToken)
                    .ConfigureAwait(false);
                if (draft is null)
                {
                    return Results.NotFound();
                }

                if (draft.Status != DdrpConfigurationStatus.Draft)
                {
                    return Results.Conflict(new DdrpVersionProblem(NotDraftError));
                }

                if (Validate(request.Values) is { } problem)
                {
                    return Results.BadRequest(problem);
                }

                Apply(request.Values, draft);
                draft.UpdatedOn = DateTime.UtcNow;
                draft.UpdatedBy = Truncate(request.UpdatedBy, 100);
                await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return Results.Ok(await LoadVersionAsync(db, draft.Id, cancellationToken).ConfigureAwait(false));
            })
            .WithName("SaveModelDraft")
            .WithSummary("Saves the values of a draft")
            .WithDescription("Refused with 409 not-draft for a published or retired version; 400 with the field in error for invalid values.")
            .Produces<DdrpModelVersion>(StatusCodes.Status200OK)
            .Produces<DdrpVersionProblem>(StatusCodes.Status400BadRequest)
            .Produces<DdrpVersionProblem>(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status404NotFound);

        versions.MapDelete("/{configurationId:int}", async (int configurationId, IDbContextFactory<DdrpContext> dbFactory, CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
                var draft = await db.DdrpConfigurations.FirstOrDefaultAsync(c => c.Id == configurationId, cancellationToken).ConfigureAwait(false);
                if (draft is null)
                {
                    return Results.NotFound();
                }

                if (draft.Status != DdrpConfigurationStatus.Draft)
                {
                    return Results.Conflict(new DdrpVersionProblem(NotDraftError));
                }

                db.DdrpConfigurations.Remove(draft);
                await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return Results.NoContent();
            })
            .WithName("DeleteModelDraft")
            .WithSummary("Deletes a draft")
            .WithDescription("Only drafts can be deleted; published versions are kept for traceability.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<DdrpVersionProblem>(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status404NotFound);

        versions.MapPost("/{configurationId:int}/publish", async (int configurationId, DdrpPublishRequest request, IDbContextFactory<DdrpContext> dbFactory, CancellationToken cancellationToken) =>
            {
                await using var db = await dbFactory.CreateDbContextAsync(cancellationToken).ConfigureAwait(false);
                var draft = await db.DdrpConfigurations
                    .Include(c => c.StageOrders)
                    .FirstOrDefaultAsync(c => c.Id == configurationId, cancellationToken)
                    .ConfigureAwait(false);
                if (draft is null)
                {
                    return Results.NotFound();
                }

                var siblings = await db.DdrpConfigurations
                    .Where(c => c.EngineConfigurationId == draft.EngineConfigurationId && c.Id != draft.Id)
                    .Select(c => new { c.Version, c.Order })
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);
                if (ValidatePublication(draft, siblings.Select(s => s.Version), request) is { } problem)
                {
                    return problem.Error == NotDraftError ? Results.Conflict(problem) : Results.BadRequest(problem);
                }

                if (Validate(ToValues(draft)) is { } invalid)
                {
                    return Results.BadRequest(invalid);
                }

                draft.Version = request.Version!.Trim();
                draft.Changelog = request.Changelog!.Trim();
                draft.Status = DdrpConfigurationStatus.Published;
                draft.Order = FirstOrder(siblings.Select(s => s.Order));
                draft.UpdatedOn = DateTime.UtcNow;
                draft.UpdatedBy = Truncate(request.UpdatedBy, 100);
                await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return Results.Ok(await LoadVersionAsync(db, draft.Id, cancellationToken).ConfigureAwait(false));
            })
            .WithName("PublishModelDraft")
            .WithSummary("Publishes a draft")
            .WithDescription("Gives the draft its semantic version and changelog, freezes it and makes it the configuration the simulation routes run for its engine configuration. Earlier versions are kept unchanged.")
            .Produces<DdrpModelVersion>(StatusCodes.Status200OK)
            .Produces<DdrpVersionProblem>(StatusCodes.Status400BadRequest)
            .Produces<DdrpVersionProblem>(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status404NotFound);

        return api;
    }

    /// <summary>
    /// Returns the duration in degree-days of a stage, used to check that an event happens within its stage, or
    /// null when the stage has no duration in the values.
    /// </summary>
    /// <param name="values">Version values.</param>
    /// <param name="stage">Stage.</param>
    /// <returns>The stage duration, or null.</returns>
    public static double? StageDuration(DdrpModelVersionValues values, StageKind stage)
    {
        ArgumentNullException.ThrowIfNull(values);
        return stage switch
        {
            StageKind.OverwinteringEgg => values.OverwinteringEggDD,
            StageKind.OverwinteringLarvae => values.OverwinteringLarvaeDD,
            StageKind.OverwinteringPupae => values.OverwinteringPupaeDD,
            StageKind.OverwinteringAdult => values.OverwinteringAdultDD,
            StageKind.Egg => values.EggDD,
            StageKind.Larvae => values.LarvaeDD,
            StageKind.Pupae => values.PupaeDD,
            StageKind.Adult => values.AdultDD,
            _ => null,
        };
    }

    private static IEnumerable<(string Name, double? Value)> DegreeDays(DdrpModelVersionValues values) =>
    [
        (nameof(values.OverwinteringEggDD), values.OverwinteringEggDD),
        (nameof(values.OverwinteringLarvaeDD), values.OverwinteringLarvaeDD),
        (nameof(values.OverwinteringPupaeDD), values.OverwinteringPupaeDD),
        (nameof(values.OverwinteringAdultDD), values.OverwinteringAdultDD),
        (nameof(values.EggDD), values.EggDD),
        (nameof(values.LarvaeDD), values.LarvaeDD),
        (nameof(values.LarvaeL1DD), values.LarvaeL1DD),
        (nameof(values.LarvaeL2DD), values.LarvaeL2DD),
        (nameof(values.LarvaeL3DD), values.LarvaeL3DD),
        (nameof(values.LarvaeL4DD), values.LarvaeL4DD),
        (nameof(values.LarvaeL5DD), values.LarvaeL5DD),
        (nameof(values.PupaeDD), values.PupaeDD),
        (nameof(values.AdultDD), values.AdultDD),
        (nameof(values.AdultPreOvipositionDD), values.AdultPreOvipositionDD),
        (nameof(values.AdultOvipositionDD), values.AdultOvipositionDD),
        (nameof(values.AdultPostOvipositionDD), values.AdultPostOvipositionDD),
        (nameof(values.AdultOvipositionPeakDD), values.AdultOvipositionPeakDD),
        (nameof(values.EmergenceDistributionMean), values.EmergenceDistributionMean),
    ];

    private static async Task<DdrpModelVersion?> LoadVersionAsync(DdrpContext db, int configurationId, CancellationToken cancellationToken)
    {
        var engine = await db.EngineConfigurations
            .AsNoTracking()
            .Include(e => e.DdrpConfigurations)
                .ThenInclude(c => c.StageOrders)
            .Include(e => e.DdrpConfigurations)
                .ThenInclude(c => c.PestEvents)
            .AsSplitQuery()
            .FirstOrDefaultAsync(e => e.DdrpConfigurations.Any(c => c.Id == configurationId), cancellationToken)
            .ConfigureAwait(false);
        var configuration = engine?.DdrpConfigurations.FirstOrDefault(c => c.Id == configurationId);
        if (engine is null || configuration is null)
        {
            return null;
        }

        return new DdrpModelVersion(
            configuration.Id,
            engine.Id,
            engine.LatinName.Trim(),
            engine.ModelId is { } modelId && PublicModelId.IsExposed(modelId) ? modelId : null,
            engine.TaxonomyId,
            configuration.Status,
            configuration.BasedOnConfigurationId,
            DdrpConfiguration.SelectForRun(engine.DdrpConfigurations)?.Id == configuration.Id,
            configuration.UpdatedOn is { } on ? new DateTimeOffset(DateTime.SpecifyKind(on, DateTimeKind.Utc)) : null,
            configuration.UpdatedBy,
            engine.DdrpConfigurations
                .Where(c => c.Id != configuration.Id && !string.IsNullOrWhiteSpace(c.Version))
                .Select(c => c.Version!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(v => v, StringComparer.OrdinalIgnoreCase)
                .ToList(),
            ToValues(configuration));
    }

    private static string? Truncate(string? value, int maxLength)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim().Length <= maxLength ? value.Trim() : value.Trim()[..maxLength];
}
