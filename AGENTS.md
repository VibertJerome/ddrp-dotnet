# DDRP — Agent Instructions

Canonical instructions shared by Claude Code (`CLAUDE.md` imports this file) and Codex. Keep shared rules here only.

## Project in brief

- DDRP (Degree-Day, establishment Risk and Pest event mapping) is a C# rewrite of the R model [ddrp_v3](https://github.com/bbarker505/ddrp_v3): degree-day accumulation, overwintering emergence cohorts, life-stage progression, pest events and climate stress.
- **Parity requirement**: with an R-compatible configuration, the C# engine must reproduce ddrp_v3 results. CTIFL extensions (200 cohorts, F0 maturation CDF, photoperiod biofix...) are intentional divergences. See [.agents/rules/r-parity.md](.agents/rules/r-parity.md).
- PMFL (separate CTIFL platform) consumes this engine and owns the public model IDs.
- Active projects (`DDRP.slnx`): `DDRP.Engine` (engine), `DDRP.WebApi` (minimal API), `DDRP.EF` (EF Core, SQL Server), `DDRP.UnitTests`.
- `POC/app.cs` is an **independent prototype** with its own copies of `DDRPModel`, `MapService`, etc. Never use it as a reference for production code.
- Domain glossary and business invariants: [.agents/rules/ddrp-domain.md](.agents/rules/ddrp-domain.md). Read it before touching engine, calibration or API contracts.

## Where to look

Default search scope: `DDRP.Engine`, `DDRP.WebApi`, `DDRP.EF`, `DDRP.UnitTests`. Read `POC/`, `DDRP.EF/Migrations/`, `Docs/ModelAnalyses/`, `BackwardCompatibility/`, workbooks, PDFs and GeoJSON only when the request is about them. Never edit generated files (`*.Designer.cs`, `DdrpSnapshot.cs`) by hand.

| Request | Start with | Tests / reference |
| --- | --- | --- |
| Simulation route and contract | `DDRP.WebApi/Program.cs`, `DDRP.Engine/Simulation/SimulationDtos.cs`, `DDRP.Engine/Simulation/DDRPModelService.cs` | `DDRPStagePopulationTests.cs` |
| Degree-days (average, triangle, sine) | `DDRP.Engine/DegreeDays/DegreeDayExtension.cs`, `DegreeDayMethod.cs` | `DegreeDayExtensionTest.cs` |
| Biofix and photoperiod | `DDRP.Engine/Photoperiod/Photoperiod.cs`, `DDRPModel.RunDailyLoop` | `PhotoperiodTest.cs`, `HalyomorphaCalibrationTests.cs` |
| Cohort distribution, F0 maturation | `DDRP.Engine/Cohorts/DDRPExtension.cs`, `CohortDistrib.cs`, `MathExtension.cs` | `DDRPExtensionTests.cs`, `CohortDistributionTests.cs` |
| Stage progression, climate stress | `DDRPModel.ProcessLifestageProgression`, `ProcessClimateStress` | `DDRPStagePopulationTests.cs` |
| Aggregation, cohort trajectories | `DDRPModelService.CombineCohortDailyResults`, `GetCohortDailyResults` | `DDRPStagePopulationTests.cs` |
| SAFRAN weather import | `DDRP.Engine/Weather/WeatherDataService.cs`, `DataRecord.cs`, `CoordinateRecord.cs` | `WeatherDataServiceTests.cs` |
| GeoJSON / Voronoi maps | `DDRP.Engine/Maps/MapService.cs`, `GeoHashService.cs` | `MapServiceTests.cs`, `GeoHashServiceTests.cs` |
| Entities and schema | `DDRP.EF/Model`, `DDRP.EF/DdrpContext.cs`, then relevant migration | — |
| Health / version / open-source info | `DDRP.WebApi/Metadata/DdrpMetadata.cs` | `WebApi/DdrpMetadataResponsesTests.cs` |
| Species calibration | `Docs/ModelAnalyses/ReadMe.md`, skill `species-calibration` | `HalyomorphaCalibrationTests.cs` |
| Parity with R ddrp_v3 | `BackwardCompatibility/RParity/`, skill `r-parity` | `RParityTests.cs`, goldens in `DDRP.UnitTests/Reference/RParity` |

`Docs/Engine/ReadMe.md` is the canonical engine documentation; the code wins if they disagree. `LisezMoi.md` files are identical copies: read the `ReadMe.md` only, and copy it over the `LisezMoi.md` after editing. HTTP examples for every route: `DDRP.WebApi/ddrp-api.http`.

