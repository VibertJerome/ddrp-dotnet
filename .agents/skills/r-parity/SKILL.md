---
name: r-parity
description: Checks or establishes result parity between the C# DDRP engine and the original R model ddrp_v3 for a species (runs the R harness, regenerates golden outputs, runs RParityTests, classifies divergences). Use when the user asks to compare with R, check parity or backward compatibility with ddrp_v3, or after changing degree-day, cohort, stage, event or climate-stress logic.
---

Read `.agents/rules/r-parity.md` first: it defines the R-compatible configuration, the parameter mapping, the intentional divergences and the tolerances.

## Prerequisites

- R 4.6.0: `C:\Program Files\R\R-4.6.0\bin\Rscript.exe` with the packages required by `DDRP_v3.R`.
- Upstream clone in `D:\repos\ddrp_v3` (or `$env:DDRP_V3_DIR`) and harness in `BackwardCompatibility/RParity/` (see its `README.md`). If either is missing, say so and stop: do not download anything without the user's authorization.
- Never edit an R script while `Rscript` runs it: Rscript reads the file incrementally and a concurrent edit corrupts the run.

## Steps

1. Identify the species and its `.params` file in `BackwardCompatibility/SppParams/`; check it against the mapping table (per-stage thresholds must be equal for parity).
2. Run the harness (`BackwardCompatibility/RParity/run_all.ps1` for every species, `run_point.R` for one case) on the fixed weather fixture to produce the R outputs. Regenerate golden files in `DDRP.UnitTests/Reference/RParity/<species>/` only if the user asks or if they do not exist yet; otherwise compare against the existing ones.
3. Run `dotnet test --project DDRP.UnitTests/DDRP.UnitTests.csproj --treenode-filter "/*/*/RParityTests/*"`.
4. On failure, produce a divergence table: date, variable, R value, C# value, delta, first diverging day.
5. Classify each divergence: **registered** (D1, D2, D4 in `r-parity.md`, skipped by the tests with their reason), **mapping issue** (wrong parameter translation), or **new engine/R divergence** (fails the test). The loop test marks each cohort's first divergence with the cumulative C#−R DD difference: non-zero means a DD formula cascade, zero means loop logic. Locate the responsible code in both the R source and the C# code (file and line for each).
6. Propose fixes; do not change tolerances, golden files or the divergence registry to make a test pass without the user's explicit agreement.
