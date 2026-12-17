using System.Globalization;
using DDRP.Engine.Maps;
using DDRP.Engine.Simulation;
using DDRP.Engine.Species;
using DDRP.EF.Model;

namespace DDRP.UnitTests.Engine.Species;

/// <summary>
/// Verifies the pest events of the two Forficula auricularia configurations (22 single-brood, 23 double-brood; public
/// PMFL model 32) after the migration <c>RecalibrateForficulaPestEvents</c>: every event is expressed in degree-days
/// since the start of its stage (fraction of the stage for the overwintering adults) and is reached in that stage, and
/// the stage durations reproduce the field temperature sums of Helsen et al. (1998) (degree-days above 6 °C from
/// 1 January: 50 % fourth instars at 617, 50 % adults at 880).
/// </summary>
public sealed class ForficulaEventCalibrationTests
{
    private const int SingleBrood = 22;
    private const int DoubleBrood = 23;
    private const double MeanOverwinteringDD = 25;
    private const double HelsenFourthInstarDD = 617;
    private const double HelsenAdultDD = 880;
    private const string ExpectedSequence = "OverwinteringAdult0;Egg1;Larvae1;Pupae1";

    /// <summary>No event is reported as unreachable.</summary>
    [Test]
    [Arguments(SingleBrood)]
    [Arguments(DoubleBrood)]
    public async Task RunSimulation_RecalibratedEvents_ReportNoConfigurationIssue(int configurationId)
    {
        var config = Configuration(configurationId);

        var result = DDRPModelService.RunSimulation(Input(), new EngineConfiguration(), config);

        await Assert.That(new DDRPModel(config, null).GetPestEventConfigurationIssues()).IsEmpty();
        await Assert.That(result.Information.Any(entry => entry.Name == "PestEventConfigurationIssues")).IsFalse();
    }

    /// <summary>
    /// One event per stage except the adult stage, within the duration of the stage; only the overwintering one is
    /// flagged as such. The stage durations reproduce the cumulative degree-days of Helsen et al. (1998).
    /// </summary>
    [Test]
    [Arguments(SingleBrood)]
    [Arguments(DoubleBrood)]
    public async Task Configuration_RecalibratedEvents_ReproduceHelsenTemperatureSums(int configurationId)
    {
        var config = Configuration(configurationId);
        var durations = new Dictionary<StageKind, double>
        {
            [StageKind.OverwinteringAdult] = 1, // fraction of the stage
            [StageKind.Egg] = config.EggDD!.Value,
            [StageKind.Larvae] = config.LarvaeDD!.Value,
            [StageKind.Pupae] = config.PupaeDD!.Value
        };
        var larvalStart = config.OverwinteringAdultDD!.Value + config.EggDD!.Value;

        await Assert.That(config.PestEvents.Count).IsEqualTo(4);
        await Assert.That(config.PestEvents.Select(evt => evt.StageName).Distinct().Count()).IsEqualTo(4);
        await Assert.That(config.PestEvents.All(evt =>
            durations.ContainsKey(evt.StageName) && evt.StageEventDD >= 0 && evt.StageEventDD <= durations[evt.StageName])).IsTrue();
        await Assert.That(config.PestEvents.Single(evt => evt.IsOverwinterEvent == true).StageName)
            .IsEqualTo(StageKind.OverwinteringAdult);
        await Assert.That(config.OverwinteringAdultDD!.Value).IsEqualTo(config.EmergenceDistributionMean!.Value);
        // 50 % fourth instars at 617 DD and 50 % adults at 880 DD above 6 °C from 1 January (Helsen et al. 1998).
        await Assert.That(larvalStart + config.PestEvents.Single(evt => evt.StageName == StageKind.Larvae).StageEventDD)
            .IsEqualTo(HelsenFourthInstarDD);
        await Assert.That(larvalStart + config.LarvaeDD!.Value).IsEqualTo(HelsenAdultDD);
        // The fourth instar lasts 269 DD (SE 9) in Helsen et al.: 880 - 617 = 263 DD here.
        await Assert.That(HelsenAdultDD - HelsenFourthInstarDD).IsBetween(269 - 9, 269 + 9);
    }

