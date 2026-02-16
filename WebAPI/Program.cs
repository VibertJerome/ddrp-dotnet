using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Ddrp_Dotnet.EF.Data;
using Ddrp_Dotnet.EF.Model;

var builder = WebApplication.CreateBuilder(args);

var connectionString = Environment.GetEnvironmentVariable("DDRP_CONNECTION_STRING");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("The DDRP_CONNECTION_STRING environment variable is required.");
}

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddDbContextFactory<DdrpContext>(options => options.UseSqlServer(connectionString));

var app = builder.Build();
app.MapOpenApi();

var api = app.MapGroup("/api").WithTags("DDRP");

api.MapPost("/simulations/run", async (DdrpSimulationInput input, IDbContextFactory<DdrpContext> dbFactory) =>
{
    if (input.Weather.Count == 0)
    {
        return Results.BadRequest("At least one weather record is required.");
    }

    await using var db = await dbFactory.CreateDbContextAsync().ConfigureAwait(false);

    var engineConfiguration = await db.EngineConfigurations
        .AsNoTracking()
        .Include(e => e.DdrpConfigurations)
            .ThenInclude(c => c.StageOrders)
        .FirstOrDefaultAsync(e => e.Id == input.EngineConfigurationId)
        .ConfigureAwait(false);

    if (engineConfiguration is null)
    {
        return Results.NotFound($"EngineConfiguration {input.EngineConfigurationId} was not found.");
    }

    var ddrpConfiguration = engineConfiguration.DdrpConfigurations
        .OrderBy(c => c.Order ?? int.MaxValue)
        .ThenBy(c => c.Id)
        .FirstOrDefault();

    if (ddrpConfiguration is null)
    {
        return Results.BadRequest($"EngineConfiguration {input.EngineConfigurationId} has no DDRP configuration.");
    }

    var response = DdrpSimulationRunner.Run(input, engineConfiguration, ddrpConfiguration);
    return Results.Ok(response);
})
.WithName("RunSimulation")
.WithSummary("Runs a DDRP simulation")
.WithDescription("Runs one DDRP simulation from an engine configuration and daily weather input.")
.Produces<DdrpSimulationOutput>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status404NotFound);

MapCrudEndpoints(
    api.MapGroup("/engine-configurations").WithTags("EngineConfigurations"),
    db => db.EngineConfigurations,
    "Id",
    e => e.Id,
    (e, id) => e.Id = id);

MapCrudEndpoints(
    api.MapGroup("/ddrp-configurations").WithTags("DdrpConfigurations"),
    db => db.DdrpConfigurations,
    "Id",
    e => e.Id,
    (e, id) => e.Id = id);

MapCrudEndpoints(
    api.MapGroup("/climate-suitability-configurations").WithTags("ClimateSuitabilityConfigurations"),
    db => db.ClimateSuitabilityConfigurations,
    "Id",
    e => e.Id,
    (e, id) => e.Id = id);

MapCrudEndpoints(
    api.MapGroup("/pest-events").WithTags("PestEvents"),
    db => db.PestEvents,
    "Id",
    e => e.Id,
    (e, id) => e.Id = id);

MapCrudEndpoints(
    api.MapGroup("/stage-orders").WithTags("StageOrders"),
    db => db.StageOrders,
    "Id",
    e => e.Id,
    (e, id) => e.Id = id);

app.Run();

