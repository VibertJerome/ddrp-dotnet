using System.Globalization;
using DDRP.Engine.Simulation;
using DDRP.Engine.Species;
using DDRP.EF.Model;

namespace DDRP.UnitTests.Engine.Species;

/// <summary>
/// Verifies the pest events of Grapholita funebrana (DDRP configuration 26, public model 20) after migration
/// <c>20261203115000_RecalibrateGrapholitaFunebranaPestEvents</c>: every event follows the R ddrp_v3 rule
/// (degree-days since the start of its stage, fraction of the overwintering stage) and is dated once per generation.
/// The migration also gives the configuration its emergence distribution (normal, mean 150 DD, variance 3600 DD²,
/// bounds 80-280 DD) and sets the overwintering stage to the 150 DD median.
/// </summary>
public sealed class GrapholitaFunebranaEventCalibrationTests
{
    private const double OverwinteringAdultDD = 150, EggDD = 75, LarvaeDD = 175, PupaeDD = 146, AdultDD = 277;

    /// <summary>Placeholder identifier of the row inserted by the migration (identity value assigned by the database).</summary>
    private const int NewAdultEventId = 9001;

    /// <summary>The configuration has no unreachable event.</summary>
    [Test]
    public async Task Configuration_AfterMigration_HasNoPestEventIssue()
    {
        var issues = new DDRPModel(Configuration()).GetPestEventConfigurationIssues();

        await Assert.That(issues).IsEmpty();
    }

    /// <summary>The simulation output carries no <c>PestEventConfigurationIssues</c> information entry.</summary>
    [Test]
    public async Task RunSimulation_SyntheticWeather_ReportsNoPestEventConfigurationIssues()
    {
        var result = Run();

        await Assert.That(result.Information.Any(entry => entry.Name == "PestEventConfigurationIssues")).IsFalse();
    }

    /// <summary>Events stay within their stage: degree-days never exceed the stage duration, fractions never exceed 1.</summary>
    [Test]
    public async Task Configuration_AfterMigration_KeepsEventsWithinTheirStage()
    {
        var durations = new Dictionary<StageKind, double>
        {
            [StageKind.OverwinteringAdult] = 1, [StageKind.Egg] = EggDD, [StageKind.Larvae] = LarvaeDD,
            [StageKind.Pupae] = PupaeDD, [StageKind.Adult] = AdultDD
        };

        var events = Configuration().PestEvents;

        await Assert.That(events.Count).IsEqualTo(9);
        await Assert.That(events.All(evt => evt.StageEventDD >= 0 && evt.StageEventDD <= durations[evt.StageName])).IsTrue();
        await Assert.That(events.Count(evt => evt.IsOverwinterEvent == true)).IsEqualTo(2);
        await Assert.That(events.All(evt => (evt.IsOverwinterEvent == true) == (evt.StageName == StageKind.OverwinteringAdult))).IsTrue();
    }

    /// <summary>
    /// The overwintering generation has two events, both in the overwintering stage: the first male catch at 30 DD
    /// (0.2 x 150 DD) and 50 % adult emergence at the end of the stage (150 DD).
    /// </summary>
    [Test]
    public async Task RunSimulation_OverwinteringGeneration_DatesFirstCatchThenMedianEmergence()
    {
        var result = Run();

        var generationZero = result.Events.Where(evt => evt.Generation == 0).ToList();
        await Assert.That(generationZero.Count).IsEqualTo(2);
        await Assert.That(generationZero.All(evt => evt.StageKey == Stages.OverwinteringAdult)).IsTrue();
        await Assert.That(result.Events.Count(evt => evt.StageKey == Stages.OverwinteringAdult)).IsEqualTo(2);
        await Assert.That(Math.Abs(generationZero[0].DegreeDays!.Value - 30) < 1e-9).IsTrue();
        await Assert.That(generationZero[0].Date).IsEqualTo(Day(4, 7));
        await Assert.That(Math.Abs(generationZero[1].DegreeDays!.Value - 150) < 1e-9).IsTrue();
        await Assert.That(generationZero[1].Date).IsEqualTo(Day(5, 6));
    }

    /// <summary>
    /// With the emergence distribution the cohort simulation runs: the first catch keeps its date and 50 % emergence
    /// is the weighted mean of the cohort emergence dates, one day after the median trajectory.
    /// </summary>
    [Test]
    public async Task RunSimulationWithCohorts_OverwinteringGeneration_DatesMeanEmergence()
    {
        var result = DDRPModelService.RunSimulationWithCohorts(
            new DdrpSimulationInput(20, 44, 4.9, "en-GB", Weather()), new EngineConfiguration(), Configuration());

        var generationZero = result.Events.Where(evt => evt.Generation == 0).ToList();
        await Assert.That(result.Information.Any(entry => entry.Name == "PestEventConfigurationIssues")).IsFalse();
        await Assert.That(generationZero.Select(evt => evt.Date).SequenceEqual([Day(4, 7), Day(5, 7)])).IsTrue();
    }

    /// <summary>Each stage event is dated once per generation, in its own stage, for every generation of the season.</summary>
    [Test]
    [Arguments(Stages.Egg, 37.5, 3)]
    [Arguments(Stages.Egg, 75d, 3)]
    [Arguments(Stages.Larvae, 87.5, 3)]
    [Arguments(Stages.Larvae, 175d, 3)]
    [Arguments(Stages.Pupae, 73d, 3)]
    [Arguments(Stages.Pupae, 146d, 2)]
    [Arguments(Stages.Adult, 35d, 2)]
    public async Task RunSimulation_StageEvent_IsReachedOncePerGeneration(string stageKey, double degreeDays, int generations)
    {
        var result = Run();

        var occurrences = result.Events.Where(evt => evt.StageKey == stageKey && evt.DegreeDays == degreeDays).ToList();
        await Assert.That(occurrences.Select(evt => evt.Generation!.Value).SequenceEqual(Enumerable.Range(1, generations))).IsTrue();
        await Assert.That(occurrences.Select(evt => evt.Date).SequenceEqual(occurrences.Select(evt => evt.Date).Order())).IsTrue();
    }

