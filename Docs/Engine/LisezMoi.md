# DDRP Model

Current precision profiles are documented in the [root README](../../README.md):
200 cohorts for unbounded-lognormal point simulations, 7 for legacy bounded
point simulations, and 10 by default (5 explicitly) for multi-location/map initialization.

## Daily stage percentages

The simulation service returns two optional fields on each daily result:

- `StageAbundances`: one entry per occupied `(StageKey, Generation)` with a localized
  `Stage` label and `AbundancePercent`. Percentages are computed as
  `100 * sum(weights in this stage and generation) / sum(all modeled cohort weights)`.
  They sum to 100% of the modeled population, including the overwintering stage.
  The legacy bounded 99% emergence interval (`CohortData.DefaultPercentage`, as in R ddrp_v3) is normalized to 100%; its omitted tails
  are not represented. Unbounded lognormal configurations cover the full distribution.
  Stages absent on a day have 0% and are omitted from the list.
- `StageProgressPercent`: thermal progress within the recorded stage,
  `clamp(100 * DdAccum / current stage duration, 0, 100)`. The duration belongs to
  the stage after any daily transition. Undefined or zero duration produces null.

`RunSimulation` preserves the existing single-trajectory stage, generation, degree-day
and synthesis outputs and additionally runs the configured cohorts when a usable emergence
distribution is configured. `RunSimulationWithCohorts` includes the same abundance
breakdown alongside its existing aggregated trajectory; its single-stage progress
is null because the aggregate can combine different stages and generations.
The weights come from the configured emergence distribution rather than the default
standard-normal cohort distribution.

Abundance is a **relative cohort occupancy estimate**. There is no survival,
fecundity or population multiplication in this calculation. It does not estimate
absolute pest numbers. A stage percentage can decrease as cohorts leave that stage;
it is different from cumulative emergence and from thermal progress.

Without a usable emergence distribution, `RunSimulation` returns null abundance
and still provides thermal progress. This includes the existing `normal_skewed`
density placeholder, which currently returns zero. Old stored results lack both
fields and remain readable; rerun simulations to populate them. PMFL preserves
both new fields in its chronological JSON results.

## Overview

### Daily cohort trajectories

The responses from `/api/simulations/run` and `/api/simulations/run-with-cohorts`
also expose `CohortDays`, an optional collection independent of `Days`.
It contains one row per date and cohort with `Date` (UTC), `CohortId`,
`Generation`, `StageKey`, `Stage`, `StageProgressPercent` and `CohortWeight`.
Cohort IDs range from 1 to the configured cohort count (7 for legacy bounded
distributions, or 200 by default for unbounded lognormal distributions).
Stages, generations and progress come directly from the individual trajectories,
before aggregation. Weights are normalized across modeled cohorts and sum to 1
each day; they do not represent population counts or survival.
An undefined stage duration leaves progress null.

This output shows actual overlap between cohorts, without averaging stage
numbers or converting thermal progress into abundance. The existing `Days`
results and summary are unchanged. Without a usable emergence distribution,
`CohortDays` is null and must not be reconstructed from the single trajectory.

The PMFL interface does not display these raw cohorts. For each date, stage
and generation, it displays the weighted mean progress
`sum(weight * progress) / sum(weight)` of cohorts present in that group.
Cohorts in other stages or generations do not contribute to this mean.
Raw trajectories are retained for calculations and diagnostics.

### Executed configuration and model version

Every point simulation output (`/api/simulations/run` and
`/api/simulations/run-with-cohorts`) identifies what produced it:
`DdrpConfigurationId` and `ModelVersion` for the executed DDRP configuration
row, and `ClimateSuitabilityConfigurationId` and `ClimateSuitabilityVersion`
for the climate-suitability configuration, if any. A blank version is returned
as null. Callers store these values with the result when it is computed, so a
later version change does not relabel an existing result.

