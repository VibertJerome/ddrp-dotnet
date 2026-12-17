using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Recalibrates Forficula auricularia (configurations 22 single-brood and 23 double-brood, public PMFL model 32) on
/// the field phenology of Helsen et al. (1998), the only source expressed in the frame of the model (degree-days above
/// 6 °C from 1 January, air temperature), and converts its pest events to the R ddrp_v3 rule (degree-days since the
/// start of the stage of the event, fraction of the stage for the overwintering event).
/// <list type="bullet">
/// <item>Larval stage 586 → 689 DD. The 586 DD were the sum of the thresholds of Moerkens et al. (2011) from oviposition
/// to the adult moult (165.7 + 101.3 + 87.0 + 90.7 + 141.6): they counted the egg stage twice and are degree-days above
/// 5.3 to 8.7 °C for the fastest individuals. Helsen et al. observed 50 % adults at 880 DD (SE 14, 8 years):
/// 880 - 25 (mean overwintering stage) - 166 (egg stage) = 689 DD.</item>
/// <item><c>OverwinteringAdultDD</c> NULL → 25 (mean of the emergence distribution), so that the nominal trajectory and
/// the overwintering event report the same duration as the cohorts.</item>
/// <item><c>ObligateDiapause</c> NULL → 1 and <c>PemNumGens</c> NULL → 1. The adults of the year overwinter and
/// lay eggs after the cold season (Moerkens et al. 2011); the second brood of double-brood populations is laid by the
/// same overwintered females (Crumb et al. 1941), not by a second generation.</item>
/// <item>The larval, pupal and adult events were cumulative degree-days since 1 January. "N4 (canopy peak)" becomes
/// 426 DD into the larval stage (50 % fourth instars at 617 DD, SE 11, 12 years); "adult emergence" becomes 0 DD of the
/// zero-duration pupal stage, i.e. the end of the larval stage (880 DD). The egg event moves from 150 to 166 DD and is
/// renamed "Egg hatch"; the overwintering event is renamed "Start of egg development" (end of the overwintering
/// stage, fraction 1).</item>
/// <item>The "first oviposition" events (101, 106) are deleted: oviposition is triggered by soil temperature in autumn
/// or after winter, not by degree-days since the adult moult.</item>
/// </list>
/// See model_analyses/recalibration/Forficula_auricularia.md.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261203112000_RecalibrateForficulaPestEvents")]
public sealed class RecalibrateForficulaPestEvents : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF (SELECT COUNT(*) FROM [ddrp].[DDRPConfiguration]
                WHERE [Id] IN (22, 23) AND [OverwinteringStage] = N'OverwinteringAdult'
                  AND [EggDD] = 166 AND [PupaeDD] = 0 AND [EmergenceDistributionMean] = 25
                  AND (([LarvaeDD] = 586 AND [OverwinteringAdultDD] IS NULL AND [ObligateDiapause] IS NULL
                        AND [PemNumGens] IS NULL)
                    OR ([LarvaeDD] = 689 AND [OverwinteringAdultDD] = 25 AND [ObligateDiapause] = 1
                        AND [PemNumGens] = 1))) <> 2
                THROW 51120, 'DDRP configurations 22 and 23 changed; review them before recalibrating Forficula auricularia.', 1;

            UPDATE [ddrp].[DDRPConfiguration]
            SET [LarvaeDD] = 689, [OverwinteringAdultDD] = 25, [ObligateDiapause] = 1, [PemNumGens] = 1
            WHERE [Id] IN (22, 23);

            IF (SELECT COUNT(*) FROM [ddrp].[PestEvent]
                WHERE (([Id] = 98 AND [DegreeDayConfigurationId] = 22) OR ([Id] = 103 AND [DegreeDayConfigurationId] = 23))
                  AND [StageName] = N'Egg'
                  AND (([StageEventEn] = N'egg deposition complete' AND [StageEventDD] = 150)
                    OR ([StageEventEn] = N'Egg hatch' AND [StageEventDD] = 166))) <> 2
                THROW 51121, 'Pest events 98 and 103 changed; review them before recalibrating them.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 166, [IsOverwinterEvent] = 0,
                [StageEventEn] = N'Egg hatch', [StageEventFr] = N'Éclosion des œufs',
                [CommentsEn] = N'End of the egg stage (165.7 DD, Moerkens et al. 2011). Not validated in the field: the nymphs stay in the nest.',
                [CommentsFr] = N'Fin du stade œuf (165,7 DJ, Moerkens et al. 2011). Non validé au champ : les nymphes restent dans le nid.'
            WHERE [Id] IN (98, 103) AND [DegreeDayConfigurationId] IN (22, 23);

            IF (SELECT COUNT(*) FROM [ddrp].[PestEvent]
                WHERE (([Id] = 99 AND [DegreeDayConfigurationId] = 22 AND [StageEventEn] = N'N4 (canopy peak)')
                    OR ([Id] = 104 AND [DegreeDayConfigurationId] = 23 AND [StageEventEn] = N'N4 canopy peak (first brood)'))
                  AND [StageName] = N'Larvae' AND [StageEventDD] IN (650, 426)) <> 2
                THROW 51122, 'Pest events 99 and 104 changed; review them before recalibrating them.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 426, [IsOverwinterEvent] = 0,
                [CommentsEn] = N'Half of the nymphs have reached the fourth instar, when shelter-trap catches in the trees are highest: 617 DD above 6 °C from 1 January (Helsen et al. 1998), i.e. 426 DD into the nymphal stage.',
                [CommentsFr] = N'La moitié des nymphes a atteint le quatrième stade, moment des captures maximales dans les arbres : 617 DJ au-dessus de 6 °C depuis le 1er janvier (Helsen et al. 1998), soit 426 DJ dans le stade nymphal.'
            WHERE [Id] IN (99, 104) AND [DegreeDayConfigurationId] IN (22, 23);

            IF (SELECT COUNT(*) FROM [ddrp].[PestEvent]
                WHERE (([Id] = 100 AND [DegreeDayConfigurationId] = 22 AND [StageEventDD] IN (875, 0))
                    OR ([Id] = 105 AND [DegreeDayConfigurationId] = 23 AND [StageEventDD] IN (850, 0)))
                  AND [StageName] = N'Pupae' AND [StageEventEn] = N'adult emergence') <> 2
                THROW 51123, 'Pest events 100 and 105 changed; review them before recalibrating them.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 0, [IsOverwinterEvent] = 0,
                [CommentsEn] = N'Half of the nymphs have become adults: 880 DD above 6 °C from 1 January (Helsen et al. 1998), the end of the nymphal stage. Carried by the zero-duration pupal stage since earwigs have no pupae.',
                [CommentsFr] = N'La moitié des nymphes est devenue adulte : 880 DJ au-dessus de 6 °C depuis le 1er janvier (Helsen et al. 1998), fin du stade nymphal. Porté par le stade pupe de durée nulle, le forficule n''ayant pas de nymphose.'
            WHERE [Id] IN (100, 105) AND [DegreeDayConfigurationId] IN (22, 23);

            IF (SELECT COUNT(*) FROM [ddrp].[PestEvent]
                WHERE (([Id] = 102 AND [DegreeDayConfigurationId] = 22) OR ([Id] = 107 AND [DegreeDayConfigurationId] = 23))
                  AND [StageName] = N'OverwinteringAdult' AND [StageEventDD] = 1
                  AND [StageEventEn] IN (N'overwintered adult spring activity', N'Start of egg development')) <> 2
                THROW 51124, 'Pest events 102 and 107 changed; review them before recalibrating them.', 1;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 1, [IsOverwinterEvent] = 1,
                [StageEventEn] = N'Start of egg development', [StageEventFr] = N'Début du développement des œufs',
                [CommentsEn] = N'End of the overwintering stage: the eggs in the nests start developing (laid before winter in single-brood populations, after winter in double-brood ones; Moerkens et al. 2011).',
                [CommentsFr] = N'Fin du stade hivernant : les œufs des nids commencent leur développement (pondus avant l''hiver dans les populations à une couvée, après l''hiver dans celles à deux couvées ; Moerkens et al. 2011).'
            WHERE [Id] IN (102, 107) AND [DegreeDayConfigurationId] IN (22, 23);

            IF EXISTS (
                SELECT 1 FROM [ddrp].[PestEvent]
                WHERE [Id] IN (101, 106)
                  AND NOT (([Id] = 101 AND [DegreeDayConfigurationId] = 22 AND [StageName] = N'Adult'
                            AND [StageEventEn] = N'first oviposition (autumn nest)' AND [StageEventDD] = 1075)
                        OR ([Id] = 106 AND [DegreeDayConfigurationId] = 23 AND [StageName] = N'Adult'
                            AND [StageEventEn] = N'first oviposition (early; enables 2nd brood)' AND [StageEventDD] = 950))
            )
                THROW 51125, 'Pest events 101 and 106 changed; review them before deleting them.', 1;

            DELETE FROM [ddrp].[PestEvent]
            WHERE ([Id] = 101 AND [DegreeDayConfigurationId] = 22) OR ([Id] = 106 AND [DegreeDayConfigurationId] = 23);
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[DDRPConfiguration]
            SET [LarvaeDD] = 586, [OverwinteringAdultDD] = NULL, [ObligateDiapause] = NULL, [PemNumGens] = NULL
            WHERE [Id] IN (22, 23) AND [LarvaeDD] = 689;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 150, [StageEventEn] = N'egg deposition complete', [StageEventFr] = N'dépôt des œufs terminé',
                [CommentsEn] = NULL, [CommentsFr] = NULL
            WHERE [Id] IN (98, 103) AND [DegreeDayConfigurationId] IN (22, 23) AND [StageEventDD] = 166;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 650,
                [CommentsEn] = N'N4 emergence peak (in the composite larval stage)',
                [CommentsFr] = N'Pic d''émergence N4 (dans le stade larvaire composite)'
            WHERE [Id] = 99 AND [DegreeDayConfigurationId] = 22 AND [StageEventDD] = 426;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 650,
                [CommentsEn] = N'N4 canopy peak (first brood)', [CommentsFr] = N'Pic N4 de la canopée (première couvée)'
            WHERE [Id] = 104 AND [DegreeDayConfigurationId] = 23 AND [StageEventDD] = 426;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 875, [IsOverwinterEvent] = 0,
                [CommentsEn] = N'Use pupal PEM to flag ''adult emergence'' since no real pupae exist',
                [CommentsFr] = N'Utiliser le PEM pupal pour signaler l''émergence adulte car pas de vraies nymphes'
            WHERE [Id] = 100 AND [DegreeDayConfigurationId] = 22 AND [StageEventDD] = 0;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventDD] = 850, [IsOverwinterEvent] = 1,
                [CommentsEn] = N'Use pupal PEM to flag ''adult emergence''',
                [CommentsFr] = N'Utiliser le PEM pupal pour signaler l''émergence adulte'
            WHERE [Id] = 105 AND [DegreeDayConfigurationId] = 23 AND [StageEventDD] = 0;

            UPDATE [ddrp].[PestEvent]
            SET [StageEventEn] = N'overwintered adult spring activity',
                [StageEventFr] = N'activité printanière des adultes hivernés',
                [CommentsEn] = N'Overwintered adults emerge from nests (spring activity)',
                [CommentsFr] = N'Adultes hivernés émergent des nids (activité printanière)'
            WHERE [Id] = 102 AND [DegreeDayConfigurationId] = 22 AND [StageEventEn] = N'Start of egg development';

            UPDATE [ddrp].[PestEvent]
            SET [StageEventEn] = N'overwintered adult spring activity',
                [StageEventFr] = N'activité printanière des adultes hivernés',
                [CommentsEn] = NULL, [CommentsFr] = NULL
            WHERE [Id] = 107 AND [DegreeDayConfigurationId] = 23 AND [StageEventEn] = N'Start of egg development';

            SET IDENTITY_INSERT [ddrp].[PestEvent] ON;

            INSERT INTO [ddrp].[PestEvent]
                ([Id], [DegreeDayConfigurationId], [StageName], [StageEventDD], [IsOverwinterEvent],
                 [StageEventFr], [StageEventEn], [CommentsFr], [CommentsEn])
            SELECT v.[Id], v.[DegreeDayConfigurationId], N'Adult', v.[StageEventDD], v.[IsOverwinterEvent],
                   v.[StageEventFr], v.[StageEventEn], v.[CommentsFr], v.[CommentsEn]
            FROM (VALUES
                (101, 22, 1075, 0, N'première oviposition (nid d''automne)', N'first oviposition (autumn nest)',
                 N'Exigence de pré-oviposition dans le stade adulte pour 1ère ponte (automne)',
                 N'Pre-oviposition requirement inside adult stage for 1st clutch (autumn)'),
                (106, 23, 950, 1, N'première oviposition (précoce; permet 2ème couvée)',
                 N'first oviposition (early; enables 2nd brood)',
                 N'Exigence de pré-oviposition (1ère ponte fin hiver/début printemps; 2ème ponte en été)',
                 N'Pre-oviposition requirement (1st clutch late winter/early spring; 2nd clutch in summer)')
            ) AS v ([Id], [DegreeDayConfigurationId], [StageEventDD], [IsOverwinterEvent],
                    [StageEventFr], [StageEventEn], [CommentsFr], [CommentsEn])
            WHERE NOT EXISTS (SELECT 1 FROM [ddrp].[PestEvent] AS e WHERE e.[Id] = v.[Id]);

            SET IDENTITY_INSERT [ddrp].[PestEvent] OFF;
            """);
    }
}
