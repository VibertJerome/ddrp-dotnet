using DDRP.Engine.Cohorts;
using DDRP.Engine.Maps;
using DDRP.Engine.Simulation;
using DDRP.Engine.Species;
using DDRP.EF.Model;

namespace DDRP.UnitTests.Engine.Simulation;

/// <summary>Verifies cohort distribution and thermal progress in daily results.</summary>
public sealed class DDRPStagePopulationTests
{
    [Test]
    public async Task RunSimulation_WithoutDistribution_ReportsProgressUsingRecordedStageDuration()
    {
        var result = Run(Configuration(distribution: false), Input(3));

        await Assert.That(result.Days[0].StageProgressPercent).IsEqualTo(40d);
        await Assert.That(result.Days[1].StageProgressPercent).IsEqualTo(80d);
        // 30 DD leaves the 25-DD overwintering stage: 5 DD / 100 DD in the new egg stage.
        await Assert.That(result.Days[2].Stage).IsEqualTo("Œuf");
        await Assert.That(result.Days[2].StageProgressPercent).IsEqualTo(5d);
        await Assert.That(result.Days.All(day => day.StageAbundances is null)).IsTrue();
        await Assert.That(result.CohortDays).IsNull();
    }

    [Test]
    [Arguments("normal")]
    [Arguments("lognormal")]
    public async Task RunSimulation_WithDistribution_UsesConfiguredWeightsAndNormalizesTo100(string shape)
    {
        var config = Configuration();
        config.EmergenceDistributionShape = shape;
        var input = Input(10);
        var result = Run(config, input);
        var parameters = new DDRPModel(config).SpeciesParams;
        var (means, weights, _, _) = DDRPExtension.ComputeCohortDegreeDayParameters(
            1, 60, 25, 200, shape, 1.5, 7, CohortData.DefaultPercentage, parameters);
        var expectedEggPercent = 100 * weights.Where((_, index) => means[index] <= 10).Sum() / weights.Sum();

        foreach (var day in result.Days)
        {
            await Assert.That(day.StageAbundances).IsNotNull();
            await Assert.That(Math.Abs(day.StageAbundances!.Sum(stage => stage.AbundancePercent) - 100) < 1e-10).IsTrue();
            await Assert.That(day.StageAbundances.All(stage => stage.AbundancePercent is > 0 and <= 100)).IsTrue();
        }

        var eggPercent = result.Days[0].StageAbundances!
            .Where(stage => stage.StageKey == Stages.Egg).Sum(stage => stage.AbundancePercent);
        await Assert.That(Math.Abs(eggPercent - expectedEggPercent) < 1e-10).IsTrue();
        var egg = result.Days.SelectMany(day => day.StageAbundances!).First(stage => stage.StageKey == Stages.Egg);
        await Assert.That(egg.Stage).IsEqualTo("Œuf");
        await Assert.That(egg.Generation).IsEqualTo(1);
    }

    /// <summary>Verifies database cohort coverage is used without changing the legacy default.</summary>
    [Test]
    public async Task RunSimulation_UsesConfiguredCohortPercentageOf100Percent()
    {
        var config = Configuration();
        config.CohortPercentage = 1;
        var input = Input(10);
        var result = Run(config, input);
        var model = new DDRPModel(config);
        var defaultModel = new DDRPModel(Configuration());
        var (means, weights, _, _) = DDRPExtension.ComputeCohortDegreeDayParameters(
            1, 60, 25, 200, "normal", 1.5, 7, 1, model.SpeciesParams);
        var expectedEggPercent = 100 * weights.Where((_, index) => means[index] <= 10).Sum() / weights.Sum();
        var actualEggPercent = result.Days[0].StageAbundances!
            .Where(stage => stage.StageKey == Stages.Egg).Sum(stage => stage.AbundancePercent);

        await Assert.That(model.ModelCohortData.CohortPercentage).IsEqualTo(1d);
        await Assert.That(defaultModel.ModelCohortData.CohortPercentage).IsEqualTo(CohortData.DefaultPercentage);
        await Assert.That(model.ModelCohortData.Means.All(double.IsFinite)).IsTrue();
        await Assert.That(Math.Abs(actualEggPercent - expectedEggPercent) < 1e-10).IsTrue();
    }

