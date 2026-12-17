using System.Globalization;
using DDRP.Engine.Maps;
using DDRP.Engine.Simulation;
using DDRP.Engine.Species;
using DDRP.EF.Model;

namespace DDRP.UnitTests.Engine.Species;

/// <summary>
/// Verifies Aphis spiraecola (DDRP configuration 20, public PMFL model 31) after the migration
/// <c>RecalibrateAphisSpiraecolaPestEvents</c>: stage durations refitted on the raw development tables (larvae
/// 107.5 DD, adult 64 DD above 7.2 °C), a usable emergence distribution, and events expressed in degree-days since
/// the start of their stage (fraction of the stage for the overwintering adults), reached once per generation.
/// </summary>
public sealed class AphisSpiraecolaEventCalibrationTests
{
    private const double BaseTemperature = 7.2;
    private const double MeanOverwinteringDD = 107.5;
    private const double LarvaeDD = 107.5;
    private const double AdultDD = 64;
    private const double FirstLarvipositionDD = 8;

    /// <summary>
    /// Nymphal development on citrus, forced to 7.2 °C: Satar and Uygun (2008, Washington navel, birth to adult moult)
    /// and Komazaki (1982, Citrus unshiu, birth to first larviposition, linear range up to 27.2 °C) both give the
    /// 107.5 DD of the larval stage within 0.5 DD.
    /// </summary>
    [Test]
    [Arguments(new[] { 15, 17.5, 20, 25 }, new[] { 12.1, 11.7, 9.1, 5.8 }, 107.9)]
    [Arguments(new[] { 14.7, 19.5, 25.1, 27.2 }, new[] { 14.95, 9.59, 5.56, 5.5 }, 107.4)]
    public async Task LarvaeDD_CitrusDevelopmentTables_GiveTheStageDuration(double[] temperatures, double[] days, double expected)
    {
        // Regression through the forced threshold of rate (1/days) on (temperature - threshold): DD = 1 / slope.
        var slope = temperatures.Zip(days, (t, d) => (t - BaseTemperature) / d).Sum()
            / temperatures.Sum(t => (t - BaseTemperature) * (t - BaseTemperature));

        await Assert.That(1 / slope).IsEqualTo(expected).Within(0.05);
        await Assert.That(1 / slope).IsEqualTo(LarvaeDD).Within(0.5);
    }

    /// <summary>
    /// The adult stage ends at the mean birth of the next generation: mean generation time (ln R0 / rm) minus the
    /// development time, in degree-days above 7.2 °C, averaged over the citrus tables of Komazaki (1982) and Satar
    /// and Uygun (2008).
    /// </summary>
    [Test]
    public async Task AdultDD_CitrusGenerationTimes_GiveTheStageDuration()
    {
        // Komazaki 1982, Table 3 (linear range): temperature, mean generation time, pre-reproductive period (days).
        (double T, double Generation, double Development)[] komazaki =
            [(14.7, 22.08, 14.95), (19.5, 14.84, 9.59), (25.1, 8.21, 5.56), (27.2, 7.39, 5.5)];
        // Satar and Uygun 2008, Tables 2 and 4 (Washington navel): temperature, R0, rm, development time (days).
        (double T, double R0, double Rm, double Development)[] satar =
            [(15, 25.2, 0.1551, 12.1), (17.5, 22.9, 0.1675, 11.7), (20, 34.1, 0.2245, 9.1), (25, 21.6, 0.2891, 5.8)];

        var values = komazaki.Select(row => (row.T - BaseTemperature) * (row.Generation - row.Development))
            .Concat(satar.Select(row => (row.T - BaseTemperature) * (Math.Log(row.R0) / row.Rm - row.Development)))
            .ToList();

        await Assert.That(values.Average()).IsEqualTo(AdultDD).Within(0.5);
    }