## File organization and naming

These rules apply to every addition, move or rename; `ProjectConventionsTests` (`DDRP.UnitTests/Conventions/`) checks them and lists every offending path.

- **Projects**: folder `DDRP` or `DDRP.<Module>` at the solution root, project file `<folder>.csproj` (no prefix: `DDRP.Engine/DDRP.Engine.csproj`). The assembly, the executable and the root namespace keep that default name: no `AssemblyName` or `RootNamespace` override. Always write `DDRP` in this casing in folder, project and namespace names (never `Ddrp`, `Ddrp_Dotnet`, nor a `Ctifl.` or `Pmfl.` prefix).
- **Namespaces**: root namespace + folder path (`DDRP.Engine/Cohorts/CohortDistrib.cs` → `DDRP.Engine.Cohorts`). Generated EF migrations (`DDRP.EF/Migrations/`) keep the namespace they were generated with.
- **Folders**: PascalCase, grouped by feature or source (`Simulation`, `Cohorts`, `DegreeDays`, `Photoperiod`, `Weather`, `Maps`, `Species`, `Output`, `Metadata`, `Catalog`, `Model`). Platform exceptions: `wwwroot`, `Properties`, `bin`, `obj`, `artifacts` and dot-folders. Put a new file in the matching feature folder, or create one, rather than at the project root.
- **Project root**: only the `.csproj`, `Program.cs`, assembly-level files (`GlobalUsings.cs`), the `DbContext` and its design-time factory, `appsettings*.json`, `web.config` and `.http` files. No documentation inside a project.
- **Tests**: `DDRP.UnitTests` mirrors the tested code, one top folder per module (`Engine/Cohorts/` tests `DDRP.Engine/Cohorts/`, `WebApi/Catalog/` tests `DDRP.WebApi/Catalog/`); structure tests go in `Conventions/`, shared helpers in `Support/` (`RepositoryPaths`, `RParityData`), R golden data in `Reference/`.
- **Solution root**: `README.md`, `AGENTS.md`, `CLAUDE.md`, `LICENSE`, `Directory.*.props`, `global.json`, `DDRP.slnx` and tooling files (`.gitignore`, `.config/dotnet-tools.json`, `*.code-workspace`). Documentation in `Docs/` (`Engine/`, `ModelAnalyses/`, `Compliance/`, and `Architecture/`, `Architecture/Adr/`, `Plans/`, `Historique/` when needed), dated reviews in `Review/` (`YYYY-MM-DD-<subject>.md`), change log in `Changes/`, operations in `Operations/`. Other root folders: `BackwardCompatibility/` (R parity harness, historical ddrp_v3 sources in `DdrpV3/`), `POC/` (independent prototype), `recaps/` (recap skill).
- **Moves**: always `svn move` (case-only renames included, on the whole folder) to keep history, then update `DDRP.slnx`, `ProjectReference`, `InternalsVisibleTo`, relative Markdown links, `dotnet` commands in the documentation and scripts (`BackwardCompatibility/RParity/run_all.ps1`, user-level `ctifl-site-deployment` skill, `projects/ddrp.json`). Do not rewrite historical snapshots (`Review/`, `recaps/`, `Docs/Historique/`).

## Key rules

- **Encoding**: all text files UTF-8 without BOM; fix broken accents when found.
- **Line endings**: keep each file's line endings (CRLF or LF). In Git Bash, `sed -i` rewrites a CRLF file as LF: use `sed -i -b`, or the editor tool, on existing files; never rewrite an existing file with a heredoc or `cat >`, which write LF.
- **Language**: code, identifiers, XML docs, comments and commit messages in English. `<summary>` XML docs on all public members.
- **Code style**: target framework as set in the `.csproj` files (keep all projects aligned), latest C#, nullable enabled, collection expressions. NuGet versions only in `Directory.Packages.props`.
- **Native AOT / trimming**: a portability goal (not yet a verified publish mode). Do not add reflection-heavy code or dependencies that would block it.
- **Open source**: no secrets, connection strings or personal data in code or config files. Use environment variables.

### Dates

- API contracts use `DateTimeOffset`; instants are normalized to UTC (`input.Timestamp.UtcDateTime`) for storage and computation.
- **Weather days are calendar days, not instants**: convert with `DateOnly.FromDateTime(value.Date)`, never through `.UtcDateTime` (it shifts the day; see `DDRPModel.RunSingleLocation`).
- Culture: display in the user's culture; compute and store culture-invariant.

### Database

