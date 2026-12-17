using DDRP.Engine.Simulation;
using DDRP.EF.Model;

namespace DDRP.UnitTests.Engine.Simulation;

/// <summary>Verifies that simulation outputs identify the configuration and version that produced them.</summary>
public sealed class DDRPOutputVersionTests
{
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task RunSimulation_WithVersionedConfiguration_ReturnsExecutedConfigurationAndVersion(bool distribution)
    {
        // Arrange
        var config = Configuration(distribution);
        config.Id = 42;
        config.Version = "1.2.3-alpha";

        // Act
        var result = DDRPModelService.RunSimulation(Input(10), new EngineConfiguration(), config);

        // Assert
        await Assert.That(result.DdrpConfigurationId).IsEqualTo(42);
        await Assert.That(result.ModelVersion).IsEqualTo("1.2.3-alpha");
        await Assert.That(result.ClimateSuitabilityConfigurationId).IsNull();
        await Assert.That(result.ClimateSuitabilityVersion).IsNull();
    }

    [Test]
    public async Task RunSimulationWithCohorts_WithVersionedConfiguration_ReturnsExecutedConfigurationAndVersion()
    {
        // Arrange
        var config = Configuration();
        config.Id = 7;
        config.Version = "0.5.0";

        // Act
        var result = DDRPModelService.RunSimulationWithCohorts(Input(10), new EngineConfiguration(), config);

        // Assert
        await Assert.That(result.DdrpConfigurationId).IsEqualTo(7);
        await Assert.That(result.ModelVersion).IsEqualTo("0.5.0");
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("   ")]
    public async Task RunSimulation_WithoutVersion_ReturnsNullVersionAndConfigurationId(string? version)
    {
        // Arrange
        var config = Configuration();
        config.Id = 3;
        config.Version = version;

        // Act
        var result = DDRPModelService.RunSimulation(Input(3), new EngineConfiguration(), config);

        // Assert
        await Assert.That(result.DdrpConfigurationId).IsEqualTo(3);
        await Assert.That(result.ModelVersion).IsNull();
    }

    [Test]
    public async Task WithConfigurationVersion_WithClimateSuitability_ReturnsBothConfigurations()
    {
        // Arrange
        var output = new DdrpSimulationOutput(1, 44, 4, "fr-FR", [], [], [], []);
        var config = new DdrpConfiguration { Id = 11, Version = " 2.0.0 " };
        var climate = new ClimateSuitabilityConfiguration { Id = 12, Version = "1.0.0" };

        // Act
        var result = DDRPModelService.WithConfigurationVersion(output, config, climate);

        // Assert
        await Assert.That(result.DdrpConfigurationId).IsEqualTo(11);
        await Assert.That(result.ModelVersion).IsEqualTo("2.0.0");
        await Assert.That(result.ClimateSuitabilityConfigurationId).IsEqualTo(12);
        await Assert.That(result.ClimateSuitabilityVersion).IsEqualTo("1.0.0");
    }

    private static DdrpSimulationInput Input(int days, float temperature = 10)
        => new(1, 44, 4, "fr-FR", Enumerable.Range(0, days).Select(day => new DdrpWeatherDayInput(
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddDays(day),
            temperature, temperature, temperature)).ToList());

    private static DdrpConfiguration Configuration(bool distribution = true) => new()
    {
        DDCalculationType = "average", LowerDevelopmentThreshold = 0, UpperDevelopmentThreshold = 40,
        OverwinteringStage = StageKind.OverwinteringAdult, OverwinteringAdultDD = 25,
        EggDD = 100, LarvaeDD = 100, PupaeDD = 100, AdultDD = 100,
        EmergenceDistributionMean = distribution ? 25 : null,
        EmergenceDistributionVar = distribution ? 200 : null,
        EmergenceDistributionLowerBound = distribution ? 1 : null,
        EmergenceDistributionUpperBound = distribution ? 60 : null,
        EmergenceDistributionShape = distribution ? "normal" : null,
        StageOrders = new[] { StageKind.OverwinteringAdult, StageKind.Egg, StageKind.Larvae, StageKind.Pupae, StageKind.Adult }
            .Select((stage, index) => new StageOrder { StageName = stage, OrderIndex = index }).ToList()
    };
}
