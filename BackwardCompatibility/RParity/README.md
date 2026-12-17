# R parity harness (ddrp_v3 ↔ C# engine)

Checks that the C# DDRP engine reproduces the original R model
[bbarker505/ddrp_v3](https://github.com/bbarker505/ddrp_v3) in an R-compatible configuration.
The contract (configuration, parameter mapping, intentional divergences, tolerances) is in
[`.agents/rules/r-parity.md`](../../.agents/rules/r-parity.md).

## Reference environment

| Item | Value |
| --- | --- |
| Upstream clone | `D:\repos\ddrp_v3` (override with `DDRP_V3_DIR`), not versioned here |
| Upstream commit | `0e0a8d13fe78c1a298a81cc174b7f8e74fbf3d5a` (2026-11-06, "update crons") |
| R | 4.6.0 (`C:\Program Files\R\R-4.6.0\bin\Rscript.exe`) |
| R packages | doParallel, dplyr, foreach, ggplot2, ggthemes, lubridate, maps, optparse, purrr, RColorBrewer, readr, sf, terra, stringr, tidyr, tictoc, toOrdinal, viridis (user library `%LOCALAPPDATA%\R\win-library\4.6`) |
| Weather | `weather/synthetic_2023.csv`: deterministic synthetic year (`make_weather.R`, seed 20261201) with injected edge cases for every DD branch; 44.0 N, 4.9 E |

## Files

| File | Role |
| --- | --- |
| `make_weather.R` | Generates the weather fixture |
| `singlesine.R` | Single-sine method with horizontal cutoff (Baskerville & Emin 1969; Zalom et al. 1983), added because ddrp_v3 only has `average`, `triangle`, `triangle_vert` |
| `run_point.R` | **Level 1**: runs upstream `DailyLoop` and the upstream parameter section on one cell, exports per-day CSV |
| `run_all.ps1` | Regenerates every golden output into `DDRP.UnitTests/Reference/RParity/`; with `-Upstream`, runs the original ddrp_v3 files of `../spp_params/ddrp_v3/` (own method) into `DDRP.UnitTests/Reference/RParityUpstream/` |
| `run_full.R` | **Level 2**: runs the whole upstream `DDRP_v3.R` script (sections 1–6) on a 3×3 raster and checks it equals level 1 |
| `PARITY_REPORT.md` | Scientific report of the comparison (methods, results, divergences, limits) |
| `report/` | Console tool computing the report metrics (`dotnet run --project BackwardCompatibility/RParity/report`); results in `report/results/`. `-- <root> <out>` targets another golden set; `-- --db` compares the CTIFL database configurations with the original ddrp_v3 files (`results/upstream_db/`) |

## What is upstream and what the harness changes

Unchanged upstream logic: `DailyLoop`, `AvgDD`, `TriDD`, `CohortDistrib`, `Normal_to_lognormal`, the threshold / stage-DD / cohort section of `DDRP_v3.R` (evaluated verbatim), and in level 2 the whole command-line script.

Harness changes, all applied to generated copies (the clone is never edited):

1. `singleSine` branch added to the DD dispatch (`SineDD`). All CTIFL `.params` use single sine.
2. `SaveRaster` writes `FLT8S` in level 1 (upstream writes `DDtotal` as `INT2S`, losing decimals).
3. `obligate_diapause <- 0` lines are dropped: upstream only assigns `progress` when the value is 1, so 0 leaves it undefined (upstream defect).
4. Level 2 only: Linux paths redirected; `CTIFL_POINT` extent added; `RegCluster` uses at least 2 workers (upstream `round(ncores/16)` is 0 below 9 cores and the daily loop then fails silently inside `tryCatch`); script stopped before section 7 (PNG maps).

## Coverage

Original ddrp_v3 models: the 18 files of `../spp_params/ddrp_v3/` that have a CTIFL database counterpart (see its README), with their own method.

CTIFL exports: every file of `../spp_params/`. `EuropeanEarwig_1` and `EuropeanEarwig_2` joined on 7 December 2026 (`OWadultDD` and `obligate_diapause` added to the export); their "adult emergence" event sits at 0 DD of the zero-duration pupal stage, which ddrp_v3 ignores.

Results and the registered divergences (D1–D4) are in [`.agents/rules/r-parity.md`](../../.agents/rules/r-parity.md#status-on-2026-12-01).

Degree-day methods: `average`, `triangle`, `singleSine` (the species' own method is single sine; the other two exercise the upstream formulas).

Compared outputs: daily DD per method (larval thresholds), cohort emergence DD and weights (7 cohorts, 99%), daily stage and generation per cohort, cumulative DDtotal, cumulative cold and heat stress units.
Pest event maps (PEMs): `pem_cohort.csv` gives, per cohort and PEM type (`PEMe1` = egg event, generation 1), the 1-based day the event is reached (0 = not reached). The harness turns PEMs on only when the file defines `PEMnumgens` > 0 and every event parameter (`eggEventDD`, `larvaeEventDD`, `pupaeEventDD`, `adultEventDD`, `OWEventP`), as upstream requires.
Not compared yet: photoperiod diapause (no CTIFL species defines `photo`).

## Running

```powershell
./BackwardCompatibility/RParity/run_all.ps1
dotnet test --project DDRP.UnitTests/DDRP.UnitTests.csproj --treenode-filter "/*/*/RParityTests/*"
```

Level 2 for one case (a few minutes):

```powershell
& "C:\Program Files\R\R-4.6.0\bin\Rscript.exe" BackwardCompatibility/RParity/run_full.R --spp BrownMarmoratedStinkBug --calctype triangle --reference DDRP.UnitTests/Reference/RParity --out $env:TEMP/ddrp_level2
```

Each level-1 run takes about 3 minutes (terra stacks one raster layer per day); `run_all.ps1` runs them in parallel.
