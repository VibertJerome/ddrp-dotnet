using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Converts the pest events of Chamaepsila rosae (configurations 24, overwintering pupae, and 33, overwintering larvae;
/// public model 14) to the R ddrp_v3 event rule: degree-days since the start of the event stage, fraction of the stage
/// for the overwintering stage, one definition dated once per generation.
/// <list type="bullet">
/// <item>Configuration 24: "First adult emergence" (326 DD since 1 January) and "50% adult emergence" (337 DD) describe
/// the emergence of the overwintering pupae but were stored on the summer pupal stage; they become fractions of the
/// overwintering stage (0.985 = 326 / 331 DD of the mean cohort; 1 = emergence of each cohort, whose weighted mean is
/// the median emergence).</item>
/// <item>Configuration 33: "Overwintered larvae (spring start)" moves from the summer larval stage to the overwintering
/// larval stage.</item>
/// <item>Both: the twelve "flight" events (cumulative degree-days since 1 January, one row per flight) are removed.
/// They repeat the adult events at 0, 130.5 and 259 DD, which are now dated for every generation.</item>
/// <item>Configuration 24: the French label of event 128 was stored in English.</item>
/// <item>Both: "Peak oviposition" and "Adult stage ends" are renamed "Peak oviposition / flight peak" and
/// "Adult stage ends / end of flight", so that the peak and the end of each flight stay visible (same values).</item>
/// <item>Both: a "Mid-egg development" event (53 DD into the egg stage) is added, and configuration 24 gets the
/// "Mid-pupal development" event (167 DD) that configuration 33 already has. Every stage then has an event, which
/// R ddrp_v3 needs to produce its pest event maps (parity of event dates).</item>
/// </list>
/// See model_analyses/recalibration/Chamaepsila_rosae.md.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261203113000_RecalibrateChamaepsilaPestEvents")]
public sealed class RecalibrateChamaepsilaPestEvents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 121 AND [DegreeDayConfigurationId] = 24 AND [StageEventEn] = N'First adult emergence'
                  AND (([StageName] = N'Pupae' AND [StageEventDD] = 326)
                    OR ([StageName] = N'OverwinteringPupae' AND [StageEventDD] = 0.985))
            )
                THROW 51020, 'Pest event 121 changed; review it before recalibrating Chamaepsila rosae events.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'OverwinteringPupae', [StageEventDD] = 0.985, [IsOverwinterEvent] = 1
            WHERE [Id] = 121 AND [DegreeDayConfigurationId] = 24;

            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 122 AND [DegreeDayConfigurationId] = 24 AND [StageEventEn] = N'50% adult emergence'
                  AND (([StageName] = N'Pupae' AND [StageEventDD] = 337)
                    OR ([StageName] = N'OverwinteringPupae' AND [StageEventDD] = 1))
            )
                THROW 51021, 'Pest event 122 changed; review it before recalibrating Chamaepsila rosae events.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'OverwinteringPupae', [StageEventDD] = 1, [IsOverwinterEvent] = 1
            WHERE [Id] = 122 AND [DegreeDayConfigurationId] = 24;

            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 128 AND [DegreeDayConfigurationId] = 24 AND [StageName] = N'Larvae' AND [StageEventDD] = 0
                  AND [StageEventEn] = N'Egg hatch → larval feeding starts'
            )
                THROW 51022, 'Pest event 128 changed; review it before recalibrating Chamaepsila rosae events.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventFr] = N'Éclosion des œufs → début de l''alimentation larvaire'
            WHERE [Id] = 128 AND [DegreeDayConfigurationId] = 24;

            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 108 AND [DegreeDayConfigurationId] = 33 AND [StageEventDD] = 0
                  AND [StageEventEn] = N'Overwintered larvae (spring start)'
                  AND [StageName] IN (N'Larvae', N'OverwinteringLarvae')
            )
                THROW 51023, 'Pest event 108 changed; review it before recalibrating Chamaepsila rosae events.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'OverwinteringLarvae', [IsOverwinterEvent] = 1
            WHERE [Id] = 108 AND [DegreeDayConfigurationId] = 33;

            IF EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE ([Id] IN (125, 117) AND NOT ([StageName] = N'Adult' AND [StageEventDD] = 130.5
                        AND [StageEventEn] IN (N'Peak oviposition', N'Peak oviposition / flight peak')))
                   OR ([Id] IN (127, 119) AND NOT ([StageName] = N'Adult' AND [StageEventDD] = 259
                        AND [StageEventEn] IN (N'Adult stage ends', N'Adult stage ends / end of flight')))
            ) OR (SELECT COUNT(*) FROM [ddrp].[PestEvent]
                  WHERE ([Id] IN (125, 127) AND [DegreeDayConfigurationId] = 24)
                     OR ([Id] IN (117, 119) AND [DegreeDayConfigurationId] = 33)) <> 4
                THROW 51025, 'Pest events 117, 119, 125 or 127 changed; review them before renaming the Chamaepsila rosae flight events.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventEn] = N'Peak oviposition / flight peak', [StageEventFr] = N'Pic d''oviposition / pic de vol'
            WHERE ([Id] = 125 AND [DegreeDayConfigurationId] = 24) OR ([Id] = 117 AND [DegreeDayConfigurationId] = 33);

            UPDATE [ddrp].[PestEvent]
            SET [StageEventEn] = N'Adult stage ends / end of flight', [StageEventFr] = N'Fin du stade adulte / fin de vol'
            WHERE ([Id] = 127 AND [DegreeDayConfigurationId] = 24) OR ([Id] = 119 AND [DegreeDayConfigurationId] = 33);

            INSERT INTO [ddrp].[PestEvent]
                ([DegreeDayConfigurationId], [StageName], [StageEventDD], [IsOverwinterEvent],
                 [StageEventFr], [StageEventEn], [CommentsFr], [CommentsEn])
            SELECT v.[DegreeDayConfigurationId], v.[StageName], v.[StageEventDD], 0,
                   v.[StageEventFr], v.[StageEventEn], v.[CommentsFr], v.[CommentsEn]
            FROM (VALUES
                (24, N'Egg', 53, N'Mi-développement des œufs', N'Mid-egg development',
                     N'Développement embryonnaire à mi-parcours.', N'Embryonic development halfway.'),
                (33, N'Egg', 53, N'Mi-développement des œufs', N'Mid-egg development',
                     N'Développement embryonnaire à mi-parcours.', N'Embryonic development halfway.'),
                (24, N'Pupae', 167, N'Mi-développement nymphal', N'Mid-pupal development',
                     N'Métamorphose à mi-parcours.', N'Metamorphosis halfway.')
            ) AS v([DegreeDayConfigurationId], [StageName], [StageEventDD], [StageEventFr], [StageEventEn], [CommentsFr], [CommentsEn])
            WHERE NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent] AS e
                WHERE e.[DegreeDayConfigurationId] = v.[DegreeDayConfigurationId] AND e.[StageName] = v.[StageName]
                  AND e.[StageEventEn] = v.[StageEventEn]);

            IF EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE ([Id] BETWEEN 157 AND 168 AND NOT ([DegreeDayConfigurationId] = 24 AND [StageName] = N'Adult'
                        AND [StageEventDD] >= 326 AND [CommentsEn] = N'Threshold based on total DD.'))
                   OR ([Id] BETWEEN 169 AND 180 AND NOT ([DegreeDayConfigurationId] = 33 AND [StageName] = N'Adult'
                        AND [StageEventDD] >= 633 AND [CommentsEn] = N'Threshold based on total DD.'))
            )
                THROW 51024, 'Pest events 157-180 changed; review them before deleting the Chamaepsila rosae flight events.', 1;

            DELETE FROM [ddrp].[PestEvent]
            WHERE ([Id] BETWEEN 157 AND 168 AND [DegreeDayConfigurationId] = 24)
               OR ([Id] BETWEEN 169 AND 180 AND [DegreeDayConfigurationId] = 33);
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Pupae', [StageEventDD] = 326, [IsOverwinterEvent] = 0
            WHERE [Id] = 121 AND [DegreeDayConfigurationId] = 24 AND [StageName] = N'OverwinteringPupae';

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Pupae', [StageEventDD] = 337, [IsOverwinterEvent] = 0
            WHERE [Id] = 122 AND [DegreeDayConfigurationId] = 24 AND [StageName] = N'OverwinteringPupae';

            UPDATE [ddrp].[PestEvent]
            SET [StageEventFr] = N'Egg hatch → larval feeding starts'
            WHERE [Id] = 128 AND [DegreeDayConfigurationId] = 24;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Larvae', [IsOverwinterEvent] = 1
            WHERE [Id] = 108 AND [DegreeDayConfigurationId] = 33 AND [StageName] = N'OverwinteringLarvae';

            UPDATE [ddrp].[PestEvent]
            SET [StageEventEn] = N'Peak oviposition', [StageEventFr] = N'Pic d''oviposition'
            WHERE ([Id] = 125 AND [DegreeDayConfigurationId] = 24) OR ([Id] = 117 AND [DegreeDayConfigurationId] = 33);

            UPDATE [ddrp].[PestEvent]
            SET [StageEventEn] = N'Adult stage ends', [StageEventFr] = N'Fin du stade adulte'
            WHERE ([Id] = 127 AND [DegreeDayConfigurationId] = 24) OR ([Id] = 119 AND [DegreeDayConfigurationId] = 33);

            DELETE FROM [ddrp].[PestEvent]
            WHERE ([DegreeDayConfigurationId] IN (24, 33) AND [StageName] = N'Egg' AND [StageEventDD] = 53
                    AND [StageEventEn] = N'Mid-egg development')
               OR ([DegreeDayConfigurationId] = 24 AND [StageName] = N'Pupae' AND [StageEventDD] = 167
                    AND [StageEventEn] = N'Mid-pupal development');

            SET IDENTITY_INSERT [ddrp].[PestEvent] ON;

            INSERT INTO [ddrp].[PestEvent]
                ([Id], [DegreeDayConfigurationId], [StageName], [StageEventDD], [IsOverwinterEvent],
                 [StageEventFr], [StageEventEn], [CommentsFr], [CommentsEn])
            SELECT v.[Id], v.[DegreeDayConfigurationId], N'Adult', v.[StageEventDD], 0,
                   v.[StageEventFr], v.[StageEventEn], N'Seuil calculé sur le DJ total.', N'Threshold based on total DD.'
            FROM (VALUES
                (157, 24, 326, N'1er vol - début', N'1st flight - start'),
                (158, 24, 456.5, N'1er vol - pic', N'1st flight - peak'),
                (159, 24, 585, N'1er vol - fin', N'1st flight - end'),
                (160, 24, 1535, N'2ème vol - début', N'2nd flight - start'),
                (161, 24, 1665.5, N'2ème vol - pic', N'2nd flight - peak'),
                (162, 24, 1794, N'2ème vol - fin', N'2nd flight - end'),
                (163, 24, 2744, N'Vol d''automne 1 - début', N'Autumn flight 1 - start'),
                (164, 24, 2874.5, N'Vol d''automne 1 - pic', N'Autumn flight 1 - peak'),
                (165, 24, 3003, N'Vol d''automne 1 - fin', N'Autumn flight 1 - end'),
                (166, 24, 3953, N'Vol d''automne 2 - début', N'Autumn flight 2 - start'),
                (167, 24, 4083.5, N'Vol d''automne 2 - pic', N'Autumn flight 2 - peak'),
                (168, 24, 4212, N'Vol d''automne 2 - fin', N'Autumn flight 2 - end'),
                (169, 33, 633, N'1er vol - début', N'1st flight - start'),
                (170, 33, 763.5, N'1er vol - pic', N'1st flight - peak'),
                (171, 33, 892, N'1er vol - fin', N'1st flight - end'),
                (172, 33, 1842, N'2ème vol - début', N'2nd flight - start'),
                (173, 33, 1972.5, N'2ème vol - pic', N'2nd flight - peak'),
                (174, 33, 2101, N'2ème vol - fin', N'2nd flight - end'),
                (175, 33, 3051, N'Vol d''automne 1 - début', N'Autumn flight 1 - start'),
                (176, 33, 3181.5, N'Vol d''automne 1 - pic', N'Autumn flight 1 - peak'),
                (177, 33, 3310, N'Vol d''automne 1 - fin', N'Autumn flight 1 - end'),
                (178, 33, 4260, N'Vol d''automne 2 - début', N'Autumn flight 2 - start'),
                (179, 33, 4390.5, N'Vol d''automne 2 - pic', N'Autumn flight 2 - peak'),
                (180, 33, 4519, N'Vol d''automne 2 - fin', N'Autumn flight 2 - end')
            ) AS v([Id], [DegreeDayConfigurationId], [StageEventDD], [StageEventFr], [StageEventEn])
            WHERE NOT EXISTS (SELECT 1 FROM [ddrp].[PestEvent] AS e WHERE e.[Id] = v.[Id]);

            SET IDENTITY_INSERT [ddrp].[PestEvent] OFF;
            """);
    }
}