static void MapCrudEndpoints<TEntity>(
    RouteGroupBuilder group,
    Func<DdrpContext, DbSet<TEntity>> setSelector,
    string keyPropertyName,
    Func<TEntity, int> getId,
    Action<TEntity, int> setId)
    where TEntity : class
{
    group.MapGet("/", async (IDbContextFactory<DdrpContext> dbFactory) =>
    {
        await using var db = await dbFactory.CreateDbContextAsync().ConfigureAwait(false);
        var items = await setSelector(db).AsNoTracking().ToListAsync().ConfigureAwait(false);
        return Results.Ok(items);
    })
    .WithSummary($"Lists {typeof(TEntity).Name} entities")
    .Produces(StatusCodes.Status200OK);

    group.MapGet("/{id:int}", async (int id, IDbContextFactory<DdrpContext> dbFactory) =>
    {
        await using var db = await dbFactory.CreateDbContextAsync().ConfigureAwait(false);

        var item = await setSelector(db).AsNoTracking()
            .FirstOrDefaultAsync(e => EF.Property<int>(e, keyPropertyName) == id)
            .ConfigureAwait(false);
        return item is null ? Results.NotFound() : Results.Ok(item);
    })
    .WithSummary($"Gets one {typeof(TEntity).Name} entity")
    .Produces(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

    group.MapPost("/", async (TEntity entity, IDbContextFactory<DdrpContext> dbFactory) =>
    {
        await using var db = await dbFactory.CreateDbContextAsync().ConfigureAwait(false);
        setId(entity, 0);
        setSelector(db).Add(entity);
        await db.SaveChangesAsync().ConfigureAwait(false);
        var id = getId(entity);
        return Results.Created($"{id}", entity);
    })
    .WithSummary($"Creates one {typeof(TEntity).Name} entity")
    .Produces(StatusCodes.Status201Created);

    group.MapPut("/{id:int}", async (int id, TEntity input, IDbContextFactory<DdrpContext> dbFactory) =>
    {
        await using var db = await dbFactory.CreateDbContextAsync().ConfigureAwait(false);
        var current = await setSelector(db)
            .FirstOrDefaultAsync(e => EF.Property<int>(e, keyPropertyName) == id)
            .ConfigureAwait(false);
        if (current is null)
        {
            return Results.NotFound();
        }

        setId(input, id);
        db.Entry(current).CurrentValues.SetValues(input);
        await db.SaveChangesAsync().ConfigureAwait(false);
        return Results.Ok(current);
    })
    .WithSummary($"Updates one {typeof(TEntity).Name} entity")
    .Produces(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status404NotFound);

    group.MapDelete("/{id:int}", async (int id, IDbContextFactory<DdrpContext> dbFactory) =>
    {
        await using var db = await dbFactory.CreateDbContextAsync().ConfigureAwait(false);
        var current = await setSelector(db)
            .FirstOrDefaultAsync(e => EF.Property<int>(e, keyPropertyName) == id)
            .ConfigureAwait(false);
        if (current is null)
        {
            return Results.NotFound();
        }

        setSelector(db).Remove(current);
        await db.SaveChangesAsync().ConfigureAwait(false);
        return Results.NoContent();
    })
    .WithSummary($"Deletes one {typeof(TEntity).Name} entity")
    .Produces(StatusCodes.Status204NoContent)
    .Produces(StatusCodes.Status404NotFound);
}

/// <summary>
/// Provides simulation execution for DDRP using weather data and one engine configuration.
/// </summary>
public static class DdrpSimulationRunner
{
    /// <summary>
    /// Runs one simulation and returns chronological results and summary values.
    /// </summary>
    public static DdrpSimulationOutput Run(DdrpSimulationInput input, EngineConfiguration engineConfiguration, DdrpConfiguration ddrpConfiguration)
    {
        var orderedWeather = input.Weather.OrderBy(w => w.Date).ToList();
        var stageSequence = ResolveStageSequence(ddrpConfiguration);

        var stageThresholds = stageSequence.ToDictionary(
            stage => stage,
            stage => ResolveStageThreshold(stage, ddrpConfiguration));

        var degreeDayRecords = new List<DdrpSimulationDayResult>(orderedWeather.Count);
        var ldt = ddrpConfiguration.LowerDevelopmentThreshold ?? 0d;
        var udt = ddrpConfiguration.UpperDevelopmentThreshold;

        double accumulated = 0d;
        var currentStage = stageSequence.Count > 0 ? stageSequence[0] : StageKind.OverwinteringAdult;

        var generationThreshold = stageSequence.Sum(stage => Math.Max(0d, stageThresholds[stage]));
        if (generationThreshold <= 0d)
        {
            generationThreshold = double.MaxValue;
        }

        foreach (var weather in orderedWeather)
        {
            var dailyDegreeDay = CalculateDailyDegreeDay(weather.TemperatureMinimale, weather.TemperatureMaximale, ldt, udt);
            accumulated += dailyDegreeDay;

            var stage = ResolveCurrentStage(stageSequence, stageThresholds, accumulated, currentStage);
            currentStage = stage;

            var generation = generationThreshold == double.MaxValue
                ? 1
                : (int)Math.Floor(accumulated / generationThreshold) + 1;

            degreeDayRecords.Add(new DdrpSimulationDayResult(
                weather.Date,
                weather.TemperatureMinimale,
                weather.TemperatureMaximale,
                weather.TemperatureMoyenne,
                dailyDegreeDay,
                accumulated,
                stage.ToString(),
                generation));
        }

        var summary = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["EngineConfigurationId"] = engineConfiguration.Id.ToString(CultureInfo.InvariantCulture),
            ["LatinName"] = engineConfiguration.LatinName,
            ["StartDate"] = ddrpConfiguration.StartDate,
            ["FinalStage"] = currentStage.ToString(),
            ["TotalDegreeDays"] = accumulated.ToString("F2", CultureInfo.InvariantCulture),
            ["SimulatedDays"] = degreeDayRecords.Count.ToString(CultureInfo.InvariantCulture),
        };

        return new DdrpSimulationOutput(
            input.EngineConfigurationId,
            input.Latitude,
            input.Longitude,
            input.CultureUI,
            degreeDayRecords,
            summary);
    }

    private static StageKind ResolveCurrentStage(
        IReadOnlyList<StageKind> stages,
        IReadOnlyDictionary<StageKind, double> stageThresholds,
        double accumulated,
        StageKind currentStage)
    {
        if (stages.Count == 0)
        {
            return currentStage;
        }

        var stage = stages[0];
        var cursor = 0d;

        foreach (var candidate in stages)
        {
            var threshold = Math.Max(0d, stageThresholds[candidate]);
            if (accumulated < cursor + threshold || threshold == 0d)
            {
                stage = candidate;
                break;
            }

            cursor += threshold;
            stage = candidate;
        }

        if (stage == stages[^1] && accumulated >= cursor + Math.Max(0d, stageThresholds[stage]))
        {
            return stages[0];
        }

        return stage;
    }

    private static double CalculateDailyDegreeDay(float minTemperature, float maxTemperature, double lowerThreshold, double? upperThreshold)
    {
        var mean = (minTemperature + maxTemperature) / 2d;

        if (upperThreshold.HasValue && upperThreshold.Value > lowerThreshold)
        {
            mean = Math.Clamp(mean, lowerThreshold, upperThreshold.Value);
        }

        return Math.Max(0d, mean - lowerThreshold);
    }

    private static List<StageKind> ResolveStageSequence(DdrpConfiguration configuration)
    {
        var ordered = configuration.StageOrders
            .OrderBy(so => so.OrderIndex)
            .Select(so => so.StageName)
            .ToList();

        if (ordered.Count > 0)
        {
            return ordered;
        }

        return configuration.OverwinteringStage switch
        {
            StageKind.OverwinteringEgg => [StageKind.OverwinteringEgg, StageKind.Egg, StageKind.Larvae, StageKind.Pupae, StageKind.Adult],
            StageKind.OverwinteringLarvae => [StageKind.OverwinteringLarvae, StageKind.Egg, StageKind.Larvae, StageKind.Pupae, StageKind.Adult],
            StageKind.OverwinteringPupae => [StageKind.OverwinteringPupae, StageKind.Egg, StageKind.Larvae, StageKind.Pupae, StageKind.Adult],
            _ => [StageKind.OverwinteringAdult, StageKind.Egg, StageKind.Larvae, StageKind.Pupae, StageKind.Adult],
        };
    }

    private static double ResolveStageThreshold(StageKind stage, DdrpConfiguration configuration)
    {
        return stage switch
        {
            StageKind.OverwinteringEgg => configuration.OverwinteringEggDD ?? 0d,
            StageKind.OverwinteringLarvae => configuration.OverwinteringLarvaeDD ?? 0d,
            StageKind.OverwinteringPupae => configuration.OverwinteringPupaeDD ?? 0d,
            StageKind.OverwinteringAdult => configuration.OverwinteringAdultDD ?? 0d,
            StageKind.Egg => configuration.EggDD ?? 0d,
            StageKind.Larvae => configuration.LarvaeDD ?? 0d,
            StageKind.Pupae => configuration.PupaeDD ?? 0d,
            StageKind.Adult => configuration.AdultDD ?? 0d,
            _ => 0d,
        };
    }
}

/// <summary>
/// Input payload for one DDRP simulation execution.
/// </summary>
public sealed record class DdrpSimulationInput(
    int EngineConfigurationId,
    double Latitude,
    double Longitude,
    string? CultureUI,
    List<DdrpWeatherDayInput> Weather);

/// <summary>
/// Daily weather input used by the simulation endpoint.
/// </summary>
public sealed record class DdrpWeatherDayInput(
    DateTimeOffset Date,
    float TemperatureMinimale,
    float TemperatureMaximale,
    float TemperatureMoyenne,
    float Precipitations = 0f);

/// <summary>
/// Output payload of one DDRP simulation execution.
/// </summary>
public sealed record class DdrpSimulationOutput(
    int EngineConfigurationId,
    double Latitude,
    double Longitude,
    string? CultureUI,
    List<DdrpSimulationDayResult> Days,
    IDictionary<string, string> Summary);

/// <summary>
/// Simulated daily result for one day.
/// </summary>
public sealed record class DdrpSimulationDayResult(
    DateTimeOffset Date,
    float TemperatureMinimale,
    float TemperatureMaximale,
    float TemperatureMoyenne,
    double DailyDegreeDay,
    double AccumulatedDegreeDay,
    string Stage,
    int Generation);
