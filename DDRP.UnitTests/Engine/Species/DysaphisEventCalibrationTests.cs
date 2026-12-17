using System.Globalization;
using DDRP.Engine.Maps;
using DDRP.Engine.Simulation;
using DDRP.Engine.Species;
using DDRP.EF.Model;

namespace DDRP.UnitTests.Engine.Species;

/// <summary>
/// Verifies the pest events of Dysaphis plantaginea (configuration 19, public PMFL model 27) after the migration
/// <c>RecalibrateDysaphisPestEvents</c>: the hatch events of the overwintering eggs are fractions of the overwintering
/// stage (R <c>OWEventP</c>) and are reached in that stage, once, for generation 0. The migration also sets the
/// nominal overwintering duration to the 143 DD mean of the emergence distribution and adds two events dated for
/// every generation (end of nymphal development, first larviposition).
/// </summary>
public sealed class DysaphisEventCalibrationTests
{
    private const double MeanHatchDD = 143;
    private const double OnsetHatchDD = 125;
    private const double NominalOverwinteringDD = 143;

    /// <summary>No event is reported as unreachable.</summary>
    [Test]
    public async Task RunSimulation_RecalibratedEvents_ReportNoConfigurationIssue()
    {
        var config = Configuration();

        var result = DDRPModelService.RunSimulation(Input(), new EngineConfiguration(), config);

        await Assert.That(new DDRPModel(config, null).GetPestEventConfigurationIssues()).IsEmpty();
        await Assert.That(result.Information.Any(entry => entry.Name == "PestEventConfigurationIssues")).IsFalse();
    }

    /// <summary>
    /// Both events belong to the overwintering stage (first stage of the stage order), are flagged as overwintering
    /// events and are fractions of the stage: 125 / 143 for the onset of hatch, 1 (end of the stage) for the median.
    /// </summary>
    [Test]
    public async Task Configuration_RecalibratedEvents_AreFractionsOfTheOverwinteringStage()
    {
        var config = Configuration();
        var firstStage = config.StageOrders.OrderBy(stage => stage.OrderIndex).First().StageName;

        await Assert.That(firstStage).IsEqualTo(StageKind.OverwinteringEgg);
        await Assert.That(config.PestEvents.Count).IsEqualTo(4);
        var overwinterEvents = config.PestEvents.Where(evt => evt.IsOverwinterEvent == true).ToList();
        await Assert.That(overwinterEvents.Count).IsEqualTo(2);
        await Assert.That(config.PestEvents.All(evt => (evt.StageName == firstStage) == (evt.IsOverwinterEvent == true))).IsTrue();
        await Assert.That(overwinterEvents.All(evt => evt.StageEventDD > 0 && evt.StageEventDD <= 1)).IsTrue();
        await Assert.That(Event(config, "Adults").StageEventDD).IsEqualTo(config.LarvaeDD!.Value);
        await Assert.That(Event(config, "larviposition").StageEventDD).IsEqualTo(config.AdultPreOvipositionDD!.Value);
        await Assert.That(Event(config, "Onset").StageEventDD * config.EmergenceDistributionMean!.Value)
            .IsEqualTo(OnsetHatchDD).Within(1e-9);
        await Assert.That(Event(config, "Median").StageEventDD).IsEqualTo(1);
    }

    /// <summary>
    /// With the cohorts of the emergence distribution, each event is dated once, for generation 0 only (the later
    /// generations have no overwintering stage), the onset of hatch before the median. Reference dates on the synthetic
    /// R-parity weather: 30 March and 3 April 2023 (125 and 143 degree-days since 1 January: 30 March and 4 April).
    /// </summary>
    [Test]
    public async Task RunSimulationWithCohorts_RecalibratedEvents_AreReachedOnceForGenerationZeroInOrder()
    {
        var result = DDRPModelService.RunSimulationWithCohorts(Input(), new EngineConfiguration(), Configuration());

        var events = result.Events.Where(evt => evt.StageKey == Stages.OverwinteringEgg).OrderBy(evt => evt.Date).ToList();
        await Assert.That(string.Join(";", events.Select(evt => $"{evt.StageKey}{evt.Generation}")))
            .IsEqualTo("OverwinteringEgg0;OverwinteringEgg0");
        await Assert.That(events[0].Description!).Contains("Onset of hatch");
        await Assert.That(events[1].Description!).Contains("Median");
        await Assert.That(DateOnly.FromDateTime(events[0].Date.Date)).IsEqualTo(new DateOnly(2023, 3, 30));
        await Assert.That(DateOnly.FromDateTime(events[1].Date.Date)).IsEqualTo(new DateOnly(2023, 4, 3));
        // The exposed degree-days are the fraction applied to the nominal overwintering duration (OverwinteringEggDD):
        // the values named by the labels now that the nominal duration is the distribution mean.
        await Assert.That(events[0].DegreeDays!.Value).IsEqualTo(OnsetHatchDD).Within(1e-9);
        await Assert.That(events[1].DegreeDays!.Value).IsEqualTo(MeanHatchDD).Within(1e-9);
    }