    /// <summary>Rejects cohort percentages outside the supported fraction range.</summary>
    [Test]
    [Arguments(0d)]
    [Arguments(1.01d)]
    public async Task CohortPercentageOutsideSupportedRange_IsRejected(double percentage)
    {
        var config = Configuration();
        config.CohortPercentage = percentage;

        await Assert.That(() => new DDRPModel(config)).Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    [Arguments("normal_skewed", 200d)]
    [Arguments("normal", 0d)]
    [Arguments("normal", -1d)]
    public async Task RunSimulation_UnusableDistribution_FallsBackToThermalProgress(string shape, double variance)
    {
        var config = Configuration();
        config.EmergenceDistributionShape = shape;
        config.EmergenceDistributionVar = variance;
        var result = Run(config, Input(3));

        await Assert.That(result.Days.All(day => day.StageAbundances is null)).IsTrue();
        await Assert.That(result.CohortDays).IsNull();
        await Assert.That(result.Days[2].StageProgressPercent).IsEqualTo(5d);
    }

    [Test]
    public async Task RunSimulation_WithDistribution_PreservesExistingTrajectoryAndSummary()
    {
        var input = Input(30);
        var baseline = Run(Configuration(distribution: false), input);
        var result = Run(Configuration(), input);

        await Assert.That(result.Days.Select(day => day with { StageAbundances = null }).SequenceEqual(baseline.Days)).IsTrue();
        await Assert.That(result.Summary.OrderBy(entry => entry.Key).SequenceEqual(baseline.Summary.OrderBy(entry => entry.Key))).IsTrue();
    }

    [Test]
    public async Task RunSimulation_OverlappingGenerations_KeepsSameStageInDifferentGenerationsSeparate()
    {
        var config = Configuration();
        config.EggDD = config.LarvaeDD = config.PupaeDD = config.AdultDD = 5;
        var result = Run(config, Input(40, temperature: 5));

        await Assert.That(result.Days.Any(day => day.StageAbundances!
            .GroupBy(stage => stage.StageKey).Any(group => group.Select(stage => stage.Generation).Distinct().Count() > 1))).IsTrue();
        foreach (var day in result.Days)
        {
            await Assert.That(day.StageAbundances!.Select(stage => (stage.StageKey, stage.Generation)).Distinct().Count())
                .IsEqualTo(day.StageAbundances!.Count);
        }
    }

    /// <summary>Verifies generation boundaries for adult-overwintering species with and without a pupal stage.</summary>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RunSimulation_OverwinteringAdults_AdvanceGenerationsWithConfiguredAdultPosition(bool hasPupae)
    {
        var config = Configuration();
        config.OverwinteringAdultDD = 20;
        config.EggDD = config.LarvaeDD = config.PupaeDD = config.AdultDD = 20;
        if (!hasPupae)
            config.StageOrders = config.StageOrders.Where(stage => stage.StageName != StageKind.Pupae).ToList();

        var input = Input(28);
        var result = Run(config, input);
        var cycleDays = hasPupae ? 8 : 6;
        var expectedEggDays = Enumerable.Range(0, 28).Where(day => day >= 1 && (day - 1) % cycleDays == 0).ToArray();
        var eggEntries = result.Days.Where((day, index) => day.Stage == "Œuf"
            && (index == 0 || result.Days[index - 1].Stage != "Œuf")).ToArray();

        await Assert.That(eggEntries.Select(day => day.Date))
            .IsEquivalentTo(expectedEggDays.Select(day => input.Weather[day].Date));
        await Assert.That(eggEntries.Select(day => day.Generation))
            .IsEquivalentTo(Enumerable.Range(1, expectedEggDays.Length));
        foreach (var cohort in result.CohortDays!.GroupBy(day => day.CohortId))
        {
            var days = cohort.OrderBy(day => day.Date).ToArray();
            var entries = days.Where((day, index) => index == 0
                || day.StageKey != days[index - 1].StageKey || day.Generation != days[index - 1].Generation).ToArray();
            await Assert.That(entries.Select(day => (day.Generation, day.StageKey)).Distinct().Count())
                .IsEqualTo(entries.Length);
            await Assert.That(entries.Where(day => day.StageKey == Stages.Egg).Select(day => day.Generation))
                .IsEquivalentTo(Enumerable.Range(1, entries.Count(day => day.StageKey == Stages.Egg)));
        }
    }

    [Test]
    public async Task RunSimulationWithCohorts_ReportsSamePopulationSharesAsStandardEndpoint()
    {
        var input = Input(15);
        var standard = Run(Configuration(), input);
        var cohorts = DDRPModelService.RunSimulationWithCohorts(input, new EngineConfiguration(), Configuration());

        for (var index = 0; index < standard.Days.Count; index++)
            await Assert.That(standard.Days[index].StageAbundances!.SequenceEqual(cohorts.Days[index].StageAbundances!)).IsTrue();
        await Assert.That(standard.CohortDays!.SequenceEqual(cohorts.CohortDays!)).IsTrue();
        await Assert.That(cohorts.Days.All(day => day.StageProgressPercent is null)).IsTrue();
    }

    /// <summary>
    /// Bounded cohorts cover 99% of the population: the weighted means must divide by the weight sum,
    /// so weather and degree-days shared by every cohort are returned unchanged.
    /// </summary>
    [Test]
    public async Task RunSimulationWithCohorts_BoundedDistribution_KeepsSharedTemperaturesAndDegreeDays()
    {
        var config = Configuration();
        var parameters = new DDRPModel(config).SpeciesParams;
        var (_, weights, _, _) = DDRPExtension.ComputeCohortDegreeDayParameters(
            1, 60, 25, 200, "normal", 1.5, 7, CohortData.DefaultPercentage, parameters);

        var cohorts = DDRPModelService.RunSimulationWithCohorts(Input(30, temperature: 10), new EngineConfiguration(), config);

        await Assert.That(weights.Sum() < 0.995).IsTrue();
        foreach (var day in cohorts.Days)
        {
            await Assert.That(day.TemperatureMinimale).IsEqualTo(10f);
            await Assert.That(day.TemperatureMaximale).IsEqualTo(10f);
            await Assert.That(Math.Abs(day.DailyDegreeDay - 10) < 1e-9).IsTrue();
        }
    }

    /// <summary>
    /// The combined state is the weighted mean of the cohorts (weights summing to 0.99), and each event is dated
    /// by the weighted mean of the cohorts that reached it, like R ddrp_v3 weighted.mean.
    /// </summary>
    [Test]
    public async Task CombineCohortResults_WeightsBelowOne_ReturnsWeightedMeansAndEventDates()
    {
        var config = Configuration();
        config.PestEvents = [new PestEvent { StageName = StageKind.Egg, StageEventDD = 50, StageEventEn = "Egg hatch" }];
        var model = new DDRPModel(config, null, numCohorts: 3);
        var cell = new GeoHashService().Encode(44, 4, 5).ToString()!;
        model.AddLocation(cell);
        for (var day = 0; day < 60; day++)
            model.AddClimateData(cell, new DateOnly(2026, 1, 1).AddDays(day), tMax: 10, tMin: 10);
        double[] weights = [0.2, 0.3, 0.49];
        model.ModelCohortData.Weights = [.. weights];
        double[] emergenceDD = [15, 105, 205];
        for (var cohort = 0; cohort < weights.Length; cohort++)
            model.RunModelForCohort(cohort, [emergenceDD[cohort], 100, 100, 100, 100]);

        var combined = DDRPModelService.CombineCohortResults(model)[cell];

        var cohortStates = Enumerable.Range(0, weights.Length).Select(cohort => model.GetLocationResults(cell, cohort)).ToList();
        var eventDays = cohortStates.Select(state => state.ReachedEvents.Single(reached => reached.Key.Generation == 1).Value.DayNumber).ToList();
        var expectedEventDay = (int)Math.Round(eventDays.Select((day, cohort) => day * weights[cohort]).Sum() / weights.Sum());
        await Assert.That(eventDays.Distinct().Count()).IsEqualTo(weights.Length);
        await Assert.That(Math.Abs(combined.DdTotal - 600) < 1e-9).IsTrue();
        await Assert.That(combined.NumGen).IsEqualTo(
            (int)Math.Round(cohortStates.Select((state, cohort) => state.NumGen * weights[cohort]).Sum() / weights.Sum()));
        await Assert.That(combined.ReachedEvents.Single(reached => reached.Key.Generation == 1).Value).IsEqualTo(DateOnly.FromDayNumber(expectedEventDay));
    }

    [Test]
    public async Task RunSimulation_CohortDays_PreservesIndividualTrajectoriesAndOverlappingStages()
    {
        var input = Input(15);
        var configuration = Configuration();
        var result = Run(configuration, input);
        var model = new DDRPModel(configuration, cultureInfo: System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));
        model.Start(input);
        var parameters = model.SpeciesParams;
        var (_, weights, thresholds, stageDD) = DDRPExtension.ComputeCohortDegreeDayParameters(
            parameters.XDist1, parameters.XDist2, parameters.DistroMean, parameters.DistroVar,
            parameters.DistroShape, 1.5, 7, CohortData.DefaultPercentage, parameters);
        var location = model.LocationIds.Single();

        await Assert.That(result.CohortDays).IsNotNull();
        await Assert.That(result.CohortDays!.Count).IsEqualTo(7 * input.Weather.Count);
        await Assert.That(result.CohortDays.Select(day => (day.Date, day.CohortId)).Distinct().Count())
            .IsEqualTo(result.CohortDays.Count);
        await Assert.That(result.CohortDays.GroupBy(day => day.Date)
            .Any(days => days.Select(day => day.StageKey).Distinct().Count() > 1)).IsTrue();

        for (var cohort = 0; cohort < 7; cohort++)
        {
            var duration = Enumerable.Range(0, stageDD.Count).Select(stage => thresholds[cohort, stage]).ToArray();
            model.RunModelForCohort(cohort, duration);
            var expectedDays = model.GetLocationResults(location, cohort).DailyResults;
            var actualDays = result.CohortDays.Where(day => day.CohortId == cohort + 1).ToArray();
            for (var day = 0; day < expectedDays.Count; day++)
            {
                await Assert.That(actualDays[day].StageKey)
                    .IsEqualTo(parameters.StageOrder[expectedDays[day].LifeStage - 1]);
                await Assert.That(actualDays[day].Generation).IsEqualTo(expectedDays[day].NumGen);
                await Assert.That(actualDays[day].StageProgressPercent).IsEqualTo(expectedDays[day].StageProgressPercent);
                await Assert.That(actualDays[day].CohortWeight).IsEqualTo(weights[cohort] / weights.Sum());
                await Assert.That(actualDays[day].Date.Offset).IsEqualTo(TimeSpan.Zero);
            }
        }

        foreach (var day in result.CohortDays.GroupBy(day => day.Date))
            await Assert.That(Math.Abs(day.Sum(row => row.CohortWeight) - 1) < 1e-10).IsTrue();
        await Assert.That(result.CohortDays.First(day => day.StageKey == Stages.Egg).Stage).IsEqualTo("Œuf");
    }

