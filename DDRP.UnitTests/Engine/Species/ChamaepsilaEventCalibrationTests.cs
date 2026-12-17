using System.Globalization;
using DDRP.UnitTests.Engine.Species;
using DDRP.Engine.Simulation;
using DDRP.Engine.Species;
using DDRP.EF.Model;

namespace DDRP.UnitTests.Engine.Species;

/// <summary>
/// Verifies the pest events of Chamaepsila rosae (configurations 24, overwintering pupae, and 33, overwintering
/// larvae; public model 14) after migration <c>20261203113000_RecalibrateChamaepsilaPestEvents</c>: every event is
/// expressed in degree-days since the start of its stage (fraction of the stage for the overwintering stage) and is
/// dated once per generation on the synthetic R-parity weather.
/// </summary>
public sealed class ChamaepsilaEventCalibrationTests
{
    private const int PupaeConfiguration = 24;
    private const int LarvaeConfiguration = 33;

    /// <summary>Placeholder identifiers of the rows inserted by the migration (identity values assigned by the database).</summary>
    private const int NewEggEventId = 9001, NewPupaeEventId = 9002;

    /// <summary>A pest event row as stored in <c>ddrp.PestEvent</c> after the migration.</summary>
    private sealed record EventRow(int Id, StageKind Stage, double DegreeDays, bool IsOverwinter, string Label, string Comment);

    /// <summary>Rows of configuration 24 (stage order OP, A, E, L, P) after the migration.</summary>
    private static readonly EventRow[] PupaeEvents =
    [
        new(120, StageKind.OverwinteringPupae, 0, true, "Overwintered pupae (diapause)", "Pupal stage persists through winter."),
        new(121, StageKind.OverwinteringPupae, 0.985, true, "First adult emergence", "End of diapause → first flight."),
        new(122, StageKind.OverwinteringPupae, 1, true, "50% adult emergence", "Peak of emergence window."),
        new(123, StageKind.Adult, 0, false, "Adult emergence / flight start", "Use as day 0 for adult within-stage DDs."),
        new(124, StageKind.Adult, 101, false, "First eggs (end of pre-ovip)", "Pre-oviposition complete; oviposition begins."),
        new(125, StageKind.Adult, 130.5, false, "Peak oviposition / flight peak", "~50% of eggs laid (within oviposition)."),
        new(126, StageKind.Adult, 160, false, "End of oviposition", "Egg laying largely finished."),
        new(127, StageKind.Adult, 259, false, "Adult stage ends / end of flight", "Lifespan limit."),
        new(128, StageKind.Larvae, 0, false, "Egg hatch → larval feeding starts", "Young larvae begin tunneling."),
        new(129, StageKind.Larvae, 255, false, "Mid-larval development", "Main feeding → highest damage risk."),
        new(130, StageKind.Larvae, 511, false, "Larval pupation starts", "Mature larvae leave roots to pupate."),
        new(NewEggEventId, StageKind.Egg, 53, false, "Mid-egg development", "Embryonic development halfway."),
        new(NewPupaeEventId, StageKind.Pupae, 167, false, "Mid-pupal development", "Metamorphosis halfway.")
    ];

    /// <summary>Rows of configuration 33 (stage order OL, P, A, E, L) after the migration.</summary>
    private static readonly EventRow[] LarvaeEvents =
    [
        new(108, StageKind.OverwinteringLarvae, 0, true, "Overwintered larvae (spring start)", "Larvae present in soil as winter ends."),
        new(112, StageKind.Pupae, 0, false, "Pupal formation", "Newly formed pupae from OW larvae."),
        new(113, StageKind.Pupae, 167, false, "Mid-pupal development", "Metamorphosis halfway."),
        new(114, StageKind.Pupae, 333, false, "Adult emergence", "Adults begin to appear."),
        new(115, StageKind.Adult, 0, false, "Adult emergence / flight start", "First trap catches."),
        new(116, StageKind.Adult, 101, false, "First eggs (end of pre-ovip)", "Pre-oviposition complete; oviposition begins."),
        new(117, StageKind.Adult, 130.5, false, "Peak oviposition / flight peak", "~50% of total eggs laid (within oviposition)."),
        new(118, StageKind.Adult, 160, false, "End of oviposition", "Egg laying largely finished."),
        new(119, StageKind.Adult, 259, false, "Adult stage ends / end of flight", "Lifespan limit (if needed for models)."),
        new(110, StageKind.Larvae, 255, false, "Mid-larval development", "Main feeding → highest damage risk."),
        new(111, StageKind.Larvae, 511, false, "Larval pupation starts", "Larval damage tails off as pupation begins."),
        new(NewEggEventId, StageKind.Egg, 53, false, "Mid-egg development", "Embryonic development halfway.")
    ];

    [Test]
    [Arguments(PupaeConfiguration)]
    [Arguments(LarvaeConfiguration)]
    public async Task GetPestEventConfigurationIssues_AfterMigration_IsEmpty(int configurationId)
    {
        var model = new DDRPModel(Configuration(configurationId));

        await Assert.That(model.GetPestEventConfigurationIssues().Count).IsEqualTo(0);
    }

