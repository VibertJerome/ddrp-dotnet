using DDRP.WebApi.Catalog;
using DDRP.EF.Model;

namespace DDRP.UnitTests.WebApi.Catalog;

/// <summary>
/// The model catalog lists one entry per DDRP configuration, ranks variants in the order the simulation routes use
/// and builds a model card without a database.
/// </summary>
public sealed class DdrpModelCatalogTests
{
    /// <summary>Variants are ranked by Order, then Id; rank 0 is the configuration that runs.</summary>
    [Test]
    public async Task BuildSummaries_Variants_RankedAsTheSimulationRoutes()
    {
        // Arrange
        var engine = CreateEngine(34, "Chamaepsila rosae", "Mouche de la carotte", modelId: 14, taxonomyId: 830);
        engine.DdrpConfigurations.Add(CreateConfiguration(33, engine.Id, "0.5.0-alpha", StageKind.OverwinteringLarvae));
        engine.DdrpConfigurations.Add(CreateConfiguration(24, engine.Id, "0.5.0-alpha", StageKind.OverwinteringPupae));

        // Act
        var summaries = DdrpModelCatalog.BuildSummaries([engine]);

        // Assert
        await Assert.That(summaries.Count).IsEqualTo(2);
        await Assert.That(summaries[0].ConfigurationId).IsEqualTo(24);
        await Assert.That(summaries[0].VariantRank).IsEqualTo(0);
        await Assert.That(summaries[0].VariantCount).IsEqualTo(2);
        await Assert.That(summaries[0].OverwinteringStage).IsEqualTo("OverwinteringPupae");
        await Assert.That(summaries[1].ConfigurationId).IsEqualTo(33);
        await Assert.That(summaries[1].VariantRank).IsEqualTo(1);
        await Assert.That(summaries[0].PublicModelId).IsEqualTo(14);
        await Assert.That(summaries[0].TaxonomyId).IsEqualTo(830);
    }

    /// <summary>An explicit Order wins over the identifier.</summary>
    [Test]
    public async Task BuildSummaries_ExplicitOrder_WinsOverId()
    {
        // Arrange
        var engine = CreateEngine(61, "Forficula auricularia", "Forficule commune", modelId: 32, taxonomyId: 1070);
        engine.DdrpConfigurations.Add(CreateConfiguration(22, engine.Id, "0.5.0-alpha", StageKind.OverwinteringAdult));
        var second = CreateConfiguration(23, engine.Id, "0.5.0-alpha", StageKind.OverwinteringAdult);
        second.Order = 1;
        engine.DdrpConfigurations.Add(second);

        // Act
        var summaries = DdrpModelCatalog.BuildSummaries([engine]);

        // Assert
        await Assert.That(summaries[0].ConfigurationId).IsEqualTo(23);
    }

    /// <summary>Unassigned public identifiers and blank versions are reported as null.</summary>
    [Test]
    public async Task BuildSummaries_UnassignedModelAndBlankVersion_AreNull()
    {
        // Arrange
        var engine = CreateEngine(45, "Agrilus planipennis ", "Agrile du frêne", modelId: PublicModelId.Unassigned, taxonomyId: 1047);
        engine.DdrpConfigurations.Add(CreateConfiguration(4, engine.Id, "  ", StageKind.OverwinteringLarvae));

        // Act
        var summary = DdrpModelCatalog.BuildSummaries([engine]).Single();

        // Assert
        await Assert.That(summary.PublicModelId).IsNull();
        await Assert.That(summary.Version).IsNull();
        await Assert.That(summary.LatinName).IsEqualTo("Agrilus planipennis");
    }

    /// <summary>Free text matches names ignoring case and accents; the other criteria narrow the list.</summary>
    [Test]
    [Arguments("frene", 1)]
    [Arguments("HALYOMORPHA", 1)]
    [Arguments("0.5.0", 1)]
    [Arguments("", 2)]
    [Arguments("absent", 0)]
    public async Task Filter_FreeText_MatchesNamesAndVersion(string query, int expected)
    {
        // Arrange
        var summaries = CreateTwoModels();

        // Act
        var result = DdrpModelCatalog.Filter(summaries, query, null, null, null);

        // Assert
        await Assert.That(result.Count).IsEqualTo(expected);
    }

    /// <summary>Taxonomy, public model and overwintering stage filters are exact.</summary>
    [Test]
    public async Task Filter_Criteria_AreExact()
    {
        // Arrange
        var summaries = CreateTwoModels();

        // Act
        var byTaxonomy = DdrpModelCatalog.Filter(summaries, null, 503, null, null);
        var byModel = DdrpModelCatalog.Filter(summaries, null, null, 33, null);
        var byStage = DdrpModelCatalog.Filter(summaries, null, null, null, "overwinteringlarvae");

        // Assert
        await Assert.That(byTaxonomy.Single().LatinName).IsEqualTo("Halyomorpha halys");
        await Assert.That(byModel.Single().ConfigurationId).IsEqualTo(25);
        await Assert.That(byStage.Single().LatinName).IsEqualTo("Agrilus planipennis");
    }

