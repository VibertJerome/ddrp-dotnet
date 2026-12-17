using DDRP.WebApi.Catalog;
using DDRP.EF.Model;

namespace DDRP.UnitTests.WebApi.Catalog;

/// <summary>
/// Draft versions never run, are copied with their stages and events, are validated before saving and get a unique
/// semantic version and a changelog when published.
/// </summary>
public sealed class DdrpModelVersionsTests
{
    /// <summary>A draft or retired version is never selected to run, even with a lower Order.</summary>
    [Test]
    public async Task SelectForRun_DraftWithLowerOrder_IsSkipped()
    {
        // Arrange
        var published = Configuration(24);
        var draft = Configuration(40);
        draft.Status = DdrpConfigurationStatus.Draft;
        draft.Order = -5;
        var retired = Configuration(10);
        retired.Status = DdrpConfigurationStatus.Retired;

        // Act
        var selected = DdrpConfiguration.SelectForRun([draft, retired, published]);
        var none = DdrpConfiguration.SelectForRun([draft]);

        // Assert
        await Assert.That(selected!.Id).IsEqualTo(24);
        await Assert.That(none).IsNull();
    }

    /// <summary>The catalog ranks drafts after published versions and reports their status.</summary>
    [Test]
    public async Task BuildSummaries_Draft_RankedLastWithStatus()
    {
        // Arrange
        var engine = new EngineConfiguration { Id = 62, LatinName = "Halyomorpha halys", ModelId = 33 };
        var draft = Configuration(40);
        draft.Status = DdrpConfigurationStatus.Draft;
        draft.Order = -1;
        engine.DdrpConfigurations.Add(draft);
        engine.DdrpConfigurations.Add(Configuration(25));

        // Act
        var summaries = DdrpModelCatalog.BuildSummaries([engine]);

        // Assert
        await Assert.That(summaries[0].ConfigurationId).IsEqualTo(25);
        await Assert.That(summaries[0].Status).IsEqualTo(DdrpConfigurationStatus.Published);
        await Assert.That(summaries[1].ConfigurationId).IsEqualTo(40);
        await Assert.That(summaries[1].Status).IsEqualTo(DdrpConfigurationStatus.Draft);
    }

    /// <summary>A draft copy keeps parameters, stages and events, drops version and changelog and remembers its source.</summary>
    [Test]
    public async Task CopyAsDraft_PublishedVersion_CopiesStagesAndEvents()
    {
        // Arrange
        var source = Configuration(25);
        source.Version = "0.5.0";
        source.Changelog = "Initial";
        var now = new DateTime(2026, 12, 12, 10, 0, 0, DateTimeKind.Utc);

        // Act
        var draft = DdrpModelVersions.CopyAsDraft(source, "pmfl-user:7", now);

        // Assert
        await Assert.That(draft.Status).IsEqualTo(DdrpConfigurationStatus.Draft);
        await Assert.That(draft.BasedOnConfigurationId).IsEqualTo(25);
        await Assert.That(draft.Version).IsNull();
        await Assert.That(draft.Changelog).IsNull();
        await Assert.That(draft.EggDD).IsEqualTo(100);
        await Assert.That(draft.StageOrders.Select(s => s.StageName)).IsEquivalentTo([StageKind.OverwinteringAdult, StageKind.Egg, StageKind.Adult]);
        await Assert.That(draft.PestEvents.Single().StageEventDD).IsEqualTo(50);
        await Assert.That(draft.UpdatedBy).IsEqualTo("pmfl-user:7");
        await Assert.That(draft.UpdatedOn).IsEqualTo(now);
        await Assert.That(source.StageOrders.Count).IsEqualTo(3);
    }

    /// <summary>Invalid values name the field in error.</summary>
    [Test]
    [Arguments("method", "DegreeDayCalculation")]
    [Arguments("thresholds", "UpperDevelopmentThreshold")]
    [Arguments("startDate", "StartDate")]
    [Arguments("cohort", "CohortPercentage")]
    [Arguments("shape", "EmergenceDistributionShape")]
    [Arguments("stage", "Stages[1].Stage")]
    [Arguments("eventBeyondStage", "Events[0].DegreeDays")]
    [Arguments("version", "Version")]
    public async Task Validate_InvalidValue_NamesField(string change, string field)
    {
        // Arrange
        var values = DdrpModelVersions.ToValues(Configuration(25));
        switch (change)
        {
            case "method": values.DegreeDayCalculation = "magic"; break;
            case "thresholds": values.UpperDevelopmentThreshold = 5; break;
            case "startDate": values.StartDate = "31/13"; break;
            case "cohort": values.CohortPercentage = 1.5; break;
            case "shape": values.EmergenceDistributionShape = "uniform"; break;
            case "stage": values.Stages[1] = values.Stages[1] with { Stage = "Imago" }; break;
            case "eventBeyondStage": values.Events[0] = values.Events[0] with { DegreeDays = 150 }; break;
            case "version": values.Version = "v1"; break;
        }

        // Act
        var problem = DdrpModelVersions.Validate(values);

        // Assert
        await Assert.That(DdrpModelVersions.Validate(DdrpModelVersions.ToValues(Configuration(25)))).IsNull();
        await Assert.That(problem!.Field).IsEqualTo(field);
    }