    /// <summary>No event is reported as unreachable.</summary>
    [Test]
    public async Task RunSimulation_RecalibratedEvents_ReportNoConfigurationIssue()
    {
        var config = Configuration();

        var result = DDRPModelService.RunSimulation(Input(), new EngineConfiguration(), config);

        await Assert.That(new DDRPModel(config, null).GetPestEventConfigurationIssues()).IsEmpty();
        await Assert.That(result.Information.Any(entry => entry.Name == "PestEventConfigurationIssues")).IsFalse();
    }

    /// <summary>The values stored before the migration that exceed their stage are reported by the engine.</summary>
    [Test]
    [Arguments(StageKind.OverwinteringAdult, 108d)]
    [Arguments(StageKind.Larvae, 136d)]
    [Arguments(StageKind.Adult, 244d)]
    public async Task GetPestEventConfigurationIssues_PreviousCumulativeValue_IsReported(StageKind stage, double degreeDays)
    {
        var config = Configuration();
        config.PestEvents = [new PestEvent { StageName = stage, StageEventDD = degreeDays, StageEventEn = "Previous" }];

        await Assert.That(new DDRPModel(config, null).GetPestEventConfigurationIssues().Count).IsEqualTo(1);
    }

    /// <summary>
    /// Each stage has one event: the end of the overwintering stage (fraction 1), the end of the larval stage and the
    /// first larviposition early in the adult stage. Only the overwintering one is flagged as such.
    /// </summary>
    [Test]
    public async Task Configuration_RecalibratedEvents_StayWithinTheirStage()
    {
        var config = Configuration();

        await Assert.That(config.PestEvents.Count).IsEqualTo(3);
        await Assert.That(Event(config, StageKind.OverwinteringAdult).StageEventDD).IsEqualTo(1);
        await Assert.That(Event(config, StageKind.Larvae).StageEventDD).IsEqualTo(config.LarvaeDD!.Value);
        await Assert.That(Event(config, StageKind.Adult).StageEventDD).IsEqualTo(FirstLarvipositionDD);
        await Assert.That(config.PestEvents.Single(evt => evt.IsOverwinterEvent == true).StageName)
            .IsEqualTo(StageKind.OverwinteringAdult);
    }

    /// <summary>
    /// The emergence distribution is usable: the cohort simulation runs (it threw with the former "SkewedNormal"
    /// shape) and dates the overwintering event once, for generation 0, on the date of the mean cohort.
    /// </summary>
    [Test]
    public async Task RunSimulationWithCohorts_NormalDistribution_DatesTheOverwinteringEventOnce()
    {
        var cohorts = DDRPModelService.RunSimulationWithCohorts(Input(), new EngineConfiguration(), Configuration());
        var nominal = DDRPModelService.RunSimulation(Input(), new EngineConfiguration(), Configuration());

        var overwintering = cohorts.Events.Single(evt => evt.StageKey == Stages.OverwinteringAdult);
        await Assert.That(overwintering.Generation).IsEqualTo(0);
        await Assert.That(overwintering.DegreeDays!.Value).IsEqualTo(MeanOverwinteringDD).Within(1e-9);
        var nominalDate = nominal.Events.Single(evt => evt.StageKey == Stages.OverwinteringAdult).Date;
        await Assert.That(Math.Abs((overwintering.Date - nominalDate).TotalDays)).IsLessThanOrEqualTo(1);
    }