    /// <summary>The card lists set parameters, ordered stages and events, the climate configuration and the variants.</summary>
    [Test]
    public async Task BuildCard_Configuration_ReturnsParametersStagesEventsAndVariants()
    {
        // Arrange
        var engine = CreateEngine(34, "Chamaepsila rosae", "Mouche de la carotte", modelId: 14, taxonomyId: 830);
        var pupae = CreateConfiguration(24, engine.Id, "0.5.0-alpha", StageKind.OverwinteringPupae);
        pupae.EggDD = 102;
        pupae.PemNumGens = 3;
        pupae.StageOrders.Add(new StageOrder { Id = 2, DegreeDayConfigurationId = 24, StageName = StageKind.Egg, OrderIndex = 1 });
        pupae.StageOrders.Add(new StageOrder { Id = 1, DegreeDayConfigurationId = 24, StageName = StageKind.OverwinteringPupae, OrderIndex = 0 });
        pupae.PestEvents.Add(new PestEvent { Id = 5, DegreeDayConfigurationId = 24, StageName = StageKind.Adult, StageEventDD = 50 });
        pupae.PestEvents.Add(new PestEvent { Id = 6, DegreeDayConfigurationId = 24, StageName = StageKind.OverwinteringPupae, StageEventDD = 300, IsOverwinterEvent = true });
        engine.DdrpConfigurations.Add(pupae);
        engine.DdrpConfigurations.Add(CreateConfiguration(33, engine.Id, "0.5.0-alpha", StageKind.OverwinteringLarvae));
        engine.ClimateSuitabilityConfigurations.Add(new ClimateSuitabilityConfiguration { Id = 9, EngineConfigurationId = engine.Id, Version = " 1.0.0 ", ColdStressThreshold = -5 });

        // Act
        var card = DdrpModelCatalog.BuildCard(engine, 24);

        // Assert
        await Assert.That(card).IsNotNull();
        await Assert.That(card!.Model.ConfigurationId).IsEqualTo(24);
        await Assert.That(card.Parameters.Select(p => p.Name).ToList())
            .IsEquivalentTo(["LowerDevelopmentThreshold", "UpperDevelopmentThreshold", "EggDD", "PemNumGens"]);
        await Assert.That(card.Stages.Select(s => s.Stage).ToList()).IsEquivalentTo(["OverwinteringPupae", "Egg"]);
        await Assert.That(card.Stages[0].Stage).IsEqualTo("OverwinteringPupae");
        await Assert.That(card.Events[0].IsOverwinterEvent).IsTrue();
        await Assert.That(card.ClimateSuitability!.Version).IsEqualTo("1.0.0");
        await Assert.That(card.Variants.Single().ConfigurationId).IsEqualTo(33);
    }

    /// <summary>A configuration that does not belong to the engine configuration gives no card.</summary>
    [Test]
    public async Task BuildCard_UnknownConfiguration_ReturnsNull()
    {
        // Arrange
        var engine = CreateEngine(62, "Halyomorpha halys", "Punaise diabolique", modelId: 33, taxonomyId: 503);
        engine.DdrpConfigurations.Add(CreateConfiguration(25, engine.Id, "0.5.0-alpha", StageKind.OverwinteringAdult));

        // Act
        var card = DdrpModelCatalog.BuildCard(engine, 999);

        // Assert
        await Assert.That(card).IsNull();
    }

    private static List<DdrpModelSummary> CreateTwoModels()
    {
        var halys = CreateEngine(62, "Halyomorpha halys", "Punaise diabolique", modelId: 33, taxonomyId: 503);
        halys.DdrpConfigurations.Add(CreateConfiguration(25, halys.Id, "0.5.0-alpha", StageKind.OverwinteringAdult));
        var agrilus = CreateEngine(45, "Agrilus planipennis", "Agrile du frêne", modelId: PublicModelId.Unassigned, taxonomyId: 1047);
        agrilus.DdrpConfigurations.Add(CreateConfiguration(4, agrilus.Id, "1.0.0", StageKind.OverwinteringLarvae));
        return [.. DdrpModelCatalog.BuildSummaries([halys, agrilus])];
    }

    private static EngineConfiguration CreateEngine(int id, string latinName, string frenchName, int modelId, int taxonomyId)
        => new()
        {
            Id = id,
            LatinName = latinName,
            FrenchName = frenchName,
            ModelId = modelId,
            TaxonomyId = taxonomyId,
        };

    private static DdrpConfiguration CreateConfiguration(int id, int engineId, string? version, StageKind overwinteringStage)
        => new()
        {
            Id = id,
            EngineConfigurationId = engineId,
            DDCalculationType = "simple",
            Version = version,
            OverwinteringStage = overwinteringStage,
            LowerDevelopmentThreshold = 10,
            UpperDevelopmentThreshold = 30,
        };
}
