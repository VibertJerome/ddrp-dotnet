using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Aligns three pest events of the original ddrp_v3 models with their label, now that event degree-days follow the
/// R rule (degree-days since the start of the stage; fraction of the stage for the overwintering event).
/// The values come unchanged from the ddrp_v3 files and contradict their own labels.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261203100000_AlignLegacyPestEventsWithLabels")]
public sealed class AlignLegacyPestEventsWithLabels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 51 AND [DegreeDayConfigurationId] = 11 AND [StageName] = N'Egg'
                  AND [StageEventEn] = N'egg hatch' AND [StageEventDD] IN (5, 48)
            )
                THROW 51010, 'Pest event 51 changed; review it before aligning it with its label.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 48,
                [CommentsEn] = N'Set to the egg stage duration (48 DD): hatch ends the stage. The original ddrp_v3 file (OWBW2) gives 5 DD into the egg stage, which does not match the label.',
                [CommentsFr] = N'Fixé à la durée du stade œuf (48 DJ) : l''éclosion termine le stade. Le fichier ddrp_v3 d''origine (OWBW2) indique 5 DJ dans le stade œuf, ce qui ne correspond pas au libellé.'
            WHERE [Id] = 51 AND [DegreeDayConfigurationId] = 11;

            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 66 AND [DegreeDayConfigurationId] = 14 AND [StageName] = N'Egg'
                  AND [StageEventEn] = N'egg hatch' AND [StageEventDD] IN (5, 56)
            )
                THROW 51011, 'Pest event 66 changed; review it before aligning it with its label.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 56,
                [CommentsEn] = N'Set to the egg stage duration (56 DD): hatch ends the stage. The original ddrp_v3 file (SLI) gives 5 DD into the egg stage, which does not match the label.',
                [CommentsFr] = N'Fixé à la durée du stade œuf (56 DJ) : l''éclosion termine le stade. Le fichier ddrp_v3 d''origine (SLI) indique 5 DJ dans le stade œuf, ce qui ne correspond pas au libellé.'
            WHERE [Id] = 66 AND [DegreeDayConfigurationId] = 14;

            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 85 AND [DegreeDayConfigurationId] = 17 AND [StageName] = N'OverwinteringPupae'
                  AND [StageEventEn] = N'1st adult migration into fields' AND [StageEventDD] IN (50, 0.5)
            )
                THROW 51012, 'Pest event 85 changed; review it before aligning it with its label.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 0.5,
                [CommentsEn] = N'Fraction of the overwintering stage (0.5 = half-way). The original ddrp_v3 file (SUNP) gives OWEventP = 50, which is not a fraction and is never reached.',
                [CommentsFr] = N'Fraction du stade hivernant (0,5 = mi-stade). Le fichier ddrp_v3 d''origine (SUNP) indique OWEventP = 50, qui n''est pas une fraction et n''est jamais atteint.'
            WHERE [Id] = 85 AND [DegreeDayConfigurationId] = 17;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 5, [CommentsEn] = NULL, [CommentsFr] = NULL
            WHERE [Id] = 51 AND [DegreeDayConfigurationId] = 11 AND [StageEventDD] = 48;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 5, [CommentsEn] = NULL, [CommentsFr] = NULL
            WHERE [Id] = 66 AND [DegreeDayConfigurationId] = 14 AND [StageEventDD] = 56;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 50, [CommentsEn] = NULL, [CommentsFr] = NULL
            WHERE [Id] = 85 AND [DegreeDayConfigurationId] = 17 AND [StageEventDD] = 0.5;
            """);
    }
}
