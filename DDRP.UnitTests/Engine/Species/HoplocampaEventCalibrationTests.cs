using System.Globalization;
using DDRP.Engine.Maps;
using DDRP.Engine.Simulation;
using DDRP.Engine.Species;
using DDRP.EF.Model;

namespace DDRP.UnitTests.Engine.Species;

/// <summary>
/// Verifies Hoplocampa flava (DDRP configuration 29, public model 35) after migration
/// <c>20261203121000_RecalibrateHoplocampaPestEvents</c>: the overwintering stage carries the whole post-diapause
/// development (first adults at 200 degree-days above 4 °C from 1 January, air temperature; Nježić 2017), every event
/// follows the R ddrp_v3 rule and the cycle stops at the larvae of the year (univoltine species).
/// </summary>
public sealed class HoplocampaEventCalibrationTests
{
    /// <summary>First adult catch in Nježić (2017): mean and standard deviation over 2012-2016.</summary>
    private const double EmergenceDD = 200, EmergenceSD = 14;

    private const double PupaeDD = 0, AdultDD = 110, EggDD = 80, LarvaeDD = 390;

    /// <summary>Events in the order of the life cycle: stage, degree-days and generation.</summary>
    private const string ExpectedSequence = "OverwinteringLarvae:172:0;OverwinteringLarvae:200:0;Adult:20:0;Adult:50:0;Larvae:390:1";

    /// <summary>The configuration has no unreachable event.</summary>
    [Test]
    public async Task Configuration_AfterMigration_HasNoPestEventIssue()
    {
        var issues = new DDRPModel(Configuration(), null).GetPestEventConfigurationIssues();

        await Assert.That(issues).IsEmpty();
    }

    /// <summary>
    /// The stage duration, the emergence distribution and the trap placement reproduce the values of Nježić (2017): mean
    /// 200 DD, standard deviation 14 DD, bounds at about two standard deviations, traps two standard deviations before
    /// the mean emergence.
    /// </summary>
    [Test]
    public async Task Configuration_AfterMigration_ReproducesNjezicEmergence()
    {
        var config = Configuration();
        var events = config.PestEvents;

        await Assert.That(config.OverwinteringLarvaeDD!.Value).IsEqualTo(EmergenceDD);
        await Assert.That(config.EmergenceDistributionMean!.Value).IsEqualTo(EmergenceDD);
        await Assert.That(Math.Sqrt(config.EmergenceDistributionVar!.Value)).IsEqualTo(EmergenceSD);
        await Assert.That(config.EmergenceDistributionLowerBound!.Value).IsBetween(EmergenceDD - 2.2 * EmergenceSD, EmergenceDD - 2 * EmergenceSD);
        await Assert.That(config.EmergenceDistributionUpperBound!.Value).IsBetween(EmergenceDD + 2 * EmergenceSD, EmergenceDD + 2.2 * EmergenceSD);
        await Assert.That(events.Single(evt => evt.Id == 147).StageEventDD).IsEqualTo(1);
        await Assert.That(events.Single(evt => evt.Id == 146).StageEventDD * EmergenceDD).IsEqualTo(EmergenceDD - 2 * EmergenceSD).Within(0.5);
        await Assert.That(events.Where(evt => evt.IsOverwinterEvent == true).All(evt => evt.StageName == StageKind.OverwinteringLarvae)).IsTrue();
        await Assert.That(events.Where(evt => evt.IsOverwinterEvent != true).Select(evt => evt.StageName).Distinct().Order())
            .IsEquivalentTo(new[] { StageKind.Larvae, StageKind.Adult }.Order());
        await Assert.That(events.Single(evt => evt.Id == 148).StageEventDD).IsEqualTo(config.AdultPreOvipositionDD!.Value);
        await Assert.That(events.Single(evt => evt.Id == 150).StageEventDD).IsEqualTo(config.LarvaeDD!.Value);
    }