This is a clone and rewrite in C# of the **Degree-Day Risk and Pest Event Mapping System (DDRP)** model, which is a simulation tool for modeling pest development and population dynamics based on temperature data. The model uses degree-day calculations to simulate the progression of pest life stages and the impact of climate conditions on pest populations. It supports cohort-based simulations, allowing for detailed analysis of pest development across multiple generations:
<https://github.com/bbarker505/ddrp_v3>

---

## Important Difference from Original DDRP v3

> **Note:**  
> In this C# implementation, generation and life stage progression, as well as degree-day accumulation, are calculated independently for each cohort. However, for compatibility with the original DDRP v3 (which reports results based on the "middle" or "first" cohort), you can access equivalent results by retrieving the data for the **first cohort** (pesimistic scenario).  
>
> This means that, although the model supports full cohort-based simulation and outputs for all cohorts, the results for the first cohort correspond to the main outputs of the original DDRP v3.

---

The provided code for the Degree-Day Risk and Pest Event Mapping System (DDRP) does not explicitly model female longevity or the duration over which females lay eggs. The DDRP model is primarily optimized for use in the first generations of data, particularly the initial generation. 

This tool is particularly useful for agricultural and ecological studies, enabling users to predict pest behavior and optimize pest management strategies.

---

## Features

### 1. Weather Data Integration

- Reads weather data from CSV files (e.g., SAFRAN climate data).
- Supports Lambert coordinates to Latitude/Longitude conversion.
- Calculates GeoHash for spatial grouping of weather data.
- Groups weather data by GeoHash for efficient processing.

### 2. Degree-Day Calculations

- Supports two calculation methods:
  - **Average Method**: Calculates degree days based on the average temperature.
  - **Triangle Method**: Uses a triangular approximation for degree-day calculations.
- Configurable lower and upper development thresholds (LDT and UDT) for each pest life stage.

### 3. Cohort-Based Modeling

- Simulates pest development across multiple cohorts.
- Cohorts are generated using **normal distribution laws** to represent variability in pest emergence.
- Each cohort is assigned a mean and weight based on the specified percentage of the population to model.

### 4. Life Stage Progression

- Tracks pest progression through life stages (e.g., Egg, Larvae, Pupae, Adult).
- Supports overwintering stages (e.g., Overwintering Egg, Overwintering Larvae).
- Handles obligate diapause for species with specific overwintering requirements.
- Stage names: results carry the invariant `StageKey` and a localized `Stage` (French or English). The default names
  (`DefaultStageTranslations`) can be replaced per species by the optional `StageLabelFr` / `StageLabelEn` columns of
  `ddrp.StageOrder` (for example, Halyomorpha halys: `Larvae` = "Nymphes", `Pupae` = "Pré-oviposition",
  `Adult` = "Oviposition"). Only the
  display name changes, in daily results, stage abundances, cohort trajectories and the synthesis (`StadeActuel`).

### 4b. Pest Events

