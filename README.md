# ddrp-dotnet

A C# rewrite of DDRP, the Degree-Day, establishment Risk, and Pest event mapping system. DDRP predicts the phenology
and climate suitability of invasive, biocontrol and pest species from temperature data. CTIFL maintains this version.

## Origin and authors

This project is a modified version of [DDRP v3](https://github.com/bbarker505/ddrp_v3), written in R by Brittany Barker,
Len Coop, Gericke Cook, Dan Upper and Tyson Wepprich. It is not the
official DDRP and its original authors do not maintain it.

### Changes made by CTIFL

CTIFL has modified DDRP since February 2026:

- February 2026: the calculation engine is rewritten from R to C#, with a web API, a SQL Server database and tests.
- December 2026: the results are compared with the R code (upstream commit `0e0a8d1`). The method is described in
  [BackwardCompatibility/RParity](BackwardCompatibility/RParity/README.md).
- Extensions that do not exist in DDRP v3: unbounded lognormal emergence with 200 cohorts, F0 maturation output, and
  species-specific stage labels. They are described below.

The Git history gives the date and content of each published change.

## License

Copyright (c) 2026 CTIFL and contributors, for the modifications. The original authors keep their rights on DDRP v3.

This program is free software: you can redistribute it and/or modify it under the terms of the GNU General Public
License, version 3, as published by the Free Software Foundation. It is distributed without any warranty. See
[LICENSE](LICENSE) for the full text.

## Citation

If you use DDRP, cite the original publication:

> Barker, B. S., L. Coop, T. Wepprich, F. Grevstad, and G. Cook. 2020. DDRP: Real-time phenology and climatic
> suitability modeling of invasive insects. PLoS ONE 15(12): e0244005. <https://doi.org/10.1371/journal.pone.0244005>

## Build and test

The .NET 11 SDK is required. From the repository root:

```powershell
dotnet build DDRP.slnx
dotnet test --project DDRP.UnitTests/DDRP.UnitTests.csproj
```

The web API reads its SQL Server connection string from the `DDRP_CONNECTION_STRING` environment variable. The engine
is documented in [Docs/Engine](Docs/Engine/ReadMe.md).

## Emergence distribution and F0 maturation

The `EmergenceDistributionMean` and `EmergenceDistributionVar` parameters
(`DistroMean` and `DistroVar` in the engine) remain the arithmetic mean in DD
and the variance in DD², respectively, including for `lognormal`.
They do not directly represent the logarithmic mean and standard deviation.
For a calibration expressed as μ_ln and σ_ln:

```text
Mean = exp(μ_ln + σ_ln² / 2)
Var  = (exp(σ_ln²) - 1) × exp(2 × μ_ln + σ_ln²)
CDF(DD) = Φ((ln(DD) - μ_ln) / σ_ln)
```

Specifying both bounds preserves the legacy calculation: sample the PDF
between the bounds, then create seven cohorts over the central 99% interval (as in R ddrp_v3).
Lognormal configurations 4 and 29 retain their parameters and this calculation
path. Two `NULL` bounds enable an untruncated lognormal distribution:
the default 200 cohorts represent equal-probability intervals of the entire
distribution, including its tails, using their conditional expectations.
A single missing bound or invalid parameters in this new path cause an error.

### Species-specific stage labels

The `20261207145747_AddStageOrderLabels` migration adds optional
species-specific stage labels to `ddrp.StageOrder`. The stage keys are unchanged.
PMFL shows these engine labels instead of its generic "Larves" / "Pupes" /
"Adultes" on the phenology chart. `20261207153000_SetDysaphisStageLabels` uses
them for Dysaphis
plantaginea: `OverwinteringEgg` is displayed as "Œufs d'hiver" /
"Overwintering eggs", `Larvae` as "Larves" / "Nymphs" and `Adult` as
"Femelles vivipares" / "Viviparous females".

### F0 maturation output

The nullable daily field `OverwinteringFemaleMaturationPercent` exposes
the **exact CDF of cumulative ovarian maturation in overwintering F0 females**.
It uses thermal accumulation since the biofix, without resetting at stage
transitions. It is zero before the biofix and at zero DD; it is not forced
to 100% at 340 DD or at the end of the simulation. It applies to overwintering
adults with a photoperiod biofix and an unbounded lognormal distribution;
it is absent (`null`) for other configurations.
This percentage does not measure instantaneous stage abundance, oviposition
or mortality. Cohort trajectories remain a discrete approximation for
subsequent stages, separate from this exact CDF.

### Trial with 200 cohorts

Unbounded lognormal distributions now use
200 cohorts by default: each cohort represents 0.5% of the population.
Other distributions retain their 7 legacy cohorts for point simulations, including bounded
lognormal configurations 4 and 29.
C# constructors and services accept an explicit count to compare resolutions
(for example, 7 and 200) without changing the HTTP contract.
The standard point and cohort simulation endpoints honor this precision setting.
The multi-location Safran/map entry point `InitializeAndRunDDRPModel` instead
defaults to 10 cohorts and accepts an explicit count of 5 for a lighter run.
Future map-generation pipelines must use this reduced profile rather than
inheriting the 200-cohort point profile for every grid cell.

This refinement does not change the biological parameters, the exact F0 CDF
or the single trajectory. It increases trajectory size: a 365-day year
contains 73,000 cohort rows instead of 2,555.
A new simulation is required; historical results are not rewritten.
Multiple cohorts can transition on the same day, so daily increments
can be multiples of 0.5%, rather than always being 0.5%.