    /// <summary>
    /// The obligate diapause stops the cycle at the adults of the year: every event is dated once, in the order of the
    /// life cycle, and no second generation is produced although the synthetic year is warm enough for one.
    /// </summary>
    [Test]
    [Arguments(SingleBrood)]
    [Arguments(DoubleBrood)]
    public async Task RunSimulationWithCohorts_RecalibratedEvents_AreReachedOnceInStageOrder(int configurationId)
    {
        var result = DDRPModelService.RunSimulationWithCohorts(Input(), new EngineConfiguration(), Configuration(configurationId));

        var events = result.Events.OrderBy(evt => evt.Date).ToList();
        var expectedDegreeDays = new Dictionary<string, double>
        {
            [Stages.OverwinteringAdult] = 25, [Stages.Egg] = 166, [Stages.Larvae] = 426, [Stages.Pupae] = 0
        };
        await Assert.That(string.Join(";", events.Select(evt => $"{evt.StageKey}{evt.Generation}"))).IsEqualTo(ExpectedSequence);
        await Assert.That(events.All(evt => evt.DegreeDays == expectedDegreeDays[evt.StageKey!])).IsTrue();
        await Assert.That(events.Zip(events.Skip(1)).All(pair => pair.First.Date < pair.Second.Date)).IsTrue();
    }

    /// <summary>
    /// Reference dates of the nominal trajectory on the synthetic weather, and the cumulative degree-days above 6 °C
    /// from 1 January on these dates: the first day at or above the temperature sums of Helsen et al. (1998).
    /// </summary>
    [Test]
    [Arguments(SingleBrood)]
    [Arguments(DoubleBrood)]
    public async Task RunModelForCohort_NominalTrajectory_ReachesEventsAtHelsenTemperatureSums(int configurationId)
    {
        var config = Configuration(configurationId);
        var model = new DDRPModel(config, null, numCohorts: 1);
        var input = Input();
        var cell = new GeoHashService().Encode(input.Latitude, input.Longitude, 5).ToString()!;
        model.AddLocation(cell);
        foreach (var day in input.Weather)
            model.AddClimateData(cell, DateOnly.FromDateTime(day.Date.Date), day.TemperatureMaximale, day.TemperatureMinimale);

        model.RunModelForCohort(0, [MeanOverwinteringDD, config.EggDD!.Value, config.LarvaeDD!.Value, config.PupaeDD!.Value, config.AdultDD!.Value]);

        var state = model.GetLocationResults(cell, 0);
        var days = state.DailyResults;
        var reached = state.ReachedEvents.OrderBy(entry => entry.Value).ToList();
        await Assert.That(string.Join(";", reached.Select(entry => $"{entry.Key.Event.StageKey}{entry.Key.Generation}")))
            .IsEqualTo(ExpectedSequence);
        await Assert.That(string.Join(";", reached.Select(entry => entry.Value.ToString("MM-dd", CultureInfo.InvariantCulture))))
            .IsEqualTo("03-07;04-20;05-30;06-19");
        foreach (var (occurrence, date) in reached)
        {
            // Events are tested before the stage progression of the day: the stage is the one recorded the day before.
            var index = days.FindIndex(day => day.Date == date);
            var stage = index == 0 ? 1 : days[index - 1].LifeStage;
            await Assert.That(model.SpeciesParams.StageOrder[stage - 1]).IsEqualTo(occurrence.Event.StageKey);
        }

        double TotalOn(string stageKey) =>
            days.Single(day => day.Date == reached.Single(entry => entry.Key.Event.StageKey == stageKey).Value).DdTotal;
        await Assert.That(TotalOn(Stages.Larvae)).IsBetween(HelsenFourthInstarDD, HelsenFourthInstarDD + 20);
        // The adult emergence is carried by the zero-duration pupal stage: one day after the end of the larval stage.
        await Assert.That(TotalOn(Stages.Pupae)).IsBetween(HelsenAdultDD, HelsenAdultDD + 40);
        await Assert.That(days.Max(day => day.NumGen)).IsEqualTo(1);
    }