    /// <summary>
    /// Both simulation paths now describe the same model: same events, in the order of the life cycle, once each, with
    /// no second generation, and no configuration issue. Reference dates on the synthetic weather.
    /// </summary>
    [Test]
    [Arguments(false, "04-05;04-09;04-12;04-15;05-29")]
    [Arguments(true, "04-05;04-09;04-12;04-15;05-29")]
    public async Task RunSimulation_SyntheticWeather_DatesEachEventOnceInLifeCycleOrder(bool withCohorts, string expectedDays)
    {
        var result = withCohorts
            ? DDRPModelService.RunSimulationWithCohorts(Input(), new EngineConfiguration(), Configuration())
            : DDRPModelService.RunSimulation(Input(), new EngineConfiguration(), Configuration());

        var events = result.Events.OrderBy(evt => evt.Date).ThenBy(evt => evt.DegreeDays).ToList();
        await Assert.That(result.Information.Any(entry => entry.Name == "PestEventConfigurationIssues")).IsFalse();
        await Assert.That(string.Join(";", events.Select(evt =>
            string.Create(CultureInfo.InvariantCulture, $"{evt.StageKey}:{evt.DegreeDays}:{evt.Generation}")))).IsEqualTo(ExpectedSequence);
        await Assert.That(string.Join(";", events.Select(evt => evt.Date.ToString("MM-dd", CultureInfo.InvariantCulture))))
            .IsEqualTo(expectedDays);
    }

    /// <summary>
    /// The nominal trajectory becomes adult on the first day at or above 200 cumulative degree-days, reaches each event
    /// in the stage of the event and stops at the larvae of generation 1 (obligate diapause).
    /// </summary>
    [Test]
    public async Task RunModelForCohort_NominalTrajectory_EmergesAtNjezicTemperatureSum()
    {
        var config = Configuration();
        var model = new DDRPModel(config, null, numCohorts: 1);
        var input = Input();
        var cell = new GeoHashService().Encode(input.Latitude, input.Longitude, 5).ToString()!;
        model.AddLocation(cell);
        foreach (var day in input.Weather)
            model.AddClimateData(cell, DateOnly.FromDateTime(day.Date.Date), day.TemperatureMaximale, day.TemperatureMinimale);

        model.RunModelForCohort(0, [EmergenceDD, PupaeDD, AdultDD, EggDD, LarvaeDD]);

        var state = model.GetLocationResults(cell, 0);
        var days = state.DailyResults;
        var stageOrder = model.SpeciesParams.StageOrder;
        var reached = state.ReachedEvents.OrderBy(entry => entry.Value).ToList();
        await Assert.That(reached.Count).IsEqualTo(5);
        foreach (var (occurrence, date) in reached)
        {
            // Events are tested before the stage progression of the day: the stage is the one recorded the day before.
            var index = days.FindIndex(day => day.Date == date);
            var stage = index == 0 ? 1 : days[index - 1].LifeStage;
            await Assert.That(stageOrder[stage - 1]).IsEqualTo(occurrence.Event.StageKey);
        }

        var emergence = reached.Single(entry => entry.Key.Event.Label == "First adult emergence").Value;
        await Assert.That(days.Single(day => day.Date == emergence).DdTotal).IsBetween(EmergenceDD, EmergenceDD + 15);
        await Assert.That(days.Max(day => day.NumGen)).IsEqualTo(1);
        await Assert.That(stageOrder[days[^1].LifeStage - 1]).IsEqualTo(Stages.Larvae);
    }

    /// <summary>
    /// The species labels of <c>20261207160000_SetHoplocampaStageLabels</c> replace the default names of the
    /// overwintering stage and of the zero-duration pupal stage in the localized outputs; the other stages keep the
    /// engine defaults and the stage keys are unchanged.
    /// </summary>
    [Test]
    [Arguments("fr-FR", "Larve hivernante et nymphose", "Émergence des adultes", "Adulte", "Œuf", "Larve")]
    [Arguments("en-GB", "Overwintering larva and pupation", "Adult emergence", "Adult", "Egg", "Larvae")]
    public async Task RunSimulation_SpeciesStageLabels_ReplaceDefaultNames(
        string culture, string overwinteringLabel, string pupaeLabel, string adultLabel, string eggLabel, string larvaeLabel)
    {
        var result = DDRPModelService.RunSimulation(Input(culture), new EngineConfiguration(), Configuration());

        var stages = result.Days.Select(day => day.Stage).ToHashSet();
        await Assert.That(stages.SetEquals([overwinteringLabel, pupaeLabel, adultLabel, eggLabel, larvaeLabel])).IsTrue();

        (string Key, string Label)[] expected =
        [
            (Stages.OverwinteringLarvae, overwinteringLabel), (Stages.Pupae, pupaeLabel), (Stages.Adult, adultLabel),
            (Stages.Egg, eggLabel), (Stages.Larvae, larvaeLabel)
        ];
        var cohortDays = result.CohortDays!;
        foreach (var (key, label) in expected)
        {
            await Assert.That(cohortDays.Any(day => day.StageKey == key)).IsTrue();
            await Assert.That(cohortDays.Where(day => day.StageKey == key).All(day => day.Stage == label)).IsTrue();
        }
    }