    /// <summary>
    /// Event values follow the engine: a negative value is a photoperiod event, a value on the first stage is a
    /// fraction of that stage, any other value is degree-days within the stage.
    /// </summary>
    [Test]
    [Arguments("OverwinteringAdult", -1d, true)]
    [Arguments("OverwinteringAdult", 0.8, true)]
    [Arguments("OverwinteringAdult", 1.5, false)]
    [Arguments("Egg", 100d, true)]
    [Arguments("Egg", 101d, false)]
    public async Task Validate_EventValue_FollowsEngineMeaning(string stage, double value, bool accepted)
    {
        // Arrange
        var values = DdrpModelVersions.ToValues(Configuration(25));
        values.Events[0] = values.Events[0] with { Stage = stage, DegreeDays = value };

        // Act
        var problem = DdrpModelVersions.Validate(values);

        // Assert
        await Assert.That(problem is null).IsEqualTo(accepted);
    }

    /// <summary>Applying values replaces stages (renumbered from 1) and events.</summary>
    [Test]
    public async Task Apply_Values_ReplacesStagesAndEvents()
    {
        // Arrange
        var draft = Configuration(40);
        var values = DdrpModelVersions.ToValues(draft);
        values.Stages.RemoveAt(1);
        values.Events.Clear();
        values.EggDD = 120;
        values.DegreeDayCalculation = "singlesine";

        // Act
        DdrpModelVersions.Apply(values, draft);

        // Assert
        await Assert.That(draft.EggDD).IsEqualTo(120);
        await Assert.That(draft.DDCalculationType).IsEqualTo("SingleSine");
        await Assert.That(draft.StageOrders.Select(s => s.OrderIndex)).IsEquivalentTo([1, 2]);
        await Assert.That(draft.PestEvents).IsEmpty();
    }

    /// <summary>Publication needs a draft, a new semantic version and a changelog.</summary>
    [Test]
    public async Task ValidatePublication_Rules_AreEnforced()
    {
        // Arrange
        var draft = Configuration(40);
        draft.Status = DdrpConfigurationStatus.Draft;
        string?[] siblings = ["0.5.0", null];

        // Act and assert
        await Assert.That(DdrpModelVersions.ValidatePublication(draft, siblings, new("0.6.0", "New egg DD", null))).IsNull();
        await Assert.That(DdrpModelVersions.ValidatePublication(draft, siblings, new("0.5.0", "x", null))!.Error).IsEqualTo(DdrpModelVersions.DuplicateVersionError);
        await Assert.That(DdrpModelVersions.ValidatePublication(draft, siblings, new("0.6", "x", null))!.Error).IsEqualTo(DdrpModelVersions.InvalidError);
        await Assert.That(DdrpModelVersions.ValidatePublication(draft, siblings, new("0.6.0", " ", null))!.Field).IsEqualTo("Changelog");
        await Assert.That(DdrpModelVersions.ValidatePublication(Configuration(25), siblings, new("0.6.0", "x", null))!.Error).IsEqualTo(DdrpModelVersions.NotDraftError);
    }

    /// <summary>A published version gets an Order lower than every sibling, so it runs first.</summary>
    [Test]
    [Arguments(new int[0], 0)]
    [Arguments(new[] { 3 }, 0)]
    [Arguments(new[] { 0, 2 }, -1)]
    [Arguments(new[] { -4 }, -5)]
    public async Task FirstOrder_SiblingOrders_ReturnsLowerOrder(int[] orders, int expected)
    {
        // Act
        var order = DdrpModelVersions.FirstOrder(orders.Select(o => (int?)o).Append(null));

        // Assert
        await Assert.That(order).IsEqualTo(expected);
    }

    private static DdrpConfiguration Configuration(int id)
    {
        var configuration = new DdrpConfiguration
        {
            Id = id,
            EngineConfigurationId = 62,
            DDCalculationType = "triangle",
            LowerDevelopmentThreshold = 12,
            UpperDevelopmentThreshold = 33,
            OverwinteringStage = StageKind.OverwinteringAdult,
            StartDate = "01/01",
            OverwinteringAdultDD = 200,
            EggDD = 100,
            AdultDD = 300,
            EmergenceDistributionShape = "normal",
            CohortPercentage = 0.99,
        };
        configuration.StageOrders.Add(new StageOrder { OrderIndex = 1, StageName = StageKind.OverwinteringAdult });
        configuration.StageOrders.Add(new StageOrder { OrderIndex = 2, StageName = StageKind.Egg });
        configuration.StageOrders.Add(new StageOrder { OrderIndex = 3, StageName = StageKind.Adult });
        configuration.PestEvents.Add(new PestEvent { StageName = StageKind.Egg, StageEventDD = 50, StageEventFr = "Éclosion" });
        return configuration;
    }
}
