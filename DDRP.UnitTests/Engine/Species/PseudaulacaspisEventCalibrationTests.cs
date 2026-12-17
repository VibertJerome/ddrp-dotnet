using System.Globalization;
using DDRP.Engine.Maps;
using DDRP.Engine.Simulation;
using DDRP.Engine.Species;
using DDRP.EF.Model;

namespace DDRP.UnitTests.Engine.Species;

/// <summary>
/// Verifies Pseudaulacaspis pentagona (DDRP configuration 27, public model 40) after migration
/// <c>20261203120000_RecalibratePseudaulacaspisPestEvents</c>: the overwintering stage ends at the start of oviposition
/// of the overwintered females (140 degree-days above 10.75 °C from 1 January; Takeda 2004), the egg stage ends at
/// 50 % hatch (273 DD), a generation lasts 667 DD and every event follows the R ddrp_v3 rule.
/// </summary>
public sealed class PseudaulacaspisEventCalibrationTests
{
    /// <summary>
    /// Takeda (2004), hourly temperatures from 1 January: 50 % of ovipositing females (OV50) and 50 % of egg batches
    /// more than half hatched (HH50), above 10.5 °C and above 10.9 °C.
    /// </summary>
    private const double Ov50At105 = 149.1, Ov50At109 = 134.1, Hh50At105 = 287.6, Hh50At109 = 264.6;

    private const double Threshold = 10.75, OverwinteringDD = 140, EggDD = 133, LarvaeDD = 359, AdultDD = 175;

    /// <summary>First instar (Zhuang et al. 2016) and second instar, pre-oviposition (Erkiliç and Uygun 1997).</summary>
    private const double FirstInstarDD = 141, SecondInstarDD = 218, PreOvipositionDD = 175;

    /// <summary>Events in the order of the life cycle: stage, degree-days and generation.</summary>
    private const string ExpectedSequence = "OverwinteringAdult:140:0;Egg:133:1;Larvae:141:1;Larvae:359:1;Adult:175:1;Egg:133:2;Larvae:141:2;Larvae:359:2;Adult:175:2;Egg:133:3";

    /// <summary>The configuration has no unreachable event.</summary>
    [Test]
    public async Task Configuration_AfterMigration_HasNoPestEventIssue()
    {
        var issues = new DDRPModel(Configuration(), null).GetPestEventConfigurationIssues();

        await Assert.That(issues).IsEmpty();
    }

    /// <summary>
    /// The overwintering and egg stages reproduce the field sums of Takeda (2004) interpolated at the threshold of the
    /// model, and the stages add up to the published durations: larvae = first + second instar, adult =
    /// pre-oviposition, generation within the 670 to 705 DD of the mean generation time of Erkiliç and Uygun (1997).
    /// </summary>
    [Test]
    public async Task Configuration_AfterMigration_ReproducesPublishedTemperatureSums()
    {
        var config = Configuration();
        var events = config.PestEvents;
        var weight = (Threshold - 10.5) / (10.9 - 10.5);
        var oviposition = Ov50At105 + weight * (Ov50At109 - Ov50At105);
        var hatch = Hh50At105 + weight * (Hh50At109 - Hh50At105);

        await Assert.That(config.OverwinteringAdultDD!.Value).IsEqualTo(oviposition).Within(1);
        await Assert.That(config.EmergenceDistributionMean!.Value).IsEqualTo(config.OverwinteringAdultDD!.Value);
        await Assert.That(config.OverwinteringAdultDD!.Value + config.EggDD!.Value).IsEqualTo(hatch).Within(1);
        await Assert.That(config.LarvaeDD!.Value).IsEqualTo(FirstInstarDD + SecondInstarDD);
        await Assert.That(config.AdultDD!.Value).IsEqualTo(PreOvipositionDD);
        await Assert.That(config.EggDD!.Value + config.LarvaeDD!.Value + config.AdultDD!.Value).IsBetween(660, 705);

        await Assert.That(events.Single(evt => evt.IsOverwinterEvent == true).StageEventDD).IsEqualTo(1);
        await Assert.That(events.Single(evt => evt.Id == 141).StageEventDD).IsEqualTo(config.EggDD!.Value);
        await Assert.That(events.Single(evt => evt.Id == 142).StageEventDD).IsEqualTo(FirstInstarDD);
        await Assert.That(events.Single(evt => evt.Id == 143).StageEventDD).IsEqualTo(config.LarvaeDD!.Value);
        await Assert.That(events.Single(evt => evt.Id == 144).StageEventDD).IsEqualTo(config.AdultDD!.Value);
    }