    /// <summary>Synthetic year of the R parity harness (date, tmin, tmax), copied next to the test assembly.</summary>
    private static DdrpSimulationInput Input(string culture = "en-GB")
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Reference", "RParity", "weather.csv");
        var weather = File.ReadLines(path).Skip(1).Where(line => !string.IsNullOrWhiteSpace(line)).Select(line =>
        {
            var row = line.Split(',');
            var date = DateOnly.ParseExact(row[0], "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var (tmin, tmax) = (float.Parse(row[1], CultureInfo.InvariantCulture), float.Parse(row[2], CultureInfo.InvariantCulture));
            return new DdrpWeatherDayInput(
                new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero), tmin, tmax, (tmin + tmax) / 2);
        }).ToList();

        return new DdrpSimulationInput(35, 44, 4, culture, weather);
    }

    /// <summary>Database values of configuration 29 after the migration.</summary>
    private static DdrpConfiguration Configuration() => new()
    {
        Id = 29,
        DDCalculationType = "SingleSine",
        LowerDevelopmentThreshold = 4,
        UpperDevelopmentThreshold = 30,
        StartDate = "01/01",
        OverwinteringStage = StageKind.OverwinteringLarvae,
        OverwinteringLarvaeDD = EmergenceDD,
        EggDD = EggDD,
        LarvaeDD = LarvaeDD,
        PupaeDD = PupaeDD,
        AdultDD = AdultDD,
        AdultPreOvipositionDD = 20,
        AdultOvipositionPeakDD = 50,
        AdultOvipositionPeakPercentage = 0.45,
        EmergenceDistributionMean = EmergenceDD,
        EmergenceDistributionVar = 196,
        EmergenceDistributionLowerBound = 170,
        EmergenceDistributionUpperBound = 230,
        EmergenceDistributionShape = "lognormal",
        ObligateDiapause = true,
        PemNumGens = 1,
        StageOrders =
        [
            // Species labels of 20261207160000_SetHoplocampaStageLabels.
            new StageOrder
            {
                StageName = StageKind.OverwinteringLarvae, OrderIndex = 0,
                StageLabelFr = "Larve hivernante et nymphose", StageLabelEn = "Overwintering larva and pupation"
            },
            new StageOrder
            {
                StageName = StageKind.Pupae, OrderIndex = 1, StageLabelFr = "Émergence des adultes", StageLabelEn = "Adult emergence"
            },
            new StageOrder { StageName = StageKind.Adult, OrderIndex = 2 },
            new StageOrder { StageName = StageKind.Egg, OrderIndex = 3 },
            new StageOrder { StageName = StageKind.Larvae, OrderIndex = 4 }
        ],
        PestEvents =
        [
            Event(146, StageKind.OverwinteringLarvae, 0.86, "Trap placement", isOverwinterEvent: true),
            Event(147, StageKind.OverwinteringLarvae, 1, "First adult emergence", isOverwinterEvent: true),
            Event(148, StageKind.Adult, 20, "Start oviposition"),
            Event(149, StageKind.Adult, 50, "Peak oviposition"),
            Event(150, StageKind.Larvae, 390, "Larval fruit exit")
        ]
    };

    private static PestEvent Event(int id, StageKind stage, double degreeDays, string label, bool isOverwinterEvent = false) => new()
    {
        Id = id, DegreeDayConfigurationId = 29, StageName = stage, StageEventDD = degreeDays,
        StageEventEn = label, IsOverwinterEvent = isOverwinterEvent
    };
}