    /// <summary>
    /// The species labels of <c>20261207163000_SetForficulaStageLabels</c> replace the default stage names in the localized outputs;
    /// the other stages keep the engine defaults and the stage keys are unchanged.
    /// </summary>
    [Test]
    [Arguments(22, "fr-FR", "Adulte hivernant", "Œuf", "Larves", "Émergence des adultes", "Adulte")]
    [Arguments(23, "fr-FR", "Adulte hivernant", "Œuf", "Larves", "Émergence des adultes", "Adulte")]
    [Arguments(22, "en-GB", "Overwintering adult", "Egg", "Nymphs", "Adult emergence", "Adult")]
    [Arguments(23, "en-GB", "Overwintering adult", "Egg", "Nymphs", "Adult emergence", "Adult")]
    public async Task RunSimulation_SpeciesStageLabels_ReplaceDefaultNames(
        int configurationId, string culture, string overwinteringLabel, string eggLabel, string larvaeLabel, string pupaeLabel,
        string adultLabel)
    {
        var result = DDRPModelService.RunSimulation(Input(culture), new EngineConfiguration(), Configuration(configurationId));

        (string Key, string Label)[] expected =
        [
            (Stages.OverwinteringAdult, overwinteringLabel), (Stages.Egg, eggLabel), (Stages.Larvae, larvaeLabel),
            (Stages.Pupae, pupaeLabel), (Stages.Adult, adultLabel)
        ];
        await Assert.That(result.Days.Select(day => day.Stage).ToHashSet().SetEquals(expected.Select(stage => stage.Label))).IsTrue();
        var cohortDays = result.CohortDays!;
        foreach (var (key, label) in expected)
        {
            await Assert.That(cohortDays.Any(day => day.StageKey == key)).IsTrue();
            await Assert.That(cohortDays.Where(day => day.StageKey == key).All(day => day.Stage == label)).IsTrue();
        }
    }

    /// <summary>Synthetic R-parity weather: one warm calendar year (about 2 770 degree-days above 6 °C).</summary>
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

        return new DdrpSimulationInput(32, 44, 4, culture, weather);
    }

    /// <summary>Database values of configurations 22 and 23 after the migration <c>RecalibrateForficulaPestEvents</c>.</summary>
    private static DdrpConfiguration Configuration(int configurationId)
    {
        var doubleBrood = configurationId == DoubleBrood;
        return new DdrpConfiguration
        {
            Id = configurationId,
            DDCalculationType = "SingleSine",
            LowerDevelopmentThreshold = 6,
            UpperDevelopmentThreshold = doubleBrood ? 32 : 30,
            OverwinteringStage = StageKind.OverwinteringAdult,
            OverwinteringAdultDD = MeanOverwinteringDD,
            EggDD = 166,
            LarvaeDD = 689,
            PupaeDD = 0,
            AdultDD = doubleBrood ? 1200 : 1000,
            AdultPreOvipositionDD = doubleBrood ? 100 : 200,
            AdultOvipositionPeakDD = doubleBrood ? 303 : 220,
            AdultOvipositionPeakPercentage = 0.275,
            EmergenceDistributionMean = MeanOverwinteringDD,
            EmergenceDistributionVar = 200,
            EmergenceDistributionLowerBound = 1,
            EmergenceDistributionUpperBound = 60,
            EmergenceDistributionShape = "normal",
            ObligateDiapause = true,
            PemNumGens = 1,
            StartDate = doubleBrood ? "01/10" : "01/01",
            StageOrders =
            [
                // Species labels of 20261207163000_SetForficulaStageLabels.
                new StageOrder { StageName = StageKind.OverwinteringAdult, OrderIndex = 0 },
                new StageOrder { StageName = StageKind.Egg, OrderIndex = 1 },
                new StageOrder { StageName = StageKind.Larvae, OrderIndex = 2, StageLabelFr = "Larves", StageLabelEn = "Nymphs" },
                new StageOrder
                {
                    StageName = StageKind.Pupae, OrderIndex = 3, StageLabelFr = "Émergence des adultes", StageLabelEn = "Adult emergence"
                },
                new StageOrder { StageName = StageKind.Adult, OrderIndex = 4 }
            ],
            PestEvents =
            [
                new PestEvent { StageName = StageKind.Egg, StageEventDD = 166, StageEventEn = "Egg hatch" },
                new PestEvent
                {
                    StageName = StageKind.Larvae, StageEventDD = 426,
                    StageEventEn = doubleBrood ? "N4 canopy peak (first brood)" : "N4 (canopy peak)"
                },
                new PestEvent { StageName = StageKind.Pupae, StageEventDD = 0, StageEventEn = "adult emergence" },
                new PestEvent
                {
                    StageName = StageKind.OverwinteringAdult, StageEventDD = 1, IsOverwinterEvent = true,
                    StageEventEn = "Start of egg development"
                }
            ]
        };
    }
}
