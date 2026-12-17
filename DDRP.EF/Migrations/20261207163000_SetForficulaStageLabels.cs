using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Gives two stages of Forficula auricularia (DDRP configurations 22 and 23, public model 32) display labels that
/// match what they hold. Only the labels change; the stage keys stay <c>Larvae</c> and <c>Pupae</c>.
/// <list type="bullet">
/// <item><c>Larvae</c> (689 DD) holds the four immature instars (N1 to N4) of a hemimetabolous insect: "Larves" /
/// "Nymphs" (French literature calls them larvae, English literature nymphs).</item>
/// <item><c>Pupae</c> lasts 0 DD (one day): earwigs have no pupal stage, it is the day of the final molt: "Émergence
/// des adultes" / "Adult emergence".</item>
/// </list>
/// The overwintering adult, egg and adult stages keep the engine default labels.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261207163000_SetForficulaStageLabels")]
public sealed class SetForficulaStageLabels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF (SELECT COUNT(*) FROM [ddrp].[StageOrder]
                WHERE ([DegreeDayConfigurationId] = 22
                       AND (([Id] = 101 AND [StageName] = N'Larvae' AND [OrderIndex] = 2)
                         OR ([Id] = 102 AND [StageName] = N'Pupae' AND [OrderIndex] = 3)))
                   OR ([DegreeDayConfigurationId] = 23
                       AND (([Id] = 106 AND [StageName] = N'Larvae' AND [OrderIndex] = 2)
                         OR ([Id] = 107 AND [StageName] = N'Pupae' AND [OrderIndex] = 3)))) <> 4
                THROW 51126, 'Forficula stage order changed; review it before relabeling its stages.', 1;

            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = N'Larves', [StageLabelEn] = N'Nymphs'
            WHERE [Id] IN (101, 106) AND [DegreeDayConfigurationId] IN (22, 23);

            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = N'Émergence des adultes', [StageLabelEn] = N'Adult emergence'
            WHERE [Id] IN (102, 107) AND [DegreeDayConfigurationId] IN (22, 23);
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = NULL, [StageLabelEn] = NULL
            WHERE [Id] IN (101, 102, 106, 107) AND [DegreeDayConfigurationId] IN (22, 23);
            """);
    }
}