    [Test]
    public async Task RunSimulation_CohortDays_PreservesNullProgressForZeroDuration()
    {
        var config = Configuration();
        config.EggDD = 0;
        var result = Run(config, Input(10));

        await Assert.That(result.CohortDays!.Any(day => day.StageKey == Stages.Egg
            && day.StageProgressPercent is null)).IsTrue();
    }

    [Test]
    public async Task RunSimulation_ZeroDuration_ReportsUndefinedProgress()
    {
        var config = Configuration(distribution: false);
        config.EggDD = 0;
        var result = Run(config, Input(3));

        await Assert.That(result.Days[2].StageProgressPercent).IsNull();
    }

    [Test]
    public async Task RunSimulation_ObligateDiapause_ClampsProgressAt100()
    {
        var config = Configuration(distribution: false);
        config.ObligateDiapause = true;
        config.OverwinteringStage = StageKind.OverwinteringLarvae;
        config.StageOrders.First().StageName = StageKind.OverwinteringLarvae;
        config.OverwinteringLarvaeDD = 25;
        config.EggDD = config.LarvaeDD = config.PupaeDD = config.AdultDD = 5;
        var result = Run(config, Input(20));

        await Assert.That(result.Days.Last().StageProgressPercent).IsEqualTo(100d);
        await Assert.That(result.Days.All(day => day.StageProgressPercent is >= 0 and <= 100)).IsTrue();
    }

