using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Converts the pest events of Dysaphis plantaginea (configuration 19, public model 27) to the R ddrp_v3 event rule.
/// The three events describe the hatch of the overwintering eggs in degree-days since 1 January (125, 143 and 160 DD:
/// the 7 %, 50 % and 92 % quantiles of the emergence distribution, normal, mean 143, variance 149) but were stored on
/// the stage Egg, which is not in the stage order (OverwinteringEgg, Larvae, Adult): none of them is dated any more.
/// <list type="bullet">
/// <item>"Onset of hatch (7%)" and "Median of hatch (50%)" become fractions of the overwintering egg stage:
/// 125 / 143 (degree-days of the mean cohort) and 1 (hatch of each cohort, whose weighted mean is the median hatch).</item>
/// <item>"Near-completion" (160 DD) is removed: it is later than the hatch of the mean cohort (fraction 1.119), so it
/// cannot be an event of the overwintering stage, and as a larval event (17 DD) it would be dated for every generation.
/// The end of hatch stays readable on the cohort (stage abundance) curves.</item>
/// <item>The nominal duration of the overwintering egg stage moves from 125 DD (onset of hatch) to 143 DD, the mean of
/// the emergence distribution, so that the single-trajectory simulation hatches at the median and the event
/// degree-days exposed by the engine read 125 and 143 DD.</item>
/// <item>Two events are added after hatch, dated for every generation: the end of nymphal development (126.1 DD into
/// the larval stage; the fundatrix adults in generation 0) and the first larviposition (15 DD into the adult stage,
/// <c>AdultPreOvipositionDD</c>).</item>
/// </list>
/// See model_analyses/recalibration/Dysaphis_plantaginea.md.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261203110000_RecalibrateDysaphisPestEvents")]
public sealed class RecalibrateDysaphisPestEvents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[DDRPConfiguration]
                WHERE [Id] = 19 AND [OverwinteringStage] = N'OverwinteringEgg' AND [OverwinteringEggDD] IN (125, 143)
                  AND [EmergenceDistributionMean] = 143
            )
                THROW 51193, 'DDRP configuration 19 changed; review it before recalibrating Dysaphis plantaginea.', 1;

            UPDATE [ddrp].[DDRPConfiguration]
            SET [OverwinteringEggDD] = 143
            WHERE [Id] = 19;

            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 91 AND [DegreeDayConfigurationId] = 19 AND [StageEventEn] = N'Onset of hatch (7%)'
                  AND (([StageName] = N'Egg' AND [StageEventDD] = 125)
                    OR ([StageName] = N'OverwinteringEgg' AND ABS([StageEventDD] - 0.874125874125874) < 1E-9))
            )
                THROW 51190, 'Pest event 91 changed; review it before recalibrating Dysaphis plantaginea events.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'OverwinteringEgg', [StageEventDD] = 0.874125874125874, [IsOverwinterEvent] = 1
            WHERE [Id] = 91 AND [DegreeDayConfigurationId] = 19;

            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 92 AND [DegreeDayConfigurationId] = 19 AND [StageEventEn] = N'Median of hatch (50%)'
                  AND (([StageName] = N'Egg' AND [StageEventDD] = 143)
                    OR ([StageName] = N'OverwinteringEgg' AND [StageEventDD] = 1))
            )
                THROW 51191, 'Pest event 92 changed; review it before recalibrating Dysaphis plantaginea events.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'OverwinteringEgg', [StageEventDD] = 1, [IsOverwinterEvent] = 1
            WHERE [Id] = 92 AND [DegreeDayConfigurationId] = 19;

            IF EXISTS (SELECT 1 FROM [ddrp].[PestEvent] WHERE [Id] = 94)
                AND NOT EXISTS (
                    SELECT 1 FROM [ddrp].[PestEvent]
                    WHERE [Id] = 94 AND [DegreeDayConfigurationId] = 19 AND [StageName] = N'Egg'
                      AND [StageEventEn] = N'Near-completion' AND [StageEventDD] = 160
                )
                THROW 51192, 'Pest event 94 changed; review it before recalibrating Dysaphis plantaginea events.', 1;

            DELETE FROM [ddrp].[PestEvent]
            WHERE [Id] = 94 AND [DegreeDayConfigurationId] = 19;

            INSERT INTO [ddrp].[PestEvent]
                ([DegreeDayConfigurationId], [StageName], [StageEventDD], [IsOverwinterEvent],
                 [StageEventFr], [StageEventEn], [CommentsFr], [CommentsEn])
            SELECT 19, v.[StageName], v.[StageEventDD], 0, v.[StageEventFr], v.[StageEventEn], v.[CommentsFr], v.[CommentsEn]
            FROM (VALUES
                (N'Larvae', 126.1, N'Adultes (fin du développement nymphal)', N'Adults (end of nymphal development)',
                 N'Les nymphes deviennent adultes ; en génération 0, ce sont les fondatrices (Graf et al. 1985).',
                 N'Nymphs become adults; in generation 0 these are the fundatrices (Graf et al. 1985).'),
                (N'Adult', 15, N'Premières larvipositions', N'First larviposition',
                 N'Fin de la période pré-reproductive ; les adultes commencent à produire des nymphes.',
                 N'Pre-reproductive period complete; adults start producing nymphs.')
            ) AS v([StageName], [StageEventDD], [StageEventFr], [StageEventEn], [CommentsFr], [CommentsEn])
            WHERE NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent] AS e
                WHERE e.[DegreeDayConfigurationId] = 19 AND e.[StageName] = v.[StageName]
                  AND e.[StageEventEn] = v.[StageEventEn]);
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[DDRPConfiguration]
            SET [OverwinteringEggDD] = 125
            WHERE [Id] = 19 AND [OverwinteringEggDD] = 143;

            DELETE FROM [ddrp].[PestEvent]
            WHERE [DegreeDayConfigurationId] = 19
              AND (([StageName] = N'Larvae' AND [StageEventEn] = N'Adults (end of nymphal development)')
                OR ([StageName] = N'Adult' AND [StageEventEn] = N'First larviposition'));

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Egg', [StageEventDD] = 125, [IsOverwinterEvent] = 1
            WHERE [Id] = 91 AND [DegreeDayConfigurationId] = 19 AND [StageName] = N'OverwinteringEgg';

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Egg', [StageEventDD] = 143, [IsOverwinterEvent] = 1
            WHERE [Id] = 92 AND [DegreeDayConfigurationId] = 19 AND [StageName] = N'OverwinteringEgg';

            SET IDENTITY_INSERT [ddrp].[PestEvent] ON;

            INSERT INTO [ddrp].[PestEvent]
                ([Id], [DegreeDayConfigurationId], [StageName], [StageEventDD], [IsOverwinterEvent],
                 [StageEventFr], [StageEventEn], [CommentsFr], [CommentsEn])
            SELECT 94, 19, N'Egg', 160, 1, N'Quasi-complète', N'Near-completion',
                   N'Quasi-achèvement (~90-95%) autour de ≈155-165 DD, selon la dispersion assumée (k).',
                   N'Near-completion (~90–95%) around ≈155–165 DD, depending on how much spread you assume (k).'
            WHERE NOT EXISTS (SELECT 1 FROM [ddrp].[PestEvent] WHERE [Id] = 94);

            SET IDENTITY_INSERT [ddrp].[PestEvent] OFF;
            """);
    }
}
