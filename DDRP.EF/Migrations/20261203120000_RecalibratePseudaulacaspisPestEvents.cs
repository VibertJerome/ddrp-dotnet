using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Recalibrates Pseudaulacaspis pentagona (DDRP configuration 27, engine configuration 63) on field data and converts
/// its pest events to the R ddrp_v3 rule (degree-days since the start of the stage of the event, fraction of the stage
/// for the overwintering event). Degree-days are above 10.75 °C from 1 January (Zhuang et al. 2016).
/// <list type="bullet">
/// <item>Start of oviposition of the overwintered females: 50 % of the females at 149 DD above 10.5 °C and 134 DD above
/// 10.9 °C from 1 January (Takeda 2004, tea, Shizuoka, 1998-2002, hourly temperatures), i.e. 140 DD above 10.75 °C;
/// standard deviation between females about 18 DD (slopes of the yearly logistic curves). The former mean of 117 DD is
/// the delay between 50 % of ovipositing females and 50 % of crawler emergence in Zhuang et al. (2016), not a sum from
/// 1 January. <c>OverwinteringAdultDD</c> 1 → 140 (the single trajectory left the overwintering stage after 1 DD),
/// emergence distribution mean 117 → 140, variance 400 → 340, bounds 67-167 → 90-190.</item>
/// <item>Egg stage 108 → 133 DD: from the start of oviposition to 50 % of the egg batches more than half hatched
/// (288 DD above 10.5 °C and 265 DD above 10.9 °C from 1 January in Takeda 2004, i.e. 273 DD above 10.75 °C).</item>
/// <item>Larval stage 141 → 359 DD: first instar (141 DD, Zhuang 2012 in Zhuang et al. 2016) and second instar (218 DD,
/// Erkiliç and Uygun 1997). The larval stage stopped at the first molt and the second instar was counted in the adult
/// stage.</item>
/// <item>Adult stage 734 → 175 DD: pre-oviposition (Erkiliç and Uygun 1997). The engine starts the next generation at
/// the end of the adult stage: a generation lasted 983 DD and now lasts 667 DD (mean generation time of 47 to 49 days
/// at 25 °C in Erkiliç and Uygun 1997, i.e. 670 to 705 DD).</item>
/// <item>Events: the start of oviposition of the overwintered females becomes the end of the overwintering stage
/// (fraction 1); egg hatch, first molt and adult emergence are dated in the egg and larval stages; "Longevity of
/// females" (734 DD) becomes the start of oviposition of the following generations (end of the adult stage).</item>
/// </list>
/// See model_analyses/recalibration/Pseudaulacaspis_pentagona.md.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261203120000_RecalibratePseudaulacaspisPestEvents")]
public sealed class RecalibratePseudaulacaspisPestEvents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF NOT EXISTS (
                SELECT 1 FROM [ddrp].[DDRPConfiguration]
                WHERE [Id] = 27 AND [OverwinteringStage] = N'OverwinteringAdult' AND [EmergenceDistributionShape] = N'normal'
                  AND [LowerDevelopmentThreshold] = 10.75 AND [UpperDevelopmentThreshold] = 31
                  AND (([OverwinteringAdultDD] = 1 AND [EggDD] = 108 AND [LarvaeDD] = 141 AND [AdultDD] = 734
                        AND [EmergenceDistributionMean] = 117 AND [EmergenceDistributionVar] = 400
                        AND [EmergenceDistributionLowerBound] = 67 AND [EmergenceDistributionUpperBound] = 167)
                    OR ([OverwinteringAdultDD] = 140 AND [EggDD] = 133 AND [LarvaeDD] = 359 AND [AdultDD] = 175
                        AND [EmergenceDistributionMean] = 140 AND [EmergenceDistributionVar] = 340
                        AND [EmergenceDistributionLowerBound] = 90 AND [EmergenceDistributionUpperBound] = 190))
            )
                THROW 51270, 'DDRP configuration 27 changed; review it before recalibrating Pseudaulacaspis pentagona.', 1;

            UPDATE [ddrp].[DDRPConfiguration]
            SET [OverwinteringAdultDD] = 140, [EggDD] = 133, [LarvaeDD] = 359, [AdultDD] = 175, [PemNumGens] = 3,
                [EmergenceDistributionMean] = 140, [EmergenceDistributionVar] = 340,
                [EmergenceDistributionLowerBound] = 90, [EmergenceDistributionUpperBound] = 190,
                [Comments] = N'DD above 10.75 °C from 1 January. Overwintering stage: start of oviposition of the overwintered females (Takeda 2004). Egg: start of oviposition to 50 % hatch (Takeda 2004). Larvae: 1st instar 141 DD (Zhuang et al. 2016) + 2nd instar 218 DD (Erkiliç & Uygun 1997). Adult: pre-oviposition (Erkiliç & Uygun 1997).'
            WHERE [Id] = 27;

            IF (
                SELECT COUNT(*) FROM [ddrp].[PestEvent]
                WHERE [DegreeDayConfigurationId] = 27
                  AND (   ([Id] = 140 AND [StageEventEn] = N'Start of oviposition'
                           AND (([StageName] = N'Egg' AND [StageEventDD] = 0) OR ([StageName] = N'OverwinteringAdult' AND [StageEventDD] = 1)))
                       OR ([Id] = 141 AND [StageName] = N'Egg' AND [StageEventEn] = N'50 % egg hatch / crawler emergence'
                           AND (ABS([StageEventDD] - 100.8) < 0.000001 OR [StageEventDD] = 133))
                       OR ([Id] = 142 AND [StageName] = N'Larvae' AND [StageEventDD] = 141 AND [StageEventEn] = N'1st instar molt to 2nd instar')
                       OR ([Id] = 143 AND [StageName] = N'Larvae'
                           AND (([StageEventDD] = 280 AND [StageEventEn] = N'2nd instar + prepupa => Adult emergence')
                             OR ([StageEventDD] = 359 AND [StageEventEn] = N'Adult emergence')))
                       OR ([Id] = 144 AND [StageName] = N'Adult'
                           AND (([StageEventDD] = 734 AND [StageEventEn] = N'Longevity of females')
                             OR ([StageEventDD] = 175 AND [StageEventEn] = N'Start of oviposition'))))
            ) <> 5
                THROW 51271, 'Pest events 140 to 144 changed; review them before recalibrating Pseudaulacaspis pentagona events.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'OverwinteringAdult', [StageEventDD] = 1, [IsOverwinterEvent] = 1,
                [CommentsEn] = N'End of the overwintering stage: the overwintered females start laying eggs; 50 % of the females at 140 DD above 10.75 °C from 1 January (Takeda 2004).',
                [CommentsFr] = N'Fin du stade hivernant : les femelles hivernantes commencent à pondre ; 50 % des femelles à 140 DJ au-dessus de 10,75 °C depuis le 1er janvier (Takeda 2004).'
            WHERE [Id] = 140 AND [DegreeDayConfigurationId] = 27;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 133, [IsOverwinterEvent] = 0,
                [StageEventFr] = N'50 % d''éclosion des œufs / sortie des larves mobiles',
                [CommentsEn] = N'End of the egg stage: 50 % of the egg batches more than half hatched, 133 DD after the start of oviposition (273 DD above 10.75 °C from 1 January for the first generation; Takeda 2004). Key timing for crawler monitoring and first-instar-targeted control: 2 to 5 days after the peak of hatching.',
                [CommentsFr] = N'Fin du stade œuf : 50 % des pontes écloses à plus de moitié, 133 DJ après le début de la ponte (273 DJ au-dessus de 10,75 °C depuis le 1er janvier pour la première génération ; Takeda 2004). Moment clé pour la surveillance des larves mobiles et la lutte contre le 1er stade : 2 à 5 jours après le pic d''éclosion.'
            WHERE [Id] = 141 AND [DegreeDayConfigurationId] = 27;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 359, [IsOverwinterEvent] = 0,
                [StageEventEn] = N'Adult emergence', [StageEventFr] = N'Émergence des adultes',
                [CommentsEn] = N'End of the larval stage (1st instar 141 DD + 2nd instar 218 DD): females reach maturity; males complete pupal development.',
                [CommentsFr] = N'Fin du stade larvaire (1er stade 141 DJ + 2e stade 218 DJ) : les femelles atteignent la maturité ; les mâles achèvent le développement nymphal.'
            WHERE [Id] = 143 AND [DegreeDayConfigurationId] = 27;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 175, [IsOverwinterEvent] = 0,
                [StageEventEn] = N'Start of oviposition', [StageEventFr] = N'Début de l''oviposition',
                [CommentsEn] = N'End of the adult stage: the females of the generation start laying eggs, 175 DD after their emergence (pre-oviposition, Erkiliç & Uygun 1997).',
                [CommentsFr] = N'Fin du stade adulte : les femelles de la génération commencent à pondre, 175 DJ après leur émergence (pré-oviposition, Erkiliç & Uygun 1997).'
            WHERE [Id] = 144 AND [DegreeDayConfigurationId] = 27;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[DDRPConfiguration]
            SET [OverwinteringAdultDD] = 1, [EggDD] = 108, [LarvaeDD] = 141, [AdultDD] = 734, [PemNumGens] = NULL,
                [EmergenceDistributionMean] = 117, [EmergenceDistributionVar] = 400,
                [EmergenceDistributionLowerBound] = 67, [EmergenceDistributionUpperBound] = 167,
                [Comments] = N'larvaeDD : ' + NCHAR(10) + N'1st instar (crawler → molt)'
            WHERE [Id] = 27 AND [OverwinteringAdultDD] = 140;

            UPDATE [ddrp].[PestEvent]
            SET [StageName] = N'Egg', [StageEventDD] = 0, [IsOverwinterEvent] = 1,
                [CommentsEn] = N'Females begin laying eggs (biofix for model).',
                [CommentsFr] = N'Les femelles commencent à pondre (biofix pour le modèle).'
            WHERE [Id] = 140 AND [DegreeDayConfigurationId] = 27 AND [StageName] = N'OverwinteringAdult';

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 100.8, [IsOverwinterEvent] = 1,
                [StageEventFr] = N'50 % éclosion des œufs / émergence des chenilles',
                [CommentsEn] = N'Key timing for crawler monitoring and first-instar-targeted control.',
                [CommentsFr] = N'Moment clé pour surveillance des baladeurs et contrôle ciblé 1er stade.'
            WHERE [Id] = 141 AND [DegreeDayConfigurationId] = 27 AND [StageEventDD] = 133;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 280,
                [StageEventEn] = N'2nd instar + prepupa => Adult emergence', [StageEventFr] = N'2e stade + prépupe => Émergence d''adultes',
                [CommentsEn] = N'Females reach maturity; males complete pupal development.',
                [CommentsFr] = N'Les femelles atteignent la maturité; les mâles achèvent le développement nymphal.'
            WHERE [Id] = 143 AND [DegreeDayConfigurationId] = 27 AND [StageEventDD] = 359;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 734,
                [StageEventEn] = N'Longevity of females', [StageEventFr] = N'Longévité des femelles',
                [CommentsEn] = N'From emergence to natural death;', [CommentsFr] = N'De l''émergence à la mort naturelle;'
            WHERE [Id] = 144 AND [DegreeDayConfigurationId] = 27 AND [StageEventDD] = 175;
            """);
    }
}
