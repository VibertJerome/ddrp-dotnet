using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Gives two stages of Hoplocampa flava (DDRP configuration 29, public model 35) display labels that match what they
/// hold since the recalibration of the spring emergence (<c>20261203121000_RecalibrateHoplocampaPestEvents</c>). Only the
/// labels change; the stage keys stay <c>OverwinteringLarvae</c> and <c>Pupae</c>.
/// <list type="bullet">
/// <item><c>OverwinteringLarvae</c> (200 DD) holds the diapausing larva in its cocoon in the soil and its pupation, up
/// to the emergence of the adult: "Larve hivernante et nymphose" / "Overwintering larva and pupation".</item>
/// <item><c>Pupae</c> lasts 0 DD (one day): it is the day the adults leave the soil, not a pupal stage:
/// "Émergence des adultes" / "Adult emergence".</item>
/// </list>
/// The adult, egg and larval stages keep the engine default labels.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261207160000_SetHoplocampaStageLabels")]
public sealed class SetHoplocampaStageLabels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF (SELECT COUNT(*) FROM [ddrp].[StageOrder]
                WHERE [DegreeDayConfigurationId] = 29
                  AND (([Id] = 129 AND [StageName] = N'OverwinteringLarvae' AND [OrderIndex] = 0)
                    OR ([Id] = 131 AND [StageName] = N'Pupae' AND [OrderIndex] = 1))) <> 2
                THROW 51295, 'Hoplocampa stage order changed; review it before relabeling its stages.', 1;

            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = N'Larve hivernante et nymphose', [StageLabelEn] = N'Overwintering larva and pupation'
            WHERE [Id] = 129 AND [DegreeDayConfigurationId] = 29;

            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = N'Émergence des adultes', [StageLabelEn] = N'Adult emergence'
            WHERE [Id] = 131 AND [DegreeDayConfigurationId] = 29;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = NULL, [StageLabelEn] = NULL
            WHERE [Id] IN (129, 131) AND [DegreeDayConfigurationId] = 29;
            """);
    }
}
