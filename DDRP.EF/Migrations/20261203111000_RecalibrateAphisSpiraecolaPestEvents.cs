using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Recalibrates Aphis spiraecola (configuration 20, public PMFL model 31) from the raw tables of its model analysis
/// and converts its pest events to the R ddrp_v3 rule (degree-days since the start of the stage of the event,
/// fraction of the stage for the overwintering event). All degree-days are above 7.2 °C.
/// <list type="bullet">
/// <item>Larval stage 125 → 107.5 DD. The 125 DD came from a regression of the pre-reproductive period of Komazaki
/// (1982) that included 29.5 and 30.1 °C, where development slows down. On the linear range the author gives 7.9 °C
/// and 101 DD (107.4 DD forced to 7.2 °C), and Satar and Uygun (2008) give 7.2 °C and 107.5 DD on Washington navel
/// orange.</item>
/// <item>Adult stage 270 → 64 DD, and <c>AdultOvipositionPeakDD</c> 28 → 64. The 270 DD were the adult longevity, which
/// made a generation last 395 DD. The adult stage now ends at the mean birth of the next generation: mean generation
/// time (ln R0 / rm) minus nymphal development, mean of the eight citrus values of Komazaki (1982) and Satar and
/// Uygun (2008) (38 to 86 DD). A generation lasts 171.5 DD.</item>
/// <item>Emergence distribution: shape <c>SkewedNormal</c> (read by neither the engine nor ddrp_v3) → <c>normal</c>,
/// variance 10 → 80 (standard deviation 9 DD; the individual standard deviation of the nymphal development in Satar
/// and Uygun is 5 to 10 DD, the spread between temperatures 9.4 DD).</item>
/// <item>The three events were cumulative degree-days since 1 January (108, 136, 244). "First new adults in spring"
/// becomes the end of the overwintering stage (fraction 1). "1st generation adults" becomes the end of the larval
/// stage (107.5 DD) and "First immatures" the first larviposition, 8 DD into the adult stage (one day at 15 °C: most
/// females reproduce within 24 h above 15 °C, Wang and Tsai 2000); both are dated for every generation.</item>
/// </list>
/// See model_analyses/recalibration/Aphis_spiraecola.md.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261203111000_RecalibrateAphisSpiraecolaPestEvents")]
public sealed class RecalibrateAphisSpiraecolaPestEvents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[DDRPConfiguration]
                WHERE [Id] = 20 AND [OverwinteringStage] = N'OverwinteringAdult' AND [OverwinteringAdultDD] = 107.5
                  AND [EmergenceDistributionMean] = 107.5
                  AND (([LarvaeDD] = 125 AND [AdultDD] = 270 AND [AdultOvipositionPeakDD] = 28
                        AND [EmergenceDistributionVar] = 10 AND [EmergenceDistributionShape] = N'SkewedNormal')
                    OR ([LarvaeDD] = 107.5 AND [AdultDD] = 64 AND [AdultOvipositionPeakDD] = 64
                        AND [EmergenceDistributionVar] = 80 AND [EmergenceDistributionShape] = N'normal'))
            )
                THROW 51113, 'DDRP configuration 20 changed; review it before recalibrating Aphis spiraecola.', 1;

            UPDATE [ddrp].[DDRPConfiguration]
            SET [LarvaeDD] = 107.5, [AdultDD] = 64, [AdultOvipositionPeakDD] = 64,
                [EmergenceDistributionVar] = 80, [EmergenceDistributionShape] = N'normal'
            WHERE [Id] = 20;

            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 95 AND [DegreeDayConfigurationId] = 20 AND [StageName] = N'OverwinteringAdult'
                  AND (([StageEventEn] = N'Appearance the 1st overwintering adults' AND [StageEventDD] = 108)
                    OR ([StageEventEn] = N'First new adults in spring' AND [StageEventDD] = 1))
            )
                THROW 51110, 'Pest event 95 changed; review it before recalibrating it.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 1, [IsOverwinterEvent] = 1,
                [StageEventEn] = N'First new adults in spring', [StageEventFr] = N'Premiers nouveaux adultes au printemps'
            WHERE [Id] = 95 AND [DegreeDayConfigurationId] = 20;

            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 96 AND [DegreeDayConfigurationId] = 20
                  AND (([StageName] = N'Larvae' AND RTRIM([StageEventEn]) = N'First immatures' AND [StageEventDD] = 136)
                    OR ([StageName] = N'Adult' AND [StageEventEn] = N'First larviposition' AND [StageEventDD] = 8))
            )
                THROW 51111, 'Pest event 96 changed; review it before recalibrating it.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Adult', [StageEventDD] = 8, [IsOverwinterEvent] = 0,
                [StageEventEn] = N'First larviposition', [StageEventFr] = N'Premières larvipositions',
                [CommentsEn] = N'Adults start producing nymphs (the first immatures of the next generation): most females reproduce within 24 h of the adult moult above 15 °C (Wang and Tsai 2000).',
                [CommentsFr] = N'Les adultes commencent à produire des nymphes (premiers immatures de la génération suivante) : la plupart des femelles se reproduisent dans les 24 h suivant la mue imaginale au-dessus de 15 °C (Wang et Tsai 2000).'
            WHERE [Id] = 96 AND [DegreeDayConfigurationId] = 20;

            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] = 97 AND [DegreeDayConfigurationId] = 20
                  AND (([StageName] = N'Adult' AND [StageEventEn] = N'1st generation adults' AND [StageEventDD] = 244)
                    OR ([StageName] = N'Larvae' AND [StageEventEn] = N'New adults (end of nymphal development)'
                        AND [StageEventDD] = 107.5))
            )
                THROW 51112, 'Pest event 97 changed; review it before recalibrating it.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Larvae', [StageEventDD] = 107.5, [IsOverwinterEvent] = 0,
                [StageEventEn] = N'New adults (end of nymphal development)',
                [StageEventFr] = N'Nouveaux adultes (fin du développement nymphal)',
                [CommentsEn] = N'Nymphs become adults, 107.5 DD above 7.2 °C after birth (Satar and Uygun 2008; Komazaki 1982).',
                [CommentsFr] = N'Les nymphes deviennent adultes, 107,5 DJ au-dessus de 7,2 °C après la naissance (Satar et Uygun 2008 ; Komazaki 1982).'
            WHERE [Id] = 97 AND [DegreeDayConfigurationId] = 20;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[DDRPConfiguration]
            SET [LarvaeDD] = 125, [AdultDD] = 270, [AdultOvipositionPeakDD] = 28,
                [EmergenceDistributionVar] = 10, [EmergenceDistributionShape] = N'SkewedNormal'
            WHERE [Id] = 20 AND [LarvaeDD] = 107.5 AND [AdultDD] = 64;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 108, [IsOverwinterEvent] = 1,
                [StageEventEn] = N'Appearance the 1st overwintering adults',
                [StageEventFr] = N'Apparition des 1ers adultes hivernants'
            WHERE [Id] = 95 AND [DegreeDayConfigurationId] = 20 AND [StageEventDD] = 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Larvae', [StageEventDD] = 136, [IsOverwinterEvent] = 0,
                [StageEventEn] = N'First immatures ', [StageEventFr] = N'Premiers immatures',
                [CommentsEn] = N'First immatures', [CommentsFr] = N'Premiers immatures'
            WHERE [Id] = 96 AND [DegreeDayConfigurationId] = 20 AND [StageName] = N'Adult';

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Adult', [StageEventDD] = 244, [IsOverwinterEvent] = 0,
                [StageEventEn] = N'1st generation adults', [StageEventFr] = N'Adultes de 1ère génération',
                [CommentsEn] = N'1st generation adults', [CommentsFr] = N'Adultes de 1ère génération'
            WHERE [Id] = 97 AND [DegreeDayConfigurationId] = 20 AND [StageName] = N'Larvae';
            """);
    }
}