    /// <summary>
    /// The events added after hatch are dated once per generation, from generation 0 (the fundatrices): adults at the
    /// end of the larval stage, then the first larviposition 15 DD into the adult stage.
    /// </summary>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RunSimulation_PostHatchEvents_AreDatedOncePerGeneration(bool cohorts)
    {
        var result = cohorts
            ? DDRPModelService.RunSimulationWithCohorts(Input(), new EngineConfiguration(), Configuration())
            : DDRPModelService.RunSimulation(Input(), new EngineConfiguration(), Configuration());

        var adults = result.Events.Where(evt => evt.StageKey == Stages.Larvae).OrderBy(evt => evt.Generation).ToList();
        var larviposition = result.Events.Where(evt => evt.StageKey == Stages.Adult).OrderBy(evt => evt.Generation).ToList();
        await Assert.That(adults.Count >= 5).IsTrue();
        await Assert.That(adults.Select(evt => evt.Generation!.Value).SequenceEqual(Enumerable.Range(0, adults.Count))).IsTrue();
        await Assert.That(larviposition.Select(evt => evt.Generation!.Value).SequenceEqual(Enumerable.Range(0, larviposition.Count))).IsTrue();
        await Assert.That(adults.Zip(larviposition).All(pair => pair.First.Date < pair.Second.Date)).IsTrue();
        await Assert.That(adults.All(evt => evt.DegreeDays == 126.1) && larviposition.All(evt => evt.DegreeDays == 15)).IsTrue();
    }

    /// <summary>
    /// The mean cohort (143 degree-days to hatch) reaches both events while it is an overwintering egg, on the first
    /// days the degree-days since 1 January reach the values named by the labels: 125 (onset) and 143 (median).
    /// </summary>
    [Test]
    public async Task RunModelForCohort_RecalibratedEvents_AreReachedInTheOverwinteringStageAtTheLabelledDegreeDays()
    {
        var config = Configuration();
        var model = new DDRPModel(config, null, numCohorts: 1);
        var input = Input();
        var cell = new GeoHashService().Encode(input.Latitude, input.Longitude, 5).ToString()!;
        model.AddLocation(cell);
        foreach (var day in input.Weather)
            model.AddClimateData(cell, DateOnly.FromDateTime(day.Date.Date), day.TemperatureMaximale, day.TemperatureMinimale);

        model.RunModelForCohort(0, [MeanHatchDD, config.LarvaeDD!.Value, config.AdultDD!.Value]);

        var state = model.GetLocationResults(cell, 0);
        var days = state.DailyResults;
        var reached = state.ReachedEvents.Where(entry => entry.Key.Event.StageKey == Stages.OverwinteringEgg)
            .OrderBy(entry => entry.Value).ToList();
        await Assert.That(string.Join(";", reached.Select(entry => $"{entry.Key.Event.StageKey}{entry.Key.Generation}")))
            .IsEqualTo("OverwinteringEgg0;OverwinteringEgg0");
        double[] labelledDegreeDays = [OnsetHatchDD, MeanHatchDD];
        foreach (var ((occurrence, date), degreeDays) in reached.Zip(labelledDegreeDays))
        {
            // Events are tested before the stage progression of the day: the stage is the one recorded the day before.
            var index = days.FindIndex(day => day.Date == date);
            await Assert.That(model.SpeciesParams.StageOrder[days[index - 1].LifeStage - 1]).IsEqualTo(occurrence.Event.StageKey);
            await Assert.That(days[index - 1].DdTotal).IsLessThan(degreeDays);
            await Assert.That(days[index].DdTotal).IsGreaterThanOrEqualTo(degreeDays - 1e-9);
        }

        // The median of hatch is the end of the stage: the cohort is a nymph (larvae stage) from that day.
        var hatch = reached[1].Value;
        await Assert.That(model.SpeciesParams.StageOrder[days.First(day => day.Date == hatch).LifeStage - 1]).IsEqualTo(Stages.Larvae);
    }

