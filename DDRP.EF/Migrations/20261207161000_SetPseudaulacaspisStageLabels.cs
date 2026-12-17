using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Gives three stages of Pseudaulacaspis pentagona (DDRP configuration 27) display labels that match what they hold
/// since <c>20261203120000_RecalibratePseudaulacaspisPestEvents</c>. Only the labels change; the stage keys stay
/// <c>OverwinteringAdult</c>, <c>Larvae</c> and <c>Adult</c>.
/// <list type="bullet">
/// <item><c>OverwinteringAdult</c>: the mated female that overwinters, up to its first eggs: "Femelle hivernante" /
/// "Overwintering female".</item>
/// <item><c>Larvae</c>: first and second instars; scale insects have nymphs in English usage: "Larves (1er et 2e
/// stades)" / "Nymphs (1st and 2nd instars)".</item>
/// <item><c>Adult</c> lasts the pre-oviposition period only (the next generation starts at its end): "Femelle en
/// pré-oviposition" / "Pre-ovipositing female".</item>
/// </list>
/// The egg stage keeps the engine default label.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261207161000_SetPseudaulacaspisStageLabels")]
public sealed class SetPseudaulacaspisStageLabels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF (SELECT COUNT(*) FROM [ddrp].[StageOrder]
                WHERE [DegreeDayConfigurationId] = 27
                  AND (([Id] = 125 AND [StageName] = N'OverwinteringAdult' AND [OrderIndex] = 0)
                    OR ([Id] = 127 AND [StageName] = N'Larvae' AND [OrderIndex] = 2)
                    OR ([Id] = 128 AND [StageName] = N'Adult' AND [OrderIndex] = 3))) <> 3
                THROW 51275, 'Pseudaulacaspis stage order changed; review it before relabeling its stages.', 1;

            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = N'Femelle hivernante', [StageLabelEn] = N'Overwintering female'
            WHERE [Id] = 125 AND [DegreeDayConfigurationId] = 27;

            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = N'Larves (1er et 2e stades)', [StageLabelEn] = N'Nymphs (1st and 2nd instars)'
            WHERE [Id] = 127 AND [DegreeDayConfigurationId] = 27;

            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = N'Femelle en pré-oviposition', [StageLabelEn] = N'Pre-ovipositing female'
            WHERE [Id] = 128 AND [DegreeDayConfigurationId] = 27;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[StageOrder]
            SET [StageLabelFr] = NULL, [StageLabelEn] = NULL
            WHERE [Id] IN (125, 127, 128) AND [DegreeDayConfigurationId] = 27;
            """);
    }
}