    [Test]
    [Arguments(PupaeConfiguration, false)]
    [Arguments(PupaeConfiguration, true)]
    [Arguments(LarvaeConfiguration, false)]
    [Arguments(LarvaeConfiguration, true)]
    public async Task RunSimulation_AfterMigration_ReportsNoEventIssueAndDatesEveryEvent(int configurationId, bool cohorts)
    {
        var result = Run(configurationId, cohorts);

        await Assert.That(result.Information.Any(entry => entry.Name == "PestEventConfigurationIssues")).IsFalse();
        foreach (var row in Rows(configurationId))
        {
            var dated = result.Events.Where(evt => evt.Description == row.Comment).ToList();
            await Assert.That(dated.Count > 0).IsTrue();
            await Assert.That(dated.All(evt => evt.StageKey == row.Stage.ToString())).IsTrue();
            // One date per generation, never the same generation twice.
            await Assert.That(dated.Select(evt => evt.Generation).Distinct().Count()).IsEqualTo(dated.Count);
        }
    }

    /// <summary>Overwintering-stage events belong to generation 0 only; the others repeat for each generation.</summary>
    [Test]
    [Arguments(PupaeConfiguration, "Pupal stage persists through winter.", new[] { 0 })]
    [Arguments(PupaeConfiguration, "End of diapause → first flight.", new[] { 0 })]
    [Arguments(PupaeConfiguration, "Peak of emergence window.", new[] { 0 })]
    [Arguments(PupaeConfiguration, "Use as day 0 for adult within-stage DDs.", new[] { 0, 1, 2 })]
    [Arguments(PupaeConfiguration, "Pre-oviposition complete; oviposition begins.", new[] { 0, 1, 2 })]
    [Arguments(PupaeConfiguration, "~50% of eggs laid (within oviposition).", new[] { 0, 1, 2 })]
    [Arguments(PupaeConfiguration, "Young larvae begin tunneling.", new[] { 1, 2 })]
    [Arguments(PupaeConfiguration, "Main feeding → highest damage risk.", new[] { 1, 2 })]
    [Arguments(PupaeConfiguration, "Mature larvae leave roots to pupate.", new[] { 1, 2 })]
    [Arguments(PupaeConfiguration, "Embryonic development halfway.", new[] { 1, 2 })]
    [Arguments(PupaeConfiguration, "Metamorphosis halfway.", new[] { 1, 2 })]
    [Arguments(LarvaeConfiguration, "Embryonic development halfway.", new[] { 1, 2 })]
    [Arguments(LarvaeConfiguration, "Metamorphosis halfway.", new[] { 0, 1, 2 })]
    [Arguments(LarvaeConfiguration, "Larvae present in soil as winter ends.", new[] { 0 })]
    [Arguments(LarvaeConfiguration, "Newly formed pupae from OW larvae.", new[] { 0, 1, 2 })]
    [Arguments(LarvaeConfiguration, "Adults begin to appear.", new[] { 0, 1, 2 })]
    [Arguments(LarvaeConfiguration, "First trap catches.", new[] { 0, 1, 2 })]
    [Arguments(LarvaeConfiguration, "Main feeding → highest damage risk.", new[] { 1, 2 })]
    public async Task RunSimulation_AfterMigration_DatesEventInExpectedGenerations(
        int configurationId, string comment, int[] expectedGenerations)
    {
        var result = Run(configurationId, cohorts: true);

        var generations = result.Events.Where(evt => evt.Description == comment)
            .Select(evt => evt.Generation!.Value).Order().ToArray();

        await Assert.That(generations.Take(expectedGenerations.Length).SequenceEqual(expectedGenerations)).IsTrue();
        await Assert.That(generations[0]).IsEqualTo(expectedGenerations[0]);
    }

    /// <summary>Within one generation, events follow the stage order, then their degree-days in the stage.</summary>
    [Test]
    [Arguments(PupaeConfiguration, false)]
    [Arguments(PupaeConfiguration, true)]
    [Arguments(LarvaeConfiguration, false)]
    [Arguments(LarvaeConfiguration, true)]
    public async Task RunSimulation_AfterMigration_OrdersEventsByStageAndDegreeDays(int configurationId, bool cohorts)
    {
        var stageRank = Configuration(configurationId).StageOrders.ToDictionary(stage => stage.StageName.ToString(), stage => stage.OrderIndex);
        var rows = Rows(configurationId).ToDictionary(row => row.Comment);
        var result = Run(configurationId, cohorts);

        // A generation runs egg, larvae, pupae, adult; the overwintering stage opens generation 0.
        int Position(DdrpEventDate evt) => stageRank[evt.StageKey!] == 0
            ? -1
            : Array.IndexOf([Stages.Egg, Stages.Larvae, Stages.Pupae, Stages.Adult], evt.StageKey);

        foreach (var generation in result.Events.GroupBy(evt => evt.Generation))
        {
            var expected = generation
                .OrderBy(Position)
                .ThenBy(evt => rows[evt.Description!].DegreeDays)
                .Select(evt => evt.Date)
                .ToList();
            await Assert.That(expected.SequenceEqual(expected.Order())).IsTrue();
        }
    }