    /// <summary>
    /// Both simulation paths describe the same model: same events, in the order of the life cycle, once per
    /// generation, and no configuration issue. Reference dates on the synthetic weather; the start of oviposition is
    /// one day earlier for the cohorts (weighted mean of the dates of the seven cohorts).
    /// </summary>
    [Test]
    [Arguments(false, "05-08;05-26;06-11;07-01;07-14;07-23;08-04;08-23;09-11;10-02")]
    [Arguments(true, "05-07;05-26;06-11;07-01;07-14;07-23;08-04;08-23;09-11;10-02")]
    public async Task RunSimulation_SyntheticWeather_DatesEachEventOncePerGenerationInLifeCycleOrder(bool withCohorts, string expectedDays)
    {
        var result = withCohorts
            ? DDRPModelService.RunSimulationWithCohorts(Input(), new EngineConfiguration(), Configuration())
            : DDRPModelService.RunSimulation(Input(), new EngineConfiguration(), Configuration());

        var events = result.Events.OrderBy(evt => evt.Date).ThenBy(evt => evt.Generation).ThenBy(evt => evt.DegreeDays).ToList();
        await Assert.That(result.Information.Any(entry => entry.Name == "PestEventConfigurationIssues")).IsFalse();
        await Assert.That(string.Join(";", events.Select(evt =>
            string.Create(CultureInfo.InvariantCulture, $"{evt.StageKey}:{evt.DegreeDays}:{evt.Generation}")))).IsEqualTo(ExpectedSequence);
        await Assert.That(string.Join(";", events.Select(evt => evt.Date.ToString("MM-dd", CultureInfo.InvariantCulture))))
            .IsEqualTo(expectedDays);
    }

    /// <summary>
    /// The nominal trajectory starts laying on the first day at or above 140 cumulative degree-days and reaches 50 %
    /// hatch on the first day at or above 273 DD, the sums of Takeda (2004) at the threshold of the model; each event
    /// is reached in its own stage.
    /// </summary>
    [Test]
    public async Task RunModelForCohort_NominalTrajectory_ReachesOvipositionAndHatchAtTakedaTemperatureSums()
    {
        var model = new DDRPModel(Configuration(), null, numCohorts: 1);
        var input = Input();
        var cell = new GeoHashService().Encode(input.Latitude, input.Longitude, 5).ToString()!;
        model.AddLocation(cell);
        foreach (var day in input.Weather)
            model.AddClimateData(cell, DateOnly.FromDateTime(day.Date.Date), day.TemperatureMaximale, day.TemperatureMinimale);

        model.RunModelForCohort(0, [OverwinteringDD, EggDD, LarvaeDD, AdultDD]);

        var state = model.GetLocationResults(cell, 0);
        var days = state.DailyResults;
        var stageOrder = model.SpeciesParams.StageOrder;
        foreach (var (occurrence, date) in state.ReachedEvents)
        {
            // Events are tested before the stage progression of the day: the stage is the one recorded the day before.
            var index = days.FindIndex(day => day.Date == date);
            var stage = index == 0 ? 1 : days[index - 1].LifeStage;
            await Assert.That(stageOrder[stage - 1]).IsEqualTo(occurrence.Event.StageKey);
        }

        var oviposition = state.ReachedEvents.Single(entry => entry.Key.Generation == 0).Value;
        var hatch = state.ReachedEvents.Single(entry => entry.Key.Generation == 1 && entry.Key.Event.StageKey == Stages.Egg).Value;
        await Assert.That(days.Single(day => day.Date == oviposition).DdTotal).IsBetween(OverwinteringDD, OverwinteringDD + 12);
        await Assert.That(days.Single(day => day.Date == hatch).DdTotal).IsBetween(OverwinteringDD + EggDD, OverwinteringDD + EggDD + 12);
    }