    /// <summary>
    /// On the synthetic weather the overwintering event is dated once, for generation 0, and the larval and adult
    /// events once per generation, in the order of the life cycle. A generation lasts 171.5 DD: the year holds at
    /// least twelve of them (six with the former 395 DD).
    /// </summary>
    [Test]
    public async Task RunSimulation_RecalibratedEvents_AreReachedOncePerGenerationInStageOrder()
    {
        var result = DDRPModelService.RunSimulation(Input(), new EngineConfiguration(), Configuration());

        var events = result.Events.OrderBy(evt => evt.Date).ThenBy(evt => evt.Generation).ToList();
        var adults = events.Where(evt => evt.StageKey == Stages.Larvae).ToList();
        var larvipositions = events.Where(evt => evt.StageKey == Stages.Adult).ToList();
        await Assert.That($"{events[0].StageKey}{events[0].Generation}").IsEqualTo("OverwinteringAdult0");
        await Assert.That(adults.Count).IsGreaterThanOrEqualTo(12);
        await Assert.That(adults.Select(evt => evt.Generation!.Value).SequenceEqual(Enumerable.Range(1, adults.Count))).IsTrue();
        await Assert.That(larvipositions.Select(evt => evt.Generation!.Value)
            .SequenceEqual(Enumerable.Range(1, larvipositions.Count))).IsTrue();
        await Assert.That(adults.All(evt => evt.DegreeDays == LarvaeDD)).IsTrue();
        await Assert.That(larvipositions.All(evt => evt.DegreeDays == FirstLarvipositionDD)).IsTrue();
        await Assert.That(adults.Zip(larvipositions).All(pair => pair.First.Date < pair.Second.Date)).IsTrue();
    }

    /// <summary>Reference dates on the synthetic weather.</summary>
    [Test]
    [Arguments(Stages.OverwinteringAdult, 0, "2023-04-13")]
    [Arguments(Stages.Larvae, 1, "2023-04-30")]
    [Arguments(Stages.Adult, 1, "2023-05-01")]
    [Arguments(Stages.Larvae, 2, "2023-05-18")]
    [Arguments(Stages.Adult, 2, "2023-05-19")]
    [Arguments(Stages.Larvae, 3, "2023-06-02")]
    public async Task RunSimulation_SyntheticWeather_DatesEventInItsStage(string stageKey, int generation, string expectedDate)
    {
        var result = DDRPModelService.RunSimulation(Input(), new EngineConfiguration(), Configuration());

        var reached = result.Events.Single(evt => evt.StageKey == stageKey && evt.Generation == generation);
        await Assert.That(reached.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).IsEqualTo(expectedDate);
    }

    /// <summary>The mean cohort reaches each event while it is in the stage and the generation of the event.</summary>
    [Test]
    public async Task RunModelForCohort_RecalibratedEvents_AreReachedInTheirStage()
    {
        var config = Configuration();
        var model = new DDRPModel(config, null, numCohorts: 1);
        var input = Input();
        var cell = new GeoHashService().Encode(input.Latitude, input.Longitude, 5).ToString()!;
        model.AddLocation(cell);
        foreach (var day in input.Weather)
            model.AddClimateData(cell, DateOnly.FromDateTime(day.Date.Date), day.TemperatureMaximale, day.TemperatureMinimale);

        model.RunModelForCohort(0, [MeanOverwinteringDD, LarvaeDD, AdultDD]);

        var state = model.GetLocationResults(cell, 0);
        var days = state.DailyResults;
        await Assert.That(state.ReachedEvents.Count).IsGreaterThanOrEqualTo(25);
        foreach (var (occurrence, date) in state.ReachedEvents)
        {
            // Events are tested before the stage progression of the day: the stage is the one recorded the day before.
            var previousDay = days.Single(day => day.Date == date.AddDays(-1));
            await Assert.That(model.SpeciesParams.StageOrder[previousDay.LifeStage - 1]).IsEqualTo(occurrence.Event.StageKey);
            await Assert.That(previousDay.NumGen).IsEqualTo(occurrence.Generation);
        }
    }

    /// <summary>Returns the event of the given stage.</summary>
    private static PestEvent Event(DdrpConfiguration config, StageKind stage) =>
        config.PestEvents.Single(evt => evt.StageName == stage);

