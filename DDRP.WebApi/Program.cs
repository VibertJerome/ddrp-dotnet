using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using DDRP.WebApi.Metadata;
using DDRP.WebApi.Catalog;
using DDRP.Engine.Simulation;
using DDRP.EF.Model;
using DDRP.EF;

var builder = WebApplication.CreateBuilder(args);
var metadata = DdrpMetadataOptions.FromConfiguration(builder.Configuration.GetSection(DdrpMetadataOptions.SectionName));

////builder.Configuration.SetBasePath(Directory.GetCurrentDirectory());
////IHostEnvironment env = builder.Environment;
////builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
////    .AddJsonFile($"appsettings.{env.EnvironmentName}.json", optional: true, reloadOnChange: true);

var connectionString = Environment.GetEnvironmentVariable("DDRP_CONNECTION_STRING");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("The DDRP_CONNECTION_STRING environment variable is required.");
}

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddDbContextFactory<DdrpContext>(options => options.UseSqlServer(connectionString));

var app = builder.Build();
////app.MapOpenApi();

app.MapGet("/health", () => Results.Ok(DdrpMetadataResponses.CreateHealth(metadata)))
    .WithName("Health")
    .WithSummary("Reports service health")
    .Produces(StatusCodes.Status200OK);

app.MapGet("/version", () => Results.Ok(DdrpMetadataResponses.CreateVersion(metadata)))
    .WithName("Version")
    .WithSummary("Reports service version and source metadata")
    .Produces(StatusCodes.Status200OK);

app.MapGet("/open-source", () => Results.Ok(DdrpMetadataResponses.CreateOpenSource(metadata)))
    .WithName("OpenSource")
    .WithSummary("Reports open-source license and source availability metadata")
    .Produces(StatusCodes.Status200OK);

var api = app.MapGroup("/api").WithTags("DDRP");
api.MapModelCatalogEndpoints();
api.MapModelVersionEndpoints();

api.MapPost("/simulations/run", async (DdrpSimulationInput input, IDbContextFactory<DdrpContext> dbFactory) =>
{
    if (input.Weather.Count == 0)
    {
        return Results.BadRequest("At least one weather record is required.");
    }

    // The default identifier (0) is shared by every configuration without a public id: it never exposes a model.
    if (!PublicModelId.IsExposed(input.EngineConfigurationId))
    {
        return Results.NotFound($"EngineConfiguration {input.EngineConfigurationId} was not found.");
    }

    await using var db = await dbFactory.CreateDbContextAsync().ConfigureAwait(false);

    var engineConfiguration = await db.EngineConfigurations
        .AsNoTracking()
        .Include(e => e.DdrpConfigurations)
            .ThenInclude(c => c.StageOrders)
        .Include(e => e.DdrpConfigurations)
            .ThenInclude(c => c.PestEvents)
        .Include(e => e.ClimateSuitabilityConfigurations)
        .FirstOrDefaultAsync(e => e.ModelId == input.EngineConfigurationId)
        .ConfigureAwait(false);

    if (engineConfiguration is null)
    {
        return Results.NotFound($"EngineConfiguration {input.EngineConfigurationId} was not found.");
    }

    var ddrpConfiguration = DdrpConfiguration.SelectForRun(engineConfiguration.DdrpConfigurations);

    if (ddrpConfiguration is null)
    {
        return Results.BadRequest($"EngineConfiguration {input.EngineConfigurationId} has no published DDRP configuration.");
    }

    var response = DDRPModelService.RunSimulation(input, engineConfiguration, ddrpConfiguration);
    return Results.Ok(response);
})
.WithName("RunSimulation")
.WithSummary("Runs a DDRP simulation")
.WithDescription("Runs one DDRP simulation from an engine configuration and daily weather input.")
.Produces<DdrpSimulationOutput>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status404NotFound);

api.MapPost("/simulations/run-with-cohorts", async (DdrpSimulationInput input, IDbContextFactory<DdrpContext> dbFactory) =>
{
    if (input.Weather.Count == 0)
    {
        return Results.BadRequest("At least one weather record is required.");
    }

    // The default identifier (0) is shared by every configuration without a public id: it never exposes a model.
    if (!PublicModelId.IsExposed(input.EngineConfigurationId))
    {
        return Results.NotFound($"EngineConfiguration {input.EngineConfigurationId} was not found.");
    }

    await using var db = await dbFactory.CreateDbContextAsync().ConfigureAwait(false);

    var engineConfiguration = await db.EngineConfigurations
        .AsNoTracking()
        .Include(e => e.DdrpConfigurations)
            .ThenInclude(c => c.StageOrders)
        .Include(e => e.DdrpConfigurations)
            .ThenInclude(c => c.PestEvents)
        .Include(e => e.ClimateSuitabilityConfigurations)
        .FirstOrDefaultAsync(e => e.ModelId == input.EngineConfigurationId)
        .ConfigureAwait(false);

    if (engineConfiguration is null)
    {
        return Results.NotFound($"EngineConfiguration {input.EngineConfigurationId} was not found.");
    }

    var ddrpConfiguration = DdrpConfiguration.SelectForRun(engineConfiguration.DdrpConfigurations);

    if (ddrpConfiguration is null)
    {
        return Results.BadRequest($"EngineConfiguration {input.EngineConfigurationId} has no published DDRP configuration.");
    }

    var response = DDRPModelService.RunSimulationWithCohorts(input, engineConfiguration, ddrpConfiguration);
    return Results.Ok(response);
})
.WithName("RunSimulationWithCohorts")
.WithSummary("Runs a cohort-based DDRP simulation")
.WithDescription("Uses 200 cohorts for an unbounded log-normal distribution, or the historical 7 cohorts " +
    "on the bounded interval for other configurations, using the configured cohort percentage (99% by default, as in R ddrp_v3). " +
    "Per-cohort degree-day thresholds are derived from the species emergence distribution, " +
    "and daily results are the population-weighted average across all cohorts.")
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

if (app.Environment.IsDevelopment() || app.Environment.EnvironmentName == "DevelopmentMachine")
{
    app.MapOpenApi();           
    app.MapScalarApiReference(options =>
    {
        options
        .WithTitle("Open API - Scalar")
        .WithTheme(ScalarTheme.BluePlanet)
        .WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });

    app.MapGet("/", () => Results.Redirect("/scalar"))
       .ExcludeFromDescription();
}

app.Run();

// MapCrudEndpoints is a generic local function that registers the 5 standard REST endpoints
// (GET all, GET by id, POST, PUT, DELETE) for any EF entity type in a single call, avoiding repetition.
//
// Parameters:
//   group           - The URL route group and OpenAPI tag (e.g. api.MapGroup("/engine-configurations"))
//   setSelector     - Picks the right DbSet from the context (e.g. db => db.EngineConfigurations)
//   keyPropertyName - The EF primary key name as a string, used by EF.Property<int>() for dynamic
//                     filtering. A string is required because the generic constraint is only
//                     "where TEntity : class" - there is no shared interface exposing Id.
//   getId           - Reads the PK value from an entity instance (e.g. e => e.Id)
//   setId           - Writes the PK value into an entity instance (e.g. (e, id) => e.Id = id)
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