- EF Core with SQL Server (`DdrpContext`); connection string from `DDRP_CONNECTION_STRING`. Development database: `MSSQL_DDRP_DEV`.
- Read-only queries use `AsNoTracking()`. Writes are done directly with EF in `DDRP.WebApi/Program.cs` handlers (there is no `DatabaseManagerService`).
- New entity: map it with its schema (`api` or `ddrp`): `modelBuilder.Entity<X>().ToTable("X", "ddrp");`.
- Keep queries portable (PostgreSQL is a future target, not a current requirement).
- Agents may query the dev database **read-only**: through a SQL MCP server when one is configured, otherwise with `sqlcmd` (integrated auth), parsing the env var at runtime and never printing it:

```powershell
$kv = @{}; $env:DDRP_CONNECTION_STRING -split ';' | ? { $_ } | % { $p = $_ -split '=',2; $kv[$p[0].Trim()] = $p[1].Trim() }
sqlcmd -S $kv['Data Source'] -d $kv['Initial Catalog'] -E -C -K ReadOnly -W -Q "SET NOCOUNT ON; SELECT TOP 5 Id, ModelId FROM api.EngineConfiguration;"
```

- Never run INSERT/UPDATE/DELETE/DDL from an agent; schema and data changes go through EF migrations.

### Web API

- Minimal APIs; route groups in `DDRP.WebApi/Program.cs`. `EngineConfigurationId` in `DdrpSimulationInput` holds the **public PMFL model ID**, not `EngineConfiguration.Id`.
- Do not rename public JSON fields without versioning or a compatible alias.

### Tests

- TUnit only for new tests, running on Microsoft Testing Platform. No mocking library: write pure tests on real engine objects.
- Style, as in `DDRP.UnitTests/Engine/Simulation/DDRPStagePopulationTests.cs`:

```csharp
[Test]
[Arguments("normal")]
public async Task RunSimulation_WithDistribution_NormalizesTo100(string shape)
{
    // Arrange / Act
    var result = Run(Configuration(shape), Input(10));
    // Assert
    await Assert.That(result.CohortDays).IsNotNull();
}
```

- Name tests `Method_Scenario_ExpectedOutcome`; keep them isolated from SQL Server and the network.

## Validation

From the repository root:

```powershell
dotnet build DDRP.slnx
dotnet test --project DDRP.UnitTests/DDRP.UnitTests.csproj
```

`global.json` selects the Microsoft Testing Platform runner (required for `dotnet test --project`). Pass MTP options directly (no `--` separator); filter with `--treenode-filter`. Skipped R-parity cases are expected: they are the registered divergences in `.agents/rules/r-parity.md`. Existing build warnings (CS8618, CS8714) are known. If the build fails with MSB3027 "file is locked by DDRP.WebApi", the API is running: ask the user to stop it, or build with `--artifacts-path TestResults/<name>` inside the repository (tests that walk up to `DDRP.slnx` fail from a folder outside it), and delete that folder afterwards.

## Version control

- The working copy is SVN-first (repository root `D:\CtiflSvn`, path `^/DDRP`). Git (`github.com/VibertJerome/ddrp-dotnet`) is used periodically to publish coherent sets of changes.
- **Never commit (SVN or Git) or push without explicit authorization.**
- Before an authorized SVN commit: review changes, check for breaking changes, run `svn status`, `svn info`, `svn log -l 1`. Remember `svn add` / `svn delete` for new or removed files. Check that no file's line endings changed: a diff showing every line of a file as changed means they did (on the CTIFL workstation, `pwsh D:\CtiflSvn\PMFL\.github\scripts\Restore-SvnLineEndings.ps1 -Path . -Fix` restores them).
- Before an authorized Git publication: review changes, run `git status` and `git log -1`.
- Message format: `Ddrp, {ProjectName}: {goal-oriented summary}`; one paragraph per project, one sub-item per subject:

```text
Ddrp, Engine: Fix cohort weighting for bounded distributions
Ddrp, Web API:
* Update simulation DTO documentation
* Fix serialization of null cohort days
```

## Agent tooling

- Shared skills live in `.agents/skills/`, sub-agents in `.agents/agents/`, domain rules in `.agents/rules/`. Codex reads `.agents/skills` directly.
- Claude Code uses thin wrappers in `.claude/skills/` and `.claude/agents/` that point to `.agents/`. When a skill or agent `name`/`description`/`tools` changes in `.agents/`, update its wrapper too.
- Deployment of an update: skill `site-deployment`, a reference to the user-level skill `ctifl-site-deployment`.
