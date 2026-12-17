using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Adds the Grapholita molesta DDRP configuration 34 (engine configuration 37, public model 17) and its five stages
/// (stage order rows 144 to 148) where they are missing.
/// <para>
/// The configuration was created in the dev database outside EF migrations, so databases built from the migrations
/// (staging) had engine configuration 37 without any DDRP configuration, and the model could not run. The values are
/// copied unchanged from dev, with the engine default cohort percentage (migration
/// <c>UseDefaultCohortPercentageForGrapholita</c>). The configuration has no pest events.
/// </para>
/// <para>
/// Every statement is guarded: the migration is a no-op where configuration 34 already exists (dev).
/// </para>
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261211100000_AddGrapholitaMolestaConfiguration")]
public sealed class AddGrapholitaMolestaConfiguration : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF NOT EXISTS (SELECT 1 FROM [ddrp].[DDRPConfiguration] WHERE [Id] = 34)
               AND NOT EXISTS (SELECT 1 FROM [ddrp].[DDRPConfiguration] WHERE [EngineConfigurationId] = 37)
               AND EXISTS (SELECT 1 FROM [api].[EngineConfiguration] WHERE [Id] = 37)
            BEGIN
                SET IDENTITY_INSERT [ddrp].[DDRPConfiguration] ON;

                INSERT INTO [ddrp].[DDRPConfiguration]
                    ([Id], [EngineConfigurationId], [DDCalculationType], [OverwinteringStage],
                     [EggDD], [LarvaeDD], [PupaeDD], [AdultDD],
                     [EmergenceDistributionMean], [EmergenceDistributionVar],
                     [EmergenceDistributionLowerBound], [EmergenceDistributionUpperBound], [EmergenceDistributionShape],
                     [LowerDevelopmentThreshold], [StartDate], [CohortPercentage])
                VALUES
                    (34, 37, N'average', N'OverwinteringLarvae',
                     61.710020961805107, 223.11977884658253, 163.80995637866073, 182.92295348464307,
                     148.51, 7708.96,
                     1, 1000, N'lognormal',
                     8.980881668816874, N'01/01', NULL);

                SET IDENTITY_INSERT [ddrp].[DDRPConfiguration] OFF;
            END;
            """);

        migrationBuilder.Sql("""
            IF EXISTS (SELECT 1 FROM [ddrp].[DDRPConfiguration] WHERE [Id] = 34 AND [EngineConfigurationId] = 37)
               AND NOT EXISTS (SELECT 1 FROM [ddrp].[StageOrder] WHERE [DegreeDayConfigurationId] = 34)
               AND NOT EXISTS (SELECT 1 FROM [ddrp].[StageOrder] WHERE [Id] BETWEEN 144 AND 148)
            BEGIN
                SET IDENTITY_INSERT [ddrp].[StageOrder] ON;

                INSERT INTO [ddrp].[StageOrder] ([Id], [DegreeDayConfigurationId], [StageName], [OrderIndex])
                VALUES
                    (144, 34, N'OverwinteringLarvae', 0),
                    (145, 34, N'Pupae', 1),
                    (146, 34, N'Adult', 2),
                    (147, 34, N'Egg', 3),
                    (148, 34, N'Larvae', 4);

                SET IDENTITY_INSERT [ddrp].[StageOrder] OFF;
            END;
            """);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Intentionally empty: the rows predate this migration in dev, where Up is a no-op, so removing them on the way
    /// down would delete a configuration that this migration never created.
    /// </remarks>
    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }
}