    /// <summary>
    /// R ddrp_v3 pest event rule: an event at the full duration of its stage is reached, once per generation,
    /// on the day the stage completes.
    /// </summary>
    [Test]
    public async Task RunModelForCohort_EventAtStageDuration_IsReachedOncePerGeneration()
    {
        var (model, cell) = EventModel(new PestEvent { StageName = StageKind.Egg, StageEventDD = 100, StageEventEn = "Egg hatch" }, days: 100);

        model.RunModelForCohort(0, [25, 100, 100, 100, 100]);

        var reached = model.GetLocationResults(cell, 0).ReachedEvents.OrderBy(entry => entry.Key.Generation).ToList();
        await Assert.That(reached.Select(entry => entry.Key.Generation)).IsEquivalentTo([1, 2, 3]);
        // 10 DD per day: overwintering adults end on day 3 (5 DD carried over), eggs reach 100 DD on day 13,
        // then every 400 DD (one generation).
        await Assert.That(reached.Select(entry => entry.Value)).IsEquivalentTo(
            [new DateOnly(2026, 1, 13), new DateOnly(2026, 2, 22), new DateOnly(2026, 4, 3)]);
    }

    /// <summary>An event is never dated while the cohort is in another stage, whatever the cumulative degree-days.</summary>
    [Test]
    public async Task RunModelForCohort_EventOfLaterStage_WaitsForItsStage()
    {
        var (model, cell) = EventModel(new PestEvent { StageName = StageKind.Larvae, StageEventDD = 5, StageEventEn = "Young larvae" }, days: 30);

        model.RunModelForCohort(0, [25, 100, 100, 100, 100]);

        var state = model.GetLocationResults(cell, 0);
        var (occurrence, date) = state.ReachedEvents.Single();
        await Assert.That(occurrence.Generation).IsEqualTo(1);
        await Assert.That(date).IsEqualTo(new DateOnly(2026, 1, 14));
        await Assert.That(state.DailyResults.Single(day => day.Date == date).LifeStage).IsEqualTo(3);
    }

