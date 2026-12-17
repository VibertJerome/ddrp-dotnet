using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Gives the stages of Dysaphis plantaginea (DDRP configuration 19, public model 27) the display labels used for
/// aphids. Only the labels change; the stage keys stay <c>OverwinteringEgg</c>, <c>Larvae</c> and <c>Adult</c>.
/// <list type="bullet">
/// <item><c>OverwinteringEgg</c> (143 DD) holds the sexual eggs laid in autumn on apple: "Œufs d'hiver" /
/// "Overwintering eggs".</item>
/// <item><c>Larvae</c> (126.1 DD) holds the four nymphal instars: "Larves" / "Nymphs" (French aphid literature calls
/// them larvae, English literature nymphs).</item>
/// <item><c>Adult</c> (429.4 DD) holds the parthenogenetic females that give birth to live nymphs, the fundatrices in
/// generation 0 and the wingless or winged virginoparae afterwards: "Femelles vivipares" / "Viviparous females".</item>
/// </list>
/// A label applies to every generation: the morphs of one stage (fundatrix, fundatrigenia, winged migrant) are told
/// apart by the generation number, and the autumn sexual morphs are not modelled.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261207153000_SetDysaphisStageLabels")]
public sealed class SetDysaphisStageLabels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF (SELECT COUNT(*) FROM [ddrp].[StageOrder]
                WHERE [DegreeDayConfigurationId] = 19
                  AND (([Id] = 91 AND [StageName] = N'OverwinteringEgg' AND [OrderIndex] = 0)
                    OR ([Id] = 93 AND [StageName] = N'Larvae' AND [OrderIndex] = 1)
                    OR ([Id] = 94 AND [StageName] = N'Adult' AND [OrderIndex] = 2))) <> 3
                THROW 51190, 'Dysaphis stage order changed; review it before relabeling its stages.', 1;

            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = N'Œufs d''hiver', [StageLabelEn] = N'Overwintering eggs'
            WHERE [Id] = 91 AND [DegreeDayConfigurationId] = 19;

            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = N'Larves', [StageLabelEn] = N'Nymphs'
            WHERE [Id] = 93 AND [DegreeDayConfigurationId] = 19;

            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = N'Femelles vivipares', [StageLabelEn] = N'Viviparous females'
            WHERE [Id] = 94 AND [DegreeDayConfigurationId] = 19;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = NULL, [StageLabelEn] = NULL
            WHERE [Id] IN (91, 93, 94) AND [DegreeDayConfigurationId] = 19;
            """);
    }
}
