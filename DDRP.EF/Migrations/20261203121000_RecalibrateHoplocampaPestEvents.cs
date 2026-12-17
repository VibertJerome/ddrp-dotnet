using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Recalibrates the spring emergence of Hoplocampa flava (DDRP configuration 29, public PMFL model 35) on Nježić (2017),
/// the only source expressed in the frame of the model (air temperature at 2 m, degree-days above 4 °C from
/// 1 January), and converts its pest events to the R ddrp_v3 rule (degree-days since the start of the stage of the
/// event, fraction of the stage for the overwintering events).
/// <list type="bullet">
/// <item>First adults at 200 DD (SD 14, 184 to 220 DD; Banja Luka, 2012-2016). The model counted the emergence twice:
/// an overwintering stage of 0 DD, an emergence distribution of mean 95 DD and a pupal stage of 82 DD (86 DD of soil
/// temperature at 10 cm counted from the day the soil reaches 4 °C, Tamošiūnas et al. 2014) gave adults at
/// 82 cumulative DD for the single trajectory and at 177 DD for the cohorts. The overwintering stage now carries the
/// whole post-diapause development: <c>OverwinteringLarvaeDD</c> 0 → 200, emergence distribution mean 95 → 200,
/// variance 169 → 196, bounds 70-120 → 170-230 (mean ± 2 SD, rounded), <c>PupaeDD</c> 82 → 0.</item>
/// <item><c>ObligateDiapause</c> NULL → 1: the species is univoltine; the cycle stops at the larvae of the year.</item>
/// <item>"First adult emergence" (pupae, 95 DD) becomes the end of the overwintering stage (fraction 1).
/// "Trap placement" (pupae, 60 DD, a provisional value in the Lithuanian soil frame) becomes the fraction 0.86 of the
/// overwintering stage: the mean emergence minus two standard deviations (172 DD), the rule of Nježić (2017) for
/// interventions that must precede the first adults.</item>
/// <item>"Overwintering start" (fraction 0, always dated on the first day of the simulation) is deleted.</item>
/// </list>
/// The adult, egg and larval stages and their events are unchanged. See
/// model_analyses/recalibration/Hoplocampa_flava.md.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261203121000_RecalibrateHoplocampaPestEvents")]
public sealed class RecalibrateHoplocampaPestEvents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[DDRPConfiguration]
                WHERE [Id] = 29 AND [OverwinteringStage] = N'OverwinteringLarvae'
                  AND [AdultDD] = 110 AND [EggDD] = 80 AND [LarvaeDD] = 390 AND [EmergenceDistributionShape] = N'lognormal'
                  AND (([OverwinteringLarvaeDD] = 0 AND [PupaeDD] = 82 AND [ObligateDiapause] IS NULL
                        AND [EmergenceDistributionMean] = 95 AND [EmergenceDistributionVar] = 169
                        AND [EmergenceDistributionLowerBound] = 70 AND [EmergenceDistributionUpperBound] = 120)
                    OR ([OverwinteringLarvaeDD] = 200 AND [PupaeDD] = 0 AND [ObligateDiapause] = 1
                        AND [EmergenceDistributionMean] = 200 AND [EmergenceDistributionVar] = 196
                        AND [EmergenceDistributionLowerBound] = 170 AND [EmergenceDistributionUpperBound] = 230))
            )
                THROW 51290, 'DDRP configuration 29 changed; review it before recalibrating Hoplocampa flava.', 1;

            UPDATE [ddrp].[DDRPConfiguration]
            SET [OverwinteringLarvaeDD] = 200, [PupaeDD] = 0, [ObligateDiapause] = 1,
                [EmergenceDistributionMean] = 200, [EmergenceDistributionVar] = 196,
                [EmergenceDistributionLowerBound] = 170, [EmergenceDistributionUpperBound] = 230
            WHERE [Id] = 29;

            -- Events kept as they are (degree-days within the adult and larval stages).
            IF (
                SELECT COUNT(*) FROM [ddrp].[PestEvent]
                WHERE [DegreeDayConfigurationId] = 29
                  AND (   ([Id] = 148 AND [StageName] = N'Adult' AND [StageEventDD] = 20 AND [StageEventEn] = N'Start oviposition')
                       OR ([Id] = 149 AND [StageName] = N'Adult' AND [StageEventDD] = 50 AND [StageEventEn] = N'Peak oviposition')
                       OR ([Id] = 150 AND [StageName] = N'Larvae' AND [StageEventDD] = 390 AND [StageEventEn] = N'Larval fruit exit'))
            ) <> 3
                THROW 51291, 'Pest events 148, 149 or 150 changed; review them before recalibrating Hoplocampa flava events.', 1;

            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 146 AND [DegreeDayConfigurationId] = 29 AND [StageEventEn] = N'Trap placement'
                  AND (([StageName] = N'Pupae' AND [StageEventDD] = 60)
                    OR ([StageName] = N'OverwinteringLarvae' AND [StageEventDD] = 0.86))
            )
                THROW 51292, 'Pest event 146 changed; review it before recalibrating it.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'OverwinteringLarvae', [StageEventDD] = 0.86, [IsOverwinterEvent] = 1,
                [CommentsEn] = N'172 DD above 4 °C from 1 January (air temperature): mean first adult emergence (200 DD) minus two standard deviations, so that traps precede the first adults (Nježić 2017).',
                [CommentsFr] = N'172 DJ au-dessus de 4 °C depuis le 1er janvier (température de l''air) : émergence moyenne des premiers adultes (200 DJ) moins deux écarts-types, pour que les pièges précèdent les premiers adultes (Nježić 2017).'
            WHERE [Id] = 146 AND [DegreeDayConfigurationId] = 29;

            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 147 AND [DegreeDayConfigurationId] = 29 AND [StageEventEn] = N'First adult emergence'
                  AND (([StageName] = N'Pupae' AND [StageEventDD] = 95)
                    OR ([StageName] = N'OverwinteringLarvae' AND [StageEventDD] = 1))
            )
                THROW 51293, 'Pest event 147 changed; review it before recalibrating it.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'OverwinteringLarvae', [StageEventDD] = 1, [IsOverwinterEvent] = 1,
                [CommentsEn] = N'End of the overwintering stage: first adults in white sticky traps at 200 DD (SD 14) above 4 °C from 1 January, air temperature at 2 m (Nježić 2017, Banja Luka, 2012-2016, H. flava and H. minuta together).',
                [CommentsFr] = N'Fin du stade hivernant : premiers adultes dans les pièges blancs englués à 200 DJ (écart-type 14) au-dessus de 4 °C depuis le 1er janvier, température de l''air à 2 m (Nježić 2017, Banja Luka, 2012-2016, H. flava et H. minuta confondues).'
            WHERE [Id] = 147 AND [DegreeDayConfigurationId] = 29;

            IF EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 145
                  AND NOT ([DegreeDayConfigurationId] = 29 AND [StageName] = N'OverwinteringLarvae' AND [StageEventDD] = 0
                           AND [StageEventEn] = N'Overwintering start')
            )
                THROW 51294, 'Pest event 145 changed; review it before deleting it.', 1;

            DELETE FROM [ddrp].[PestEvent] WHERE [Id] = 145 AND [DegreeDayConfigurationId] = 29;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[DDRPConfiguration]
            SET [OverwinteringLarvaeDD] = 0, [PupaeDD] = 82, [ObligateDiapause] = NULL,
                [EmergenceDistributionMean] = 95, [EmergenceDistributionVar] = 169,
                [EmergenceDistributionLowerBound] = 70, [EmergenceDistributionUpperBound] = 120
            WHERE [Id] = 29 AND [OverwinteringLarvaeDD] = 200;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Pupae', [StageEventDD] = 60, [IsOverwinterEvent] = 0, [CommentsEn] = NULL, [CommentsFr] = NULL
            WHERE [Id] = 146 AND [DegreeDayConfigurationId] = 29 AND [StageName] = N'OverwinteringLarvae';

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Pupae', [StageEventDD] = 95, [IsOverwinterEvent] = 0, [CommentsEn] = NULL, [CommentsFr] = NULL
            WHERE [Id] = 147 AND [DegreeDayConfigurationId] = 29 AND [StageName] = N'OverwinteringLarvae';

            SET IDENTITY_INSERT [ddrp].[PestEvent] ON;

            INSERT INTO [ddrp].[PestEvent]
                ([Id], [DegreeDayConfigurationId], [StageName], [StageEventDD], [IsOverwinterEvent],
                 [StageEventFr], [StageEventEn], [CommentsFr], [CommentsEn])
            SELECT 145, 29, N'OverwinteringLarvae', 0, 1, N'Début de l''hivernation', N'Overwintering start', NULL, NULL
            WHERE NOT EXISTS (SELECT 1 FROM [ddrp].[PestEvent] WHERE [Id] = 145);

            SET IDENTITY_INSERT [ddrp].[PestEvent] OFF;
            """);
    }
}
