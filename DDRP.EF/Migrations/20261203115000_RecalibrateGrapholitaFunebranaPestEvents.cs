using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Converts the pest events of Grapholita funebrana (DDRP configuration 26, public model 20) to the R ddrp_v3 rule:
/// degree-days since the start of the event stage, and a fraction of the stage for the overwintering stage.
/// <para>
/// The emergence percentages of the overwintering generation (50 % at 150 DD, 96 % at 280 DD since 1 January) cannot be
/// stage events of an 80 DD overwintering stage. The configuration therefore receives the emergence distribution of
/// the model analysis (workbook sheet "emergence": normal, mean 150 DD, standard deviation 60 DD, bounds 80-280 DD),
/// and the overwintering stage duration moves from 80 DD (start of the flight, about 10 % emergence) to the 150 DD
/// median, as for the other CTIFL models. The other stage durations and the thresholds are unchanged.
/// </para>
/// See model_analyses/recalibration/Grapholita_funebrana.md.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261203115000_RecalibrateGrapholitaFunebranaPestEvents")]
public sealed class RecalibrateGrapholitaFunebranaPestEvents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            -- Emergence distribution of the overwintering generation; the stage duration becomes its median.
            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[DDRPConfiguration]
                WHERE [Id] = 26 AND [OverwinteringStage] = N'OverwinteringAdult'
                  AND (([OverwinteringAdultDD] = 80 AND [EmergenceDistributionMean] IS NULL
                        AND [EmergenceDistributionVar] IS NULL AND [EmergenceDistributionLowerBound] IS NULL
                        AND [EmergenceDistributionUpperBound] IS NULL AND [EmergenceDistributionShape] IS NULL)
                    OR ([OverwinteringAdultDD] = 150 AND [EmergenceDistributionMean] = 150
                        AND [EmergenceDistributionVar] = 3600 AND [EmergenceDistributionLowerBound] = 80
                        AND [EmergenceDistributionUpperBound] = 280 AND [EmergenceDistributionShape] = N'normal'))
            )
                THROW 51264, 'DDRP configuration 26 changed; review it before recalibrating Grapholita funebrana.', 1;

            UPDATE [ddrp].[DDRPConfiguration]
            SET [OverwinteringAdultDD] = 150,
                [EmergenceDistributionMean] = 150,
                [EmergenceDistributionVar] = 3600,
                [EmergenceDistributionLowerBound] = 80,
                [EmergenceDistributionUpperBound] = 280,
                [EmergenceDistributionShape] = N'normal'
            WHERE [Id] = 26;

            -- 135: mid-pupal event. 80 DD was half of the 160 DD pupal stage of Charmillot et al. (1979);
            -- the configured pupal stage lasts 146 DD, so its half-way point is 73 DD.
            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 135 AND [DegreeDayConfigurationId] = 26 AND [StageName] = N'Pupae'
                  AND [StageEventEn] = N'Mid-pupal (≈ 50 % developed)' AND [StageEventDD] IN (80, 73)
            )
                THROW 51260, 'Pest event 135 changed; review it before recalibrating Grapholita funebrana events.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 73
            WHERE [Id] = 135 AND [DegreeDayConfigurationId] = 26;

            -- 136: end of the pupal stage. 160 DD exceeds the 146 DD stage and was read as a cumulative value.
            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 136 AND [DegreeDayConfigurationId] = 26 AND [StageName] = N'Pupae'
                  AND [StageEventEn] = N'100 % pupal → adult emergence' AND [StageEventDD] IN (160, 146)
            )
                THROW 51261, 'Pest event 136 changed; review it before recalibrating Grapholita funebrana events.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 146
            WHERE [Id] = 136 AND [DegreeDayConfigurationId] = 26;

            -- 137: first male catch, 30 DD after 1 January = 0.2 of the 150 DD overwintering stage.
            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 137 AND [DegreeDayConfigurationId] = 26 AND [StageEventEn] = N'First male catch in traps'
                  AND (([StageName] = N'Adult' AND [StageEventDD] = 30)
                    OR ([StageName] = N'OverwinteringAdult' AND [StageEventDD] = 0.2))
            )
                THROW 51262, 'Pest event 137 changed; review it before recalibrating Grapholita funebrana events.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'OverwinteringAdult', [StageEventDD] = 0.2, [IsOverwinterEvent] = 1
            WHERE [Id] = 137 AND [DegreeDayConfigurationId] = 26;

            -- 138: 50 % emergence of the overwintering generation (150 DD after 1 January) is the end of the overwintering
            -- stage of each cohort (fraction 1); the weighted mean of the cohort dates is the mean emergence date.
            -- Its French label was stored in English.
            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 138 AND [DegreeDayConfigurationId] = 26 AND [StageEventEn] = N'50 % adult emergence'
                  AND (([StageName] = N'Adult' AND [StageEventDD] = 150)
                    OR ([StageName] = N'OverwinteringAdult' AND [StageEventDD] = 1))
            )
                THROW 51263, 'Pest event 138 changed; review it before recalibrating Grapholita funebrana events.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'OverwinteringAdult', [StageEventDD] = 1, [IsOverwinterEvent] = 1,
                [StageEventFr] = N'50 % émergence d''adultes'
            WHERE [Id] = 138 AND [DegreeDayConfigurationId] = 26;

            -- 139: 96 % emergence (280 DD after 1 January) is the upper bound of the emergence distribution, not a
            -- stage event: the percentage is read on the cohort (stage abundance) curves.
            IF EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 139
                  AND NOT ([DegreeDayConfigurationId] = 26 AND [StageName] = N'Adult' AND [StageEventDD] = 280
                    AND [StageEventEn] = N'96 % adult emergence')
            )
                THROW 51265, 'Pest event 139 changed; review it before recalibrating Grapholita funebrana events.', 1;

            DELETE FROM [ddrp].[PestEvent]
            WHERE [Id] = 139 AND [DegreeDayConfigurationId] = 26;

            -- Adult-stage event: end of pre-oviposition (AdultPreOvipositionDD = 35 DD). Every stage then has an
            -- event, which R ddrp_v3 needs to produce its pest event maps (parity of event dates).
            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [DegreeDayConfigurationId] = 26 AND [StageName] = N'Adult'
                  AND [StageEventEn] = N'First eggs (end of pre-oviposition)'
            )
                INSERT INTO [ddrp].[PestEvent]
                    ([DegreeDayConfigurationId], [StageName], [StageEventDD], [IsOverwinterEvent],
                     [StageEventFr], [StageEventEn], [CommentsFr], [CommentsEn])
                VALUES
                    (26, N'Adult', 35, 0,
                     N'Premiers œufs (fin de pré-oviposition)', N'First eggs (end of pre-oviposition)',
                     N'Pré-oviposition terminée ; début de la ponte.',
                     N'Pre-oviposition complete; egg laying begins.');
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[DDRPConfiguration]
            SET [OverwinteringAdultDD] = 80,
                [EmergenceDistributionMean] = NULL,
                [EmergenceDistributionVar] = NULL,
                [EmergenceDistributionLowerBound] = NULL,
                [EmergenceDistributionUpperBound] = NULL,
                [EmergenceDistributionShape] = NULL
            WHERE [Id] = 26 AND [OverwinteringAdultDD] = 150 AND [EmergenceDistributionMean] = 150;

            DELETE FROM [ddrp].[PestEvent]
            WHERE [DegreeDayConfigurationId] = 26 AND [StageName] = N'Adult' AND [StageEventDD] = 35
              AND [StageEventEn] = N'First eggs (end of pre-oviposition)';

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 80
            WHERE [Id] = 135 AND [DegreeDayConfigurationId] = 26 AND [StageEventDD] = 73;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 160
            WHERE [Id] = 136 AND [DegreeDayConfigurationId] = 26 AND [StageEventDD] = 146;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Adult', [StageEventDD] = 30, [IsOverwinterEvent] = 1
            WHERE [Id] = 137 AND [DegreeDayConfigurationId] = 26 AND [StageName] = N'OverwinteringAdult';

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Adult', [StageEventDD] = 150, [IsOverwinterEvent] = 1,
                [StageEventFr] = N'50 % adult emergence'
            WHERE [Id] = 138 AND [DegreeDayConfigurationId] = 26 AND [StageName] = N'OverwinteringAdult';

            SET IDENTITY_INSERT [ddrp].[PestEvent] ON;

            IF NOT EXISTS (SELECT 1 FROM [ddrp].[PestEvent] WHERE [Id] = 139)
                INSERT INTO [ddrp].[PestEvent]
                    ([Id], [DegreeDayConfigurationId], [StageName], [StageEventDD], [IsOverwinterEvent],
                     [StageEventFr], [StageEventEn], [CommentsFr], [CommentsEn])
                VALUES
                    (139, 26, N'Adult', 280, 1,
                     N'96 % émergence d''adultes', N'96 % adult emergence',
                     N'Fin de l''émergence hivernale → passage à la gén. estivale.',
                     N'End of overwintering emergence → switch to summer gen.');

            SET IDENTITY_INSERT [ddrp].[PestEvent] OFF;
            """);
    }
}
