---
name: species-calibration
description: Workflow to add a new pest species or recalibrate an existing one in DDRP (literature analysis, parameters, EF migration, reference-value tests, documentation, R .params export). Use when the user asks to add, model, parameterize or recalibrate a species, or to integrate a model analysis from Docs/ModelAnalyses.
---

Read `.agents/rules/ddrp-domain.md` and `.agents/rules/r-parity.md` first.

## 1. Gather the biology

- Start from `Docs/ModelAnalyses/ReadMe.md` (analysis guide) and the species workbook/PDF in `Docs/ModelAnalyses/` if it exists. Workbooks are binary: read them only with a dedicated tool, never modify them.
- Search the literature with the PubMed and Zotero MCP servers when available. Cite each value (DOI or PMID) in the summary.
- Collect: stage order and OW stage; LDT/UDT (note if they differ per stage: EF stores one pair); DD per stage; DD method; biofix (date or photoperiod); emergence distribution (mean in DD, variance in DD², bounds, shape); events; climate stress thresholds.
- If a calibration is given as μ_ln/σ_ln, convert to arithmetic mean/variance (formulas in `ddrp-domain.md`), and state that `DistroVar` labels in workbooks may mean σ_ln.

## 2. Check current data

- Query the dev database **read-only** (SQL MCP or `sqlcmd`): `api.EngineConfiguration` (`ModelId`), `ddrp.DDRPConfiguration`, `ddrp.PestEvent`, `ddrp.StageOrder`, `ddrp.ClimateSuitabilityConfiguration`.
- Identify the internal configuration ID, engine ID and public model ID. Never confuse `ModelId` with `Id`.

## 3. Present the parameter set before any change

Table: parameter, current value, proposed value, source. Highlight which cohort profile applies (7 bounded / 200 unbounded lognormal). Wait for the user's validation.

## 4. Implement

- EF migration in `DDRP.EF/Migrations/`, following `20261021100000_RecalibrateHalyomorphaHalys.cs` (explicit `UpdateData`/SQL with full-precision values and a `Down` restoring previous values). Use `dotnet-ef` from `.config/dotnet-tools.json`. Never apply the migration to a database without authorization.
- Reference-value tests in `DDRP.UnitTests/Ddrp/`, following `HalyomorphaCalibrationTests.cs` (DD percentiles, event DD, cohort count, invariants). Events follow the R rule (see `ddrp-domain.md`): DD since the start of their stage, fraction for the overwintering stage, one definition per stage event (generations are dated automatically); check `GetPestEventConfigurationIssues()` is empty.
- Update the species section of the root `README.md` (values, migration names, what is unchanged).
- If R parity is expected, write or update the species `.params` in `BackwardCompatibility/SppParams/` and run the `r-parity` skill.

## 5. Validate

- `dotnet build DDRP.slnx` and `dotnet test --project DDRP.UnitTests/DDRP.UnitTests.csproj`.
- Summarize: values changed, sources, tests added, migration to apply, divergences from R and whether they are intentional.
- Do not commit without authorization.