    /// <summary>
    /// The overwintering events of configuration 24 keep their meaning: first emergence shortly before the median
    /// emergence, itself the day before the mean date of the first adult day (adult event at 0 DD).
    /// </summary>
    [Test]
    public async Task RunSimulation_OverwinteringPupae_DatesEmergenceEventsAroundTheDistributionMean()
    {
        var result = Run(PupaeConfiguration, cohorts: true);
        DateTimeOffset Date(string comment) => result.Events.Single(evt => evt.Description == comment && evt.Generation == 0).Date;
        double DegreeDaysOn(DateTimeOffset date) => result.Days.Where(day => day.Date <= date).Sum(day => day.DailyDegreeDay);

        var first = Date("End of diapause → first flight.");
        var median = Date("Peak of emergence window.");
        var flight = Date("Use as day 0 for adult within-stage DDs.");

        await Assert.That(first <= median && median < flight).IsTrue();
        await Assert.That((flight - median).TotalDays <= 2).IsTrue();
        // Distribution mean 331 DD (bounds 300-360): the median emergence is dated at about 331 DD since 1 January.
        await Assert.That(Math.Abs(DegreeDaysOn(median) - 331) < 15).IsTrue();
        await Assert.That(DegreeDaysOn(first) >= 300 && DegreeDaysOn(first) <= DegreeDaysOn(median)).IsTrue();
    }

    private static EventRow[] Rows(int configurationId) => configurationId == PupaeConfiguration ? PupaeEvents : LarvaeEvents;

    private static DdrpSimulationOutput Run(int configurationId, bool cohorts)
    {
        var input = new DdrpSimulationInput(14, 47, 0, "en-US", Weather());
        return cohorts
            ? DDRPModelService.RunSimulationWithCohorts(input, new EngineConfiguration(), Configuration(configurationId))
            : DDRPModelService.RunSimulation(input, new EngineConfiguration(), Configuration(configurationId));
    }

    /// <summary>Synthetic daily weather shared with the R-parity harness (columns date, tmin, tmax).</summary>
    private static List<DdrpWeatherDayInput> Weather()
        => File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Reference", "RParity", "weather.csv"))
            .Skip(1)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => line.Split(','))
            .Select(cells =>
            {
                var date = DateOnly.ParseExact(cells[0], "yyyy-MM-dd", CultureInfo.InvariantCulture);
                var tmin = float.Parse(cells[1], CultureInfo.InvariantCulture);
                var tmax = float.Parse(cells[2], CultureInfo.InvariantCulture);
                return new DdrpWeatherDayInput(
                    new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero), tmin, tmax, (tmin + tmax) / 2);
            })
            .ToList();

    /// <summary>Database values of configurations 24 and 33 (engine 34, public model 14) after the migration.</summary>
    private static DdrpConfiguration Configuration(int configurationId)
    {
        var pupae = configurationId == PupaeConfiguration;
        StageKind[] stages = pupae
            ? [StageKind.OverwinteringPupae, StageKind.Adult, StageKind.Egg, StageKind.Larvae, StageKind.Pupae]
            : [StageKind.OverwinteringLarvae, StageKind.Pupae, StageKind.Adult, StageKind.Egg, StageKind.Larvae];
        return new DdrpConfiguration
        {
            Id = configurationId,
            DDCalculationType = "SingleSine",
            LowerDevelopmentThreshold = 3,
            UpperDevelopmentThreshold = 30,
            StartDate = "01/01",
            OverwinteringStage = stages[0],
            OverwinteringPupaeDD = pupae ? 326 : null,
            OverwinteringLarvaeDD = pupae ? null : 300,
            EggDD = 106,
            LarvaeDD = 511,
            PupaeDD = 333,
            AdultDD = 259,
            AdultPreOvipositionDD = 101,
            AdultOvipositionPeakDD = 29.5,
            AdultOvipositionPeakPercentage = 0.5,
            EmergenceDistributionMean = pupae ? 331 : 319,
            EmergenceDistributionVar = 49,
            EmergenceDistributionLowerBound = pupae ? 300 : 270,
            EmergenceDistributionUpperBound = pupae ? 360 : 368,
            EmergenceDistributionShape = "normal",
            StageOrders = stages.Select((stage, index) => new StageOrder { StageName = stage, OrderIndex = index }).ToList(),
            PestEvents = Rows(configurationId).Select(row => new PestEvent
            {
                Id = row.Id,
                DegreeDayConfigurationId = configurationId,
                StageName = row.Stage,
                StageEventDD = row.DegreeDays,
                IsOverwinterEvent = row.IsOverwinter,
                StageEventEn = row.Label,
                CommentsEn = row.Comment
            }).ToList()
        };
    }
}