    /// <summary>An overwintering-stage event is a fraction of each cohort's own overwintering duration (R OWEventP).</summary>
    [Test]
    [Arguments(20, 1)]
    [Arguments(60, 3)]
    public async Task RunModelForCohort_OverwinteringEvent_IsFractionOfCohortDuration(double overwinteringDD, int expectedDay)
    {
        var (model, cell) = EventModel(new PestEvent
        {
            StageName = StageKind.OverwinteringAdult, StageEventDD = 0.5, StageEventEn = "Mid overwintering", IsOverwinterEvent = true
        }, days: 30);

        model.RunModelForCohort(0, [overwinteringDD, 100, 100, 100, 100]);

        var (occurrence, date) = model.GetLocationResults(cell, 0).ReachedEvents.Single();
        await Assert.That(occurrence.Generation).IsEqualTo(0);
        await Assert.That(date).IsEqualTo(new DateOnly(2026, 1, expectedDay));
    }

    /// <summary>An event above the duration of its stage cannot be reached: it is reported, not silently re-interpreted.</summary>
    [Test]
    public async Task RunSimulation_EventAboveStageDuration_IsReportedAndNotReached()
    {
        var config = Configuration(distribution: false);
        config.PestEvents = [new PestEvent { StageName = StageKind.Egg, StageEventDD = 150, StageEventEn = "Cumulative style" }];

        var result = Run(config, Input(100));

        await Assert.That(result.Events).IsEmpty();
        await Assert.That(result.Information.Single(entry => entry.Name == "PestEventConfigurationIssues").Value!)
            .Contains("exceeds the 100 DD of stage Egg");
    }