    /// <summary>
    /// The species labels of <c>20261207153000_SetDysaphisStageLabels</c> replace the default stage names in every
    /// localized output (daily stage, stage abundances, cohort trajectories), while the stage keys are unchanged.
    /// </summary>
    [Test]
    [Arguments("fr-FR", "Œufs d'hiver", "Larves", "Femelles vivipares")]
    [Arguments("en-US", "Overwintering eggs", "Nymphs", "Viviparous females")]
    public async Task RunSimulation_SpeciesStageLabels_ReplaceDefaultNames(
        string culture, string eggLabel, string larvaeLabel, string adultLabel)
    {
        var result = DDRPModelService.RunSimulation(Input(culture), new EngineConfiguration(), Configuration());

        var stages = result.Days.Select(day => day.Stage).ToHashSet();
        await Assert.That(stages.SetEquals([eggLabel, larvaeLabel, adultLabel])).IsTrue();

        (string Key, string Label)[] expected =
            [(Stages.OverwinteringEgg, eggLabel), (Stages.Larvae, larvaeLabel), (Stages.Adult, adultLabel)];
        var abundances = result.Days.SelectMany(day => day.StageAbundances ?? []).ToList();
        var cohortDays = result.CohortDays!;
        foreach (var (key, label) in expected)
        {
            await Assert.That(abundances.Where(entry => entry.StageKey == key).All(entry => entry.Stage == label)).IsTrue();
            await Assert.That(cohortDays.Any(day => day.StageKey == key)).IsTrue();
            await Assert.That(cohortDays.Where(day => day.StageKey == key).All(day => day.Stage == label)).IsTrue();
        }
    }

    /// <summary>Returns the event whose English label contains the given text.</summary>
    private static PestEvent Event(DdrpConfiguration config, string label) =>
        config.PestEvents.Single(evt => evt.StageEventEn!.Contains(label, StringComparison.Ordinal));

    /// <summary>Synthetic R-parity weather: one calendar year (2023).</summary>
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

        return new DdrpSimulationInput(27, 44, 4, culture, weather);
    }

    /// <summary>Database values of configuration 19 after the migration <c>RecalibrateDysaphisPestEvents</c>.</summary>
    private static DdrpConfiguration Configuration() => new()
    {
        Id = 19,
        DDCalculationType = "SingleSine",
        LowerDevelopmentThreshold = 4.5,
        UpperDevelopmentThreshold = 30,
        OverwinteringStage = StageKind.OverwinteringEgg,
        OverwinteringEggDD = NominalOverwinteringDD,
        EggDD = 133.2, // Not in the stage order (viviparous generations): unused by the simulation.
        LarvaeDD = 126.1,
        AdultDD = 429.4,
        AdultPreOvipositionDD = 15,
        AdultOvipositionPeakDD = 99,
        AdultOvipositionPeakPercentage = 0.23,
        EmergenceDistributionMean = MeanHatchDD,
        EmergenceDistributionVar = 149,
        EmergenceDistributionLowerBound = 115,
        EmergenceDistributionUpperBound = 170,
        EmergenceDistributionShape = "normal",
        StartDate = "01/01",
        StageOrders =
        [
            // Species labels of 20261207153000_SetDysaphisStageLabels.
            new StageOrder { StageName = StageKind.OverwinteringEgg, OrderIndex = 0, StageLabelFr = "Œufs d'hiver", StageLabelEn = "Overwintering eggs" },
            new StageOrder { StageName = StageKind.Larvae, OrderIndex = 1, StageLabelFr = "Larves", StageLabelEn = "Nymphs" },
            new StageOrder { StageName = StageKind.Adult, OrderIndex = 2, StageLabelFr = "Femelles vivipares", StageLabelEn = "Viviparous females" }
        ],
        PestEvents =
        [
            new PestEvent
            {
                StageName = StageKind.OverwinteringEgg, StageEventDD = 0.874125874125874, IsOverwinterEvent = true,
                StageEventEn = "Onset of hatch (7%)",
                CommentsEn = "Onset of hatch (≈5–10%) often occurs a bit before 143 DD (e.g., ~120–130 DD)."
            },
            new PestEvent
            {
                StageName = StageKind.OverwinteringEgg, StageEventDD = 1, IsOverwinterEvent = true,
                StageEventEn = "Median of hatch (50%)",
                CommentsEn = "Median (~50%) near ≈143 DD."
            },
            new PestEvent
            {
                StageName = StageKind.Larvae, StageEventDD = 126.1, IsOverwinterEvent = false,
                StageEventEn = "Adults (end of nymphal development)",
                CommentsEn = "Nymphs become adults; in generation 0 these are the fundatrices (Graf et al. 1985)."
            },
            new PestEvent
            {
                StageName = StageKind.Adult, StageEventDD = 15, IsOverwinterEvent = false,
                StageEventEn = "First larviposition",
                CommentsEn = "Pre-reproductive period complete; adults start producing nymphs."
            }
        ]
    };
}
