# DDRP Model

## Overview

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
   - The distribution is filtered to include only the specified percentage (`perc`) of the population (e.g., 95%).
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
- `perc = 0.95` (95% of the population).

The model will:

1. Generate a normal distribution with mean=25 and variance=200.
2. Calculate the probability density between 50 DD and 200 DD.
3. Filter the distribution to include 95% of the population.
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

```mermaid

classDiagram
    class DDRPModel {
        +List~string~ LocationIds
        +CohortData ModelCohortData
        +SpeciesParameters SpeciesParams
        +AddClimateData(locationId, date, tMax, tMin)
        +AddLocation(locationId)
        +ExportResultsToCSV(filePath)
        +GetLocationResults(locationId, cohort) LocationState
        +GetLocationResults(locationId) LocationState
        +RunModelForCohort(cohort, cohortStageDD)
    }
    class CohortData {
        +int NumCohorts
        +List~double~ Means
        +List~double~ Weights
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
    }
    class LocationState {
        +double DdAccum
        +double DdTotal
        +int Lifestage
        +int NumGen
        +double ColdUnitsCum
        +double HeatUnitsCum
        +int ColdExcl
        +int HeatExcl
        +int AllExcl
        +List~DailyResult~ DailyResults
    }
    class SpeciesParameters {
        +double EggLDT
        +double EggUDT
        +double LarvaeLDT
        +double LarvaeUDT
        +double PupaeLDT
        +double PupaeUDT
        +double AdultLDT
        +double AdultUDT
        +double EggDD
        +double LarvaeDD
        +double PupDD
        +double AdultDD
        +bool ObligateDiapause
        +string OverwinteringStage
        +List~string~ StageOrder
    }
    class ClimateData {
        +Dictionary~DateOnly, DailyWeather~ WeatherRecords
        +AddDailyData(date, tMax, tMin)
    }
    class SpeciesParameterService {
        +static LoadParameters(pest) SpeciesParameters
    }

    DDRPModel --> CohortData : uses
    DDRPModel --> LocationState : manages
    DDRPModel --> ClimateData : stores
    DDRPModel --> SpeciesParameters : configures
    DDRPModel --> SpeciesParameterService : loads
    LocationState --> DailyResult : contains
    ClimateData --> DailyWeather : contains
    
```

## Usage

### 1. Initialize and Configure the Model

```csharp
// Initialize the model with a specific pest species, number of cohorts, and percentage of population
var model = new DDRPModel(DDRPModel.PestSpecies.TutaAbsoluta, numberOfCohorts: 7, cohortPerc: 0.95);

// Or use the DDRPModelService for a simplified approach
var ddrpModelService = new DDRPModelService();
var model = ddrpModelService.InitializeAndRunDDRPModel(
    groupedSafranData,    // Dictionary<string, List<DataRecord>> containing weather data
    DDRPModel.PestSpecies.TutaAbsoluta,
    numberOfCohorts: 7,
    cohortPerc: 0.95
);
```

### 2. Add Locations and Climate Data

```csharp
// Add locations to the model
model.AddLocation("location1");

// Add daily weather data for each location
model.AddClimateData(
    "location1",
    new DateOnly(2023, 5, 1),
    tMax: 25.5,  // Maximum temperature in Ãƒâ€šÃ‚Â°C
    tMin: 15.2   // Minimum temperature in Ãƒâ€šÃ‚Â°C
);
```

### 3. Run the Model and Retrieve Results

```csharp
// Run the model for all cohorts
for (int cohort = 0; cohort < model.ModelCohortData.NumCohorts; cohort++)
{
    model.RunModelForCohort(cohort, cohortStageDD); // cohortStageDD is an array of degree-days for each stage
}

// Get results for a specific location (combined across all cohorts)
var locationResults = model.GetLocationResults("location1");
Console.WriteLine($"Total degree days: {locationResults.DdTotal}");
Console.WriteLine($"Number of generations: {locationResults.NumGen}");
Console.WriteLine($"Current life stage: {locationResults.Lifestage}");

// Or get results for a specific cohort
var cohortResults = model.GetLocationResults("location1", cohort: 0);

// Combine results from all cohorts
var combinedResults = DDRPModelService.CombineCohortResults(model);

// Export results to CSV
model.ExportResultsToCSV("ddrp_results.csv");
```

### 4. Complete Example with Weather Data Processing

```csharp
// Read and process weather data
var safranData = ReadSafranCsvData("climate_data.csv", conversionLambertData);

// Group by GeoHash for spatial grouping
var groupedSafranData = safranData
    .GroupBy(record => record.GeoHash)
    .ToDictionary(group => group.Key, group => group.ToList());

// Initialize and run model 
var model = InitializeAndRunDDRPModel(groupedSafranData, numberOfCohorts: 7, cohortPerc: 0.95);

// Analyze results
foreach (var locationId in model.LocationIds)
{
    var result = model.GetLocationResults(locationId);
    Console.WriteLine($"Location {locationId}: {result.NumGen} generations, Life stage: {result.Lifestage}");
}
```