    /// <summary>Event dates expose their generation, stage and threshold; cohort days expose degree-days within the stage.</summary>
    [Test]
    public async Task RunSimulationWithCohorts_Events_ExposeGenerationStageAndDegreeDays()
    {
        var config = Configuration();
        config.PestEvents =
        [
            new PestEvent { StageName = StageKind.Egg, StageEventDD = 50, StageEventEn = "Mid egg" },
            new PestEvent { StageName = StageKind.OverwinteringAdult, StageEventDD = 1, StageEventEn = "Emergence", IsOverwinterEvent = true }
        ];

        var result = DDRPModelService.RunSimulationWithCohorts(Input(100), new EngineConfiguration(), config);

        var eggs = result.Events.Where(evt => evt.StageKey == Stages.Egg).ToList();
        await Assert.That(eggs.Select(evt => evt.Generation)).IsEquivalentTo(new int?[] { 1, 2, 3 });
        await Assert.That(eggs.All(evt => evt.DegreeDays == 50)).IsTrue();
        var emergence = result.Events.Single(evt => evt.StageKey == Stages.OverwinteringAdult);
        await Assert.That(emergence.Generation).IsEqualTo(0);
        await Assert.That(emergence.DegreeDays).IsEqualTo(25d);
        await Assert.That(result.CohortDays!.All(day => day.StageDegreeDays >= 0
            && day.StageDurationDegreeDays > 0 && day.StageDegreeDays < day.StageDurationDegreeDays)).IsTrue();
        await Assert.That(result.Information.Any(entry => entry.Name == "PestEventConfigurationIssues")).IsFalse();
    }

    private static (DDRPModel Model, string Cell) EventModel(PestEvent pestEvent, int days)
    {
        var config = Configuration(distribution: false);
        config.PestEvents = [pestEvent];
        var model = new DDRPModel(config, null, numCohorts: 1);
        var cell = new GeoHashService().Encode(44, 4, 5).ToString()!;
        model.AddLocation(cell);
        for (var day = 0; day < days; day++)
            model.AddClimateData(cell, new DateOnly(2026, 1, 1).AddDays(day), tMax: 10, tMin: 10);
        return (model, cell);
    }

    private static DdrpSimulationOutput Run(DdrpConfiguration config, DdrpSimulationInput input)
        => DDRPModelService.RunSimulation(input, new EngineConfiguration(), config);

    private static DdrpSimulationInput Input(int days, float temperature = 10)
        => new(1, 44, 4, "fr-FR", Enumerable.Range(0, days).Select(day => new DdrpWeatherDayInput(
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddDays(day),
            temperature, temperature, temperature)).ToList());

    private static DdrpConfiguration Configuration(bool distribution = true) => new()
    {
        DDCalculationType = "average", LowerDevelopmentThreshold = 0, UpperDevelopmentThreshold = 40,
        OverwinteringStage = StageKind.OverwinteringAdult, OverwinteringAdultDD = 25,
        EggDD = 100, LarvaeDD = 100, PupaeDD = 100, AdultDD = 100,
        EmergenceDistributionMean = distribution ? 25 : null,
        EmergenceDistributionVar = distribution ? 200 : null,
        EmergenceDistributionLowerBound = distribution ? 1 : null,
        EmergenceDistributionUpperBound = distribution ? 60 : null,
        EmergenceDistributionShape = distribution ? "normal" : null,
        StageOrders = new[] { StageKind.OverwinteringAdult, StageKind.Egg, StageKind.Larvae, StageKind.Pupae, StageKind.Adult }
            .Select((stage, index) => new StageOrder { StageName = stage, OrderIndex = index }).ToList()
    };
}