- Same rule as the R ddrp_v3 pest event maps: an event belongs to one stage and is reached on the first day the cohort is in that stage with at least the event degree-days accumulated **since the start of the stage** (tested before the day's stage progression).
- An event is dated once per generation (generation 0 = overwintering generation); results expose `Generation`, `StageKey` and `DegreeDays`.
- An event of the overwintering stage is a fraction (0-1) of the cohort's overwintering duration (R `OWEventP`).
- With cohorts, the date is the weighted mean of the cohorts that reached the event (R `weighted.mean(..., na.rm = TRUE)`).
- An event that cannot be reached (degree-days above the stage duration, fraction above 1, unknown stage) is listed in the `PestEventConfigurationIssues` information entry.
- CTIFL extension: events with negative degree-days are photoperiod markers (biofix date, end of photoperiod).

### 5. Climate Stress Analysis

- Models the impact of cold and heat stress on pest populations.
- Calculates cumulative stress units and determines exclusion levels (none, moderate, severe).

### 6. Map Generation

- Generates GeoJSON files for visualization:
  - Point maps for pest development.
  - Voronoi maps for pest generations and life stages.
- Supports cohort-specific map generation with cohort identifiers.

### 7. Performance Optimization

- Optimized for large datasets using caching and preprocessed mappings.
- Supports GeoHash-based spatial optimizations for faster processing.

---

## Cohort Generation with Normal Distribution

The DDRP Model uses **normal distribution laws** to generate cohorts, representing variability in pest emergence. This process ensures that the model captures the natural spread of pest development within a population.

### Steps for Cohort Generation

1. **Define the Distribution**:
   - The model uses a normal distribution characterized by:
     - **Mean (`DistroMean`)**: The average emergence biological time (degree-days).
     - **Variance (`DistroVar`)**: The variability in emergence biological time (degree-days).
     - **Lower Bound (`XDist1`)**: The minimum emergence time in degree-days. This is the earliest point in thermal time when the first individuals begin to emerge from the overwintering stage.
     - **Upper Bound (`XDist2`)**: The maximum emergence time in degree-days. This is the latest point in thermal time when the last individuals complete emergence from the overwintering stage.
   - Optionally, a skewed normal distribution can be used for asymmetric distributions.
   - **Note**: `XDist1` and `XDist2` are **absolute degree-day values**, not percentiles. They represent the biological range of emergence variation within the population. For example, a species with XDist1=50 and XDist2=200 means emergence occurs between 50 and 200 accumulated degree-days.

2. **Build the Distribution**:
   - The distribution is discretized between the minimum (`XDist1`) and maximum (`XDist2`) emergence times.
   - The probability density function (`yDist`) is calculated for each point using the specified distribution shape:
     - **Normal**: Symmetric bell curve.
     - **Lognormal**: Skewed distribution for asymmetric emergence.
     - **Skewed Normal**: Custom skewed distribution.

3. **Calculate Cumulative Distribution Function (CDF)**:
   - The cumulative distribution function is calculated to determine the proportion of the population that emerges by a given time.

4. **Filter the Distribution**:
   - The distribution is filtered to include only the specified percentage (`perc`) of the population (default 99%, `CohortData.DefaultPercentage`, as in R ddrp_v3; overridden by `DdrpConfiguration.CohortPercentage`).
   - The lower and upper bounds of the filtered distribution are determined.

5. **Divide into Cohorts**:
   - The filtered distribution is divided into `n` cohorts (e.g., 7 cohorts).
   - Each cohort is assigned:
     - **Mean**: The average emergence time for the cohort.
     - **Weight**: The proportion of the population represented by the cohort.

6. **Generate Degree-Day Matrix**:
   - A degree-day matrix is created for each cohort, specifying the degree days required for each life stage.

---

### Example of Cohort Generation

Given the following parameters:

- `DistroMean = 25` (mean emergence time in degree-days from the start of the overwintering stage).
- `DistroVar = 200` (variance in emergence time).
- `DistroShape = "normal"` (normal distribution).
- `XDist1 = 50` (minimum emergence at 50 accumulated degree-days).
- `XDist2 = 200` (maximum emergence at 200 accumulated degree-days).
- `numberOfCohorts = 7` (number of cohorts).
- `perc = 0.99` (99% of the population, the default).

The model will:

1. Generate a normal distribution with mean=25 and variance=200.
2. Calculate the probability density between 50 DD and 200 DD.
3. Filter the distribution to include 99% of the population.
4. Divide the filtered distribution into 7 cohorts.
5. Assign each cohort a mean emergence time (in DD) and weight (proportion of population) based on the filtered distribution.

---

## Input Data

### 1. Weather Data

- CSV file containing daily weather data.
- Required columns:
  - `LAMBX`: Lambert X coordinate.
  - `LAMBY`: Lambert Y coordinate.
  - `DATE`: Date in `yyyyMMdd` format.
  - `T_Q`: Average temperature.
  - `TINF_H_Q`: Minimum temperature.
  - `TSUP_H_Q`: Maximum temperature.

### 2. Lambert to Lat/Lon Conversion

- CSV file mapping Lambert coordinates to Latitude/Longitude.
- Required columns:
  - `LAMBX (hm)`: Lambert X coordinate.
  - `LAMBY (hm)`: Lambert Y coordinate.
  - `LAT_DG`: Latitude in degrees.
  - `LON_DG`: Longitude in degrees.

---

## Output Data

### 1. GeoJSON Files

- Point maps:
  - Contains pest development data for each location.
  - Includes properties such as generation, life stage, and cohort identifier.
- Voronoi maps:
  - Visualize pest generations and life stages as polygons.

### 2. CSV Files

- Exported results for each location, including:
  - Total degree days.
  - Current life stage.
  - Number of generations.
  - Cumulative cold and heat stress units.

---

## Configuration

### Model Parameters

- **Species Parameters**:
  - Life stage thresholds (LDT, UDT, degree days).
  - Overwintering stage.
  - Emergence distribution parameters (mean, variance, shape).
- **Model Configuration**:
  - Start day of the year.
  - Sample days for output.
  - Climate stress exclusion settings.

### Cohort Parameters

- Number of cohorts (`numberOfCohorts`).
- Percentage of the population to model (`cohortPerc`).

---

## Organisation

Main engine types (simplified; the code is the reference if this diagram and the code disagree).

```mermaid
classDiagram
    class DDRPModelService {
        +RunSimulation(input, engineConfiguration, ddrpConfiguration, numberOfCohorts?)$ DdrpSimulationOutput
        +RunSimulationWithCohorts(input, engineConfiguration, ddrpConfiguration, numberOfCohorts?)$ DdrpSimulationOutput
        +WithConfigurationVersion(output, ddrpConfiguration, climateSuitabilityConfiguration)$ DdrpSimulationOutput
        +InitializeAndRunDDRPModel(pests, groupedSafranData, numberOfCohorts, cohortPerc)$ DDRPModel
        +CombineCohortResults(model)$ Dictionary~string, LocationSimulationState~
    }
    class DDRPModel {
        +List~string~ LocationIds
        +CohortData ModelCohortData
        +PestParameters SpeciesParams
        +Start(input) DdrpSimulationOutput
        +AddLocation(locationId)
        +AddClimateData(locationId, date, tMax, tMin)
        +RunModelForCohort(cohort, cohortStageDD)
        +GetLocationResults(locationId) LocationSimulationState
        +GetLocationResults(locationId, cohort) LocationSimulationState
        +CreateMap(geoDataList) ModelResult_DDRP
        +ExportResultsToCSV(filePath)
    }
    class CohortData {
        +const double DefaultPercentage = 0.99
        +int NumCohorts
        +List~double~ Means
        +List~double~ Weights
        +double CohortPercentage
    }
    class PestParameters {
        +List~string~ StageOrder
        +string OverwinteringStage
        +double EggLDT, EggUDT, ... AdultUDT
        +double EggDD, LarvaeDD, PupDD, AdultDD
        +double OWAdultDD, OWEggDD, OWLarvaeDD, OWPupaeDD
        +DegreeDayMethod CalcType
        +double DistroMean, DistroVar
        +string DistroShape
        +double? XDist1, XDist2
        +double? PhotoperiodBiofixHours
        +bool HasUnboundedLogNormalDistribution
    }
    class LocationSimulationState {
        +double DdAccum
        +double DdTotal
        +int LifeStage
        +int NumGen
        +double ColdUnitsCum
        +double HeatUnitsCum
        +int ColdExcl
        +int HeatExcl
        +int AllExcl
        +bool BiofixReached
        +DateOnly? BiofixDate
        +List~DailyResult~ DailyResults
    }
    class DailyResult {
        +DateOnly Date
        +double TMax
        +double TMin
        +double DdAccum
        +double DdTotal
        +int LifeStage
        +int NumGen
        +double ColdStress
        +double HeatStress
        +double? StageProgressPercent
        +IReadOnlyList~DdrpStageAbundance~? StageAbundances
    }
    class ClimateData {
        +Dictionary~DateOnly, DailyWeather~ WeatherRecords
        +AddDailyData(date, tMax, tMin)
    }

    DDRPModelService --> DDRPModel : builds and runs
    DDRPModel --> PestParameters : configured by
    DDRPModel --> CohortData : uses
    DDRPModel --> ClimateData : stores per location
    DDRPModel --> LocationSimulationState : produces
    LocationSimulationState --> DailyResult : contains
    ClimateData --> DailyWeather : contains
```

`PestParameters` is built from the database entities (`DdrpConfiguration`, `ClimateSuitabilityConfiguration`) inside `DDRPModel`; there is no separate parameter-loading service.

## Usage

### 1. Point simulation (Web API path)

This is what `POST /api/simulations/run` does (`DDRP.WebApi/Program.cs`): load the EF configuration from the public model ID, then call the service.

A public model ID is strictly positive. `0` is the default value of `EngineConfiguration.ModelId` for configurations that PMFL has not published yet; several configurations share it, so both routes answer 404 for it (`DDRP.WebApi/Catalog/PublicModelId.cs`).

```csharp
// input.EngineConfigurationId holds the PMFL public model ID (EngineConfiguration.ModelId), not EngineConfiguration.Id
DdrpSimulationOutput output = DDRPModelService.RunSimulation(input, engineConfiguration, ddrpConfiguration);

// Same run with per-cohort trajectories (output.CohortDays), as POST /api/simulations/run-with-cohorts
DdrpSimulationOutput withCohorts = DDRPModelService.RunSimulationWithCohorts(input, engineConfiguration, ddrpConfiguration);
```

When `numberOfCohorts` is omitted, the cohort profile is chosen from the emergence distribution (7 cohorts for bounded distributions, 200 for unbounded lognormal).

### 2. Low-level model run

```csharp
// From database entities (climate suitability is optional)
var model = new DDRPModel(ddrpConfiguration, climateSuitabilityConfiguration, numCohorts: 7);

// Or from engine parameters directly (used by the tests and the R parity harness)
var model = new DDRPModel([pestParameters], numCohorts: 7, cohortPerc: CohortData.DefaultPercentage);

model.AddLocation("location1");
model.AddClimateData("location1", new DateOnly(2023, 5, 1), tMax: 25.5, tMin: 15.2);

for (int cohort = 0; cohort < model.ModelCohortData.NumCohorts; cohort++)
{
    model.RunModelForCohort(cohort, cohortStageDD); // degree-days required for each stage of this cohort
}

LocationSimulationState cohortResults = model.GetLocationResults("location1", cohort: 0);
// Weighted mean across cohorts (weights divided by their sum, like R weighted.mean)
Dictionary<string, LocationSimulationState> combined = DDRPModelService.CombineCohortResults(model);
Console.WriteLine($"Generations: {combined["location1"].NumGen}, stage: {combined["location1"].LifeStage}");
```

### 3. Multi-location SAFRAN run (maps)

```csharp
var weatherService = new WeatherDataService(new GeoHashService());
List<DataRecord> safranData = weatherService.ReadSafranCsvData("climate_data.csv", conversionLambertData, geohashPrecision);

var groupedSafranData = safranData
    .GroupBy(record => record.GeoHash)
    .ToDictionary(group => group.Key, group => group.ToList());

// Map precision: 10 cohorts by default, 5 for a lighter run; never the 200-cohort point profile per grid cell
DDRPModel model = DDRPModelService.InitializeAndRunDDRPModel([pestParameters], groupedSafranData);

// Weighted mean of the cohorts at each location (GetLocationResults(locationId) without a cohort is not filled by cohort runs)
foreach (var (locationId, result) in DDRPModelService.CombineCohortResults(model))
{
    Console.WriteLine($"Location {locationId}: {result.NumGen} generations, life stage {result.LifeStage}");
}
```