    /// <summary>
    /// The species labels of <c>20261207162000_SetAphisSpiraecolaStageLabels</c> replace the default stage names in the localized outputs;
    /// the stage keys are unchanged.
    /// </summary>
    [Test]
    [Arguments("fr-FR", "Femelles hivernantes", "Larves", "Femelles vivipares")]
    [Arguments("en-GB", "Overwintering females", "Nymphs", "Viviparous females")]
    public async Task RunSimulation_SpeciesStageLabels_ReplaceDefaultNames(string culture, string overwinteringLabel, string larvaeLabel, string adultLabel)
    {
        var result = DDRPModelService.RunSimulation(Input(culture), new EngineConfiguration(), Configuration());

        (string Key, string Label)[] expected =
        [
            (Stages.OverwinteringAdult, overwinteringLabel), (Stages.Larvae, larvaeLabel), (Stages.Adult, adultLabel)
        ];
        await Assert.That(result.Days.Select(day => day.Stage).ToHashSet().SetEquals(expected.Select(stage => stage.Label))).IsTrue();
        var cohortDays = result.CohortDays!;
        foreach (var (key, label) in expected)
        {
            await Assert.That(cohortDays.Any(day => day.StageKey == key)).IsTrue();
            await Assert.That(cohortDays.Where(day => day.StageKey == key).All(day => day.Stage == label)).IsTrue();
        }
    }

    /// <summary>Synthetic R-parity weather: one warm calendar year.</summary>
    private static DdrpSimulationInput Input(string culture = "en-US")
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Reference", "RParity", "weather.csv");
        var weather = File.ReadLines(path).Skip(1).Where(line => line.Length > 0).Select(line =>
        {
            var row = line.Split(',');
            var date = DateOnly.ParseExact(row[0], "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var (tmin, tmax) = (float.Parse(row[1], CultureInfo.InvariantCulture), float.Parse(row[2], CultureInfo.InvariantCulture));
            return new DdrpWeatherDayInput(
                new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero), tmin, tmax, (tmin + tmax) / 2);
        }).ToList();

        return new DdrpSimulationInput(31, 44, 4, culture, weather);
    }

    /// <summary>Database values of configuration 20 after the migration <c>RecalibrateAphisSpiraecolaPestEvents</c>.</summary>
    private static DdrpConfiguration Configuration() => new()
    {
        Id = 20,
        DDCalculationType = "SingleSine",
        LowerDevelopmentThreshold = BaseTemperature,
        UpperDevelopmentThreshold = 35,
        OverwinteringStage = StageKind.OverwinteringAdult,
        OverwinteringAdultDD = MeanOverwinteringDD,
        EggDD = 0,
        LarvaeDD = LarvaeDD,
        PupaeDD = 0,
        AdultDD = AdultDD,
        AdultOvipositionPeakDD = AdultDD,
        EmergenceDistributionMean = MeanOverwinteringDD,
        EmergenceDistributionVar = 80,
        EmergenceDistributionLowerBound = 80,
        EmergenceDistributionUpperBound = 140,
        EmergenceDistributionShape = "normal",
        StartDate = "01/01",
        StageOrders =
        [
            // Species labels of 20261207162000_SetAphisSpiraecolaStageLabels.
            new StageOrder
            {
                StageName = StageKind.OverwinteringAdult, OrderIndex = 0,
                StageLabelFr = "Femelles hivernantes", StageLabelEn = "Overwintering females"
            },
            new StageOrder { StageName = StageKind.Larvae, OrderIndex = 1, StageLabelFr = "Larves", StageLabelEn = "Nymphs" },
            new StageOrder
            {
                StageName = StageKind.Adult, OrderIndex = 2, StageLabelFr = "Femelles vivipares", StageLabelEn = "Viviparous females"
            }
        ],
        PestEvents =
        [
            new PestEvent
            {
                StageName = StageKind.OverwinteringAdult, StageEventDD = 1, IsOverwinterEvent = true,
                StageEventEn = "First new adults in spring"
            },
            new PestEvent
            {
                StageName = StageKind.Larvae, StageEventDD = LarvaeDD, IsOverwinterEvent = false,
                StageEventEn = "New adults (end of nymphal development)"
            },
            new PestEvent
            {
                StageName = StageKind.Adult, StageEventDD = FirstLarvipositionDD, IsOverwinterEvent = false,
                StageEventEn = "First larviposition"
            }
        ]
    };
}