    /// <summary>
    /// The species labels of <c>20261207161000_SetPseudaulacaspisStageLabels</c> replace the default names of the
    /// overwintering, larval and adult stages in the localized outputs; the egg stage keeps the engine default and the
    /// stage keys are unchanged.
    /// </summary>
    [Test]
    [Arguments("fr-FR", "Femelle hivernante", "Œuf", "Larves (1er et 2e stades)", "Femelle en pré-oviposition")]
    [Arguments("en-GB", "Overwintering female", "Egg", "Nymphs (1st and 2nd instars)", "Pre-ovipositing female")]
    public async Task RunSimulation_SpeciesStageLabels_ReplaceDefaultNames(
        string culture, string overwinteringLabel, string eggLabel, string larvaeLabel, string adultLabel)
    {
        var result = DDRPModelService.RunSimulation(Input(culture), new EngineConfiguration(), Configuration());

        var stages = result.Days.Select(day => day.Stage).ToHashSet();
        await Assert.That(stages.SetEquals([overwinteringLabel, eggLabel, larvaeLabel, adultLabel])).IsTrue();

        (string Key, string Label)[] expected =
        [
            (Stages.OverwinteringAdult, overwinteringLabel), (Stages.Egg, eggLabel), (Stages.Larvae, larvaeLabel),
            (Stages.Adult, adultLabel)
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

        return new DdrpSimulationInput(40, 44, 4, culture, weather);
    }

    /// <summary>Database values of configuration 27 after the migrations.</summary>
    private static DdrpConfiguration Configuration() => new()
    {
        Id = 27,
        DDCalculationType = "SingleSine",
        LowerDevelopmentThreshold = Threshold,
        UpperDevelopmentThreshold = 31,
        StartDate = "01/01",
        OverwinteringStage = StageKind.OverwinteringAdult,
        OverwinteringAdultDD = OverwinteringDD,
        EggDD = EggDD,
        LarvaeDD = LarvaeDD,
        AdultDD = AdultDD,
        EmergenceDistributionMean = OverwinteringDD,
        EmergenceDistributionVar = 340,
        EmergenceDistributionLowerBound = 90,
        EmergenceDistributionUpperBound = 190,
        EmergenceDistributionShape = "normal",
        PemNumGens = 3,
        StageOrders =
        [
            // Species labels of 20261207161000_SetPseudaulacaspisStageLabels.
            new StageOrder
            {
                StageName = StageKind.OverwinteringAdult, OrderIndex = 0,
                StageLabelFr = "Femelle hivernante", StageLabelEn = "Overwintering female"
            },
            new StageOrder { StageName = StageKind.Egg, OrderIndex = 1 },
            new StageOrder
            {
                StageName = StageKind.Larvae, OrderIndex = 2,
                StageLabelFr = "Larves (1er et 2e stades)", StageLabelEn = "Nymphs (1st and 2nd instars)"
            },
            new StageOrder
            {
                StageName = StageKind.Adult, OrderIndex = 3,
                StageLabelFr = "Femelle en pré-oviposition", StageLabelEn = "Pre-ovipositing female"
            }
        ],
        PestEvents =
        [
            Event(140, StageKind.OverwinteringAdult, 1, "Start of oviposition", isOverwinterEvent: true),
            Event(141, StageKind.Egg, 133, "50 % egg hatch / crawler emergence"),
            Event(142, StageKind.Larvae, 141, "1st instar molt to 2nd instar"),
            Event(143, StageKind.Larvae, 359, "Adult emergence"),
            Event(144, StageKind.Adult, 175, "Start of oviposition")
        ]
    };

    private static PestEvent Event(int id, StageKind stage, double degreeDays, string label, bool isOverwinterEvent = false) => new()
    {
        Id = id, DegreeDayConfigurationId = 27, StageName = stage, StageEventDD = degreeDays,
        StageEventEn = label, IsOverwinterEvent = isOverwinterEvent
    };
}