    /// <summary>
    /// Reference dates on the synthetic weather of the R parity harness: within a generation the events follow the
    /// stage order (mid-egg, hatch, mid-larval, pupation, mid-pupal, adult emergence, first eggs). The third generation
    /// stops in its pupal stage.
    /// </summary>
    [Test]
    [Arguments(1, new[] { "05-11", "05-16", "05-27", "06-05", "06-12", "06-19", "06-21" })]
    [Arguments(2, new[] { "07-14", "07-16", "07-21", "07-28", "08-03", "08-08", "08-11" })]
    [Arguments(3, new[] { "09-06", "09-10", "09-20", "10-06", "10-26" })]
    public async Task RunSimulation_SummerGeneration_FollowsTheStageOrder(int generation, string[] expectedDays)
    {
        (string?, double?)[] expectedEvents =
        [
            (Stages.Egg, 37.5), (Stages.Egg, 75), (Stages.Larvae, 87.5), (Stages.Larvae, 175),
            (Stages.Pupae, 73), (Stages.Pupae, 146), (Stages.Adult, 35)
        ];

        var events = Run().Events.Where(evt => evt.Generation == generation).ToList();

        await Assert.That(events.Select(evt => (evt.StageKey, evt.DegreeDays))
            .SequenceEqual(expectedEvents.Take(expectedDays.Length))).IsTrue();
        await Assert.That(events.Select(evt => evt.Date.ToString("MM-dd", CultureInfo.InvariantCulture))
            .SequenceEqual(expectedDays)).IsTrue();
    }

    private static DateTimeOffset Day(int month, int day) => new(2023, month, day, 0, 0, 0, TimeSpan.Zero);

    private static DdrpSimulationOutput Run()
        => DDRPModelService.RunSimulation(
            new DdrpSimulationInput(20, 44, 4.9, "en-GB", Weather()), new EngineConfiguration(), Configuration());

    /// <summary>Synthetic year of the R parity harness (date, tmin, tmax), copied next to the test assembly.</summary>
    private static List<DdrpWeatherDayInput> Weather()
        => File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Reference", "RParity", "weather.csv"))
            .Skip(1)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line => line.Split(','))
            .Select(cells =>
            {
                var date = DateTime.ParseExact(cells[0], "yyyy-MM-dd", CultureInfo.InvariantCulture);
                var tmin = float.Parse(cells[1], CultureInfo.InvariantCulture);
                var tmax = float.Parse(cells[2], CultureInfo.InvariantCulture);
                return new DdrpWeatherDayInput(new DateTimeOffset(date, TimeSpan.Zero), tmin, tmax, (tmin + tmax) / 2);
            })
            .ToList();

    /// <summary>Database values of configuration 26 after the migration (thresholds and the egg to adult stage durations are unchanged).</summary>
    private static DdrpConfiguration Configuration() => new()
    {
        Id = 26,
        DDCalculationType = "SingleSine",
        LowerDevelopmentThreshold = 10,
        UpperDevelopmentThreshold = 30,
        StartDate = "01/01",
        OverwinteringStage = StageKind.OverwinteringAdult,
        OverwinteringAdultDD = OverwinteringAdultDD,
        EggDD = EggDD,
        LarvaeDD = LarvaeDD,
        PupaeDD = PupaeDD,
        AdultDD = AdultDD,
        AdultPreOvipositionDD = 35,
        AdultOvipositionPeakDD = 115,
        AdultOvipositionPeakPercentage = 0.5,
        EmergenceDistributionMean = 150,
        EmergenceDistributionVar = 3600,
        EmergenceDistributionLowerBound = 80,
        EmergenceDistributionUpperBound = 280,
        EmergenceDistributionShape = "normal",
        StageOrders = new[] { StageKind.OverwinteringAdult, StageKind.Egg, StageKind.Larvae, StageKind.Pupae, StageKind.Adult }
            .Select((stage, index) => new StageOrder { StageName = stage, OrderIndex = index }).ToList(),
        PestEvents =
        [
            Event(131, StageKind.Egg, 37.5, "Mid-development / ~50 % hatch"),
            Event(132, StageKind.Egg, 75, "100 % hatch → larval entry"),
            Event(133, StageKind.Larvae, 87.5, "Mid-larval (≈ 50 % developed)"),
            Event(134, StageKind.Larvae, 175, "100 % larval → pupal transition"),
            Event(135, StageKind.Pupae, 73, "Mid-pupal (≈ 50 % developed)"),
            Event(136, StageKind.Pupae, 146, "100 % pupal → adult emergence"),
            Event(137, StageKind.OverwinteringAdult, 0.2, "First male catch in traps", isOverwinterEvent: true),
            Event(138, StageKind.OverwinteringAdult, 1, "50 % adult emergence", isOverwinterEvent: true),
            Event(NewAdultEventId, StageKind.Adult, 35, "First eggs (end of pre-oviposition)")
        ]
    };

    private static PestEvent Event(int id, StageKind stage, double degreeDays, string label, bool isOverwinterEvent = false) => new()
    {
        Id = id, DegreeDayConfigurationId = 26, StageName = stage, StageEventDD = degreeDays,
        StageEventEn = label, IsOverwinterEvent = isOverwinterEvent
    };
}
