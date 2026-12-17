using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Gives the stages of Aphis spiraecola (DDRP configuration 20, public model 31) the display labels used for aphids,
/// as for Dysaphis plantaginea (<c>20261207153000_SetDysaphisStageLabels</c>). Only the labels change; the stage keys
/// stay <c>OverwinteringAdult</c>, <c>Larvae</c> and <c>Adult</c>.
/// <list type="bullet">
/// <item><c>OverwinteringAdult</c> (107.5 DD) holds the population that overwinters on citrus as parthenogenetic
/// females and their nymphs, up to the first new adults in spring: "Femelles hivernantes" / "Overwintering
/// females".</item>
/// <item><c>Larvae</c> (107.5 DD) holds the four nymphal instars: "Larves" / "Nymphs" (French aphid literature calls
/// them larvae, English literature nymphs).</item>
/// <item><c>Adult</c> (64 DD) holds the parthenogenetic females that give birth to live nymphs: "Femelles vivipares" /
/// "Viviparous females".</item>
/// </list>
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261207162000_SetAphisSpiraecolaStageLabels")]
public sealed class SetAphisSpiraecolaStageLabels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF (SELECT COUNT(*) FROM [ddrp].[StageOrder]
                WHERE [DegreeDayConfigurationId] = 20
                  AND (([Id] = 95 AND [StageName] = N'OverwinteringAdult' AND [OrderIndex] = 0)
                    OR ([Id] = 96 AND [StageName] = N'Larvae' AND [OrderIndex] = 1)
                    OR ([Id] = 97 AND [StageName] = N'Adult' AND [OrderIndex] = 2))) <> 3
                THROW 51114, 'Aphis spiraecola stage order changed; review it before relabeling its stages.', 1;

            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = N'Femelles hivernantes', [StageLabelEn] = N'Overwintering females'
            WHERE [Id] = 95 AND [DegreeDayConfigurationId] = 20;

            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = N'Larves', [StageLabelEn] = N'Nymphs'
            WHERE [Id] = 96 AND [DegreeDayConfigurationId] = 20;

            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = N'Femelles vivipares', [StageLabelEn] = N'Viviparous females'
            WHERE [Id] = 97 AND [DegreeDayConfigurationId] = 20;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = NULL, [StageLabelEn] = NULL
            WHERE [Id] IN (95, 96, 97) AND [DegreeDayConfigurationId] = 20;
            """);
    }
}
