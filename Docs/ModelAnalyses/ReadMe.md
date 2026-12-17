# General Guidelines for Creating a New Phenology and Climate Suitability Model

See <https://github.com/bbarker505/ddrp_v3> and <https://uspest.org/CAPS/> for model analyses and white papers.
The goal here is to create a degree-day model based on DDRP v3 parameters : <https://github.com/bbarker505/ddrp_v3>

## Phenological particularities

Ask yourself :

### Are there multiple overwintering stages ?

If yes, there will more than one model.
Determine there are conditions where each of these models is triggered.

### Is the overwintering emergence photoperiod dependant ?

What is the threshold ?
Is there an equation that lead this emergence beginning from this biofix.

### Are other specific events to consider ?

For example, summer pause, diapause induction, etc..

## Differentiating Sources

Clearly differentiate the sources based on their purpose:

### Phenology

Classify each source as either:

* **Lab study**: Studies conducted under controlled laboratory conditions.
* **Field study**: Observational studies conducted in natural or agricultural settings.

### Climate Suitability

Include sources that explicitly discuss:

* **Cold stress** (threshold temperatures and degree-day limits for mortality)
* **Heat stress** (upper thresholds and associated mortality limits)

## Steps to Create the Model

### 1. Overwintering Stage

Is there an overwintering stage ?

if yes:
Determine if it is diapause or quiescence, specify which one.

Determine the overwintering stage.
This will define the order of the stages in the model.
From the first individuals to peak emergence: This will allow to determine the shape of the emergence curve (Normal, LogNormal, etc.).

**Information sources:**

* Check the abstract of the primary literature sources
* Look for keywords: "overwinter", "diapause", "quiescence", "hibernate", "dormancy"
* Field observations may indicate overwintering stage and behavior

### 2. Determine the General Lower Development Threshold (LDT)

* Review multiple reliable sources to identify the most common threshold.
* Aim for consistency across stages to simplify the model.

### 3. If, possible, determine the General Lower Development Threshold (UDT)

* Review multiple reliable sources to identify the most common threshold.
* Aim for consistency across stages to simplify the model.

### 4. Retrieve Raw Data and Calculate from These Data

FOR EACH source reference, if available:

* Extract the original raw temperature and developmental duration data.
* Correct Degree-Day Calculation. FOR EACH life stage:
  * Plot temperature (**x-axis**) against development rate (**1/days**; **y-axis**).
  * Apply linear regression (affine adjustment curve): 
    1. Don't take in account the points that aren't in the linear part of the curve based on the development rate. 
    2. Be careful, because the previous change will impact all the **calculations** in the next chapter. 
  * Determine the base temperature and total degree days.
* Summarize all information in a table.
* After calculations for ALL sources, use the General Lower Development Threshold to update calculations and revise the summary for each source.

**Calculations:**

* **Base Temperature (LDT)**: Determined by the x-intercept (**LDT = -a/B**).
* **Total Degree-Days (DD)**: Calculated as (**DD = 1/slope**).

### 5. Summarize Thresholds and Degree-Days in a Table

Clearly list, for each developmental stage:

* Lower and upper developmental thresholds (°C)
* Total degree-days required
* The source reference
* The location

| Stage | Lower Threshold (°C) | Upper Threshold (°C) | Degree-Days (°C) | Source |Location |
| ----- | -------------------- | -------------------- | ---------------- | ------ |-------- |
| Egg   | -                    | -                    | -                | -      |-        |
| Larva | -                    | -                    | -                | -      |-        |
| Pupa  | -                    | -                    | -                | -      |-        |
| Adult | -                    | -                    | -                | -      |-        |

### 6. Identify and Remove Outliers

* Highlight and clearly indicate outliers.
* Provide justification for their removal.
* Update the summary table accordingly.

### 7. Calculate Average Values

* After removing outliers, compute the average values for all parameters.

### 8. Include Upper Development Thresholds if Available

* Explicitly indicate any upper development thresholds found in sources.
* Clarify their impact on the model.

### 9. Identify Key Values in the Data

These values are important for a polyvoltine model:

* Pre-oviposition in degree-days.
* Oviposition in degree-days: For a complete model, oviposition is necessary to measure the egg-laying period.
* 50% of oviposition: This will be used to calculate the generation length.
* Optionally: Photoperiod for emergence of the overwintering stage.
* Etc.

### 10. Determine Voltinism (Monovoltine vs Multivoltine)

Based on total cycle degree-days, determine if the species is monovoltine or multivoltine:

**Threshold determination:**

* **Monovoltine**: Total cycle DD > 2000 (typically only one generation per year possible in temperate climates)
* **Multivoltine**: Total cycle DD < 2000 (multiple generations possible in a growing season)
* **Border cases**: 1500-2000 DD may vary depending on local climate (facultative voltinism)

**Calculation:**

* Sum all stage DDs: Total DD = Egg DD + Larvae DD + Pupa DD + Adult DD (+ Pre-oviposition DD if applicable)
* Consider the overwintering stage if it adds significant DD requirements

**Information sources:**

* Check abstracts for mentions of "generation", "voltinism", "univoltine", "bivoltine", "multivoltine"
* Field studies often report number of generations observed per year
* Climate zone of the study location (tropical vs temperate) can provide context

### 11. Determine Number of Larval Substages

Examine the ThermalRequirement database records to identify if substages are defined:

**Database fields to check:**

* Tl1, D1, Db1: Larvae substage 1
* Tl2, D2, Db2: Larvae substage 2
* Tl3, D3, Db3: Larvae substage 3
* Tl4, D4, Db4: Larvae substage 4
* Tl5, D5, Db5: Larvae substage 5

**Decision rules:**

* If only `Lt` and `Dlt` fields are filled → Single larval stage (no substages)
* If `Tl1`, `Tl2`, etc. are filled → Count the number of filled substages
* Report as: "L1, L2, L3" (for 3 substages) or "No substages" (single stage)

**Information sources:**

* Abstracts may mention "instar", "larval stage", "L1", "L2", etc.
* Development studies typically describe number of instars

### 12. Determine Host Plants

Extract host plant information from multiple sources:

**From Abstract:**

* Search for plant names (scientific and common names)
* Look for phrases: "host plant", "feeds on", "pest of", "attacks"
* Note crop names, ornamental plants, wild hosts

**From ThermalRequirement Records:**

* Check the linked Taxonomy record (via TaxonomyId)
* Query HostPlantTaxonomy table for associated hosts
* Review Comments field for host mentions

**From DDRP Parameter Files:**

* Check the `pestof` parameter in spp_params/*.params files
* This field lists known hosts for each species model

**Standardization:**

* Use scientific names when available
* Verify against existing HostPlant table to avoid duplicates
* Categorize by: crop type, economic importance, geographic distribution

## Climate Suitability Recommendations

Include clear descriptions if found in your sources:

* **Cold Stress**: Degree-day thresholds for partial and complete mortality.
* **Heat Stress**: Degree-day thresholds above which mortality significantly increases.

| Stress Type | Threshold (°C) | Degree-Day Limits (Partial Mortality) | Degree-Day Limits (Complete Mortality) |
| ----------- | -------------- | ------------------------------------- | -------------------------------------- |
| Cold        | -              | -                                     | -                                      |
| Heat        | -              | -                                     | -                                      |

## Important Notes

* Use °C consistently across all calculations and presentations.
* Convert any °F values to °C before inclusion.
* Regularly validate your model with field data when available to ensure robustness.

## DDRP Schema

```mermaid

graph TD
    subgraph Inputs
        A[Species data] --> B[Temperature data Daily Tmin and Tmax rasters]
        A --> C[Cohorts and Degree-days]
    end

    B --> D[Crop to focal area]

    subgraph "Daily Time-step"
        D --> E[Phenology]
        D --> F[Climatic suitability]

        E --> G[LDT ≤ Tmin, UDT ≥ Tmax]
        G --> H[Degree-days]
        H --> I[Life Cycle: Egg → Larva → Pupa → Adult → Egg]
        I --> J[No. of generations]

        F --> K[Tmin < CST: Cold stress units CSUs]
        F --> L[Tmax > HST: Heat stress units HSUs]
        K --> M[Cold stress exclusion]
        L --> N[Heat stress exclusion]
        M --> O[All stress exclusion]
        N --> O
    end

    subgraph "Post time-step processing"
        P[Generation: weighted by cohort]
        Q[Life stage: weighted by cohort]
        R[Phenological event maps: avg. and earliest across cohorts]
        S[Climatic suitability: stress units and exclusions]
        T[Degree-day accumulation: all cohorts]
        U[Generation and stage: all cohorts]
    end

    J --> P
    J --> Q
    J --> R
    O --> S
    H --> T
    J --> U

```

## SUMMARY : fill the following table with adequate parameters

This part is the **most important** : Create and fill all the following tables.

### Taxonomic Information

Create a comprehensive table with the following information:

| Field | Value | Source | Notes |
| ----- | ----- | ------ | ----- |
| Kingdom | - | - | - |
| Phylum | - | - | - |
| Class | - | - | - |
| Order | - | - | - |
| Family | - | - | - |
| Genus | - | - | - |
| Species | - | - | - |
| Common name(s) | - | - | Multiple common names separated by commas |
| EPPO Code | - | - | 6-letter code if available |
| Voltinism | Monovoltine/Multivoltine | Calculated from total DD | Total cycle DD: [value] |
| Number of larval instars | - | Abstract/Literature | e.g., "5 instars (L1-L5)" or "No substages" |
| Overwintering stage | - | Abstract/Literature | e.g., "Larva (diapause)" or "Adult (quiescence)" |
| Overwintering type | Diapause/Quiescence/None | Abstract/Literature | Specify which |
| Primary hosts | - | Abstract/pestof param/Database | List 3-5 most important hosts |

**Voltinism determination criteria:**

* **Monovoltine**: Total cycle DD > 2000 (or explicitly stated in literature)
* **Multivoltine**: Total cycle DD < 2000 (or explicitly stated in literature)
* **Facultative**: 1500-2000 DD (depends on local climate)

**Larval substages determination:**

* Check ThermalRequirement database: fields Tl1-Tl5, D1-D5, Db1-Db5
* If only `Lt`, `Dlt` are filled → "No substages"
* Count filled substages → "X instars (L1-LX)"

**Host plants extraction:**

* Abstract: keywords "host", "feeds on", "pest of", "attacks"
* DDRP params: `pestof` field value
* Database: HostPlantTaxonomy linked to TaxonomyId

### Degree-day model

#### Stage order

Should be listed in a table with the following columns : StageName, OrderIndex
StageName will take value like OA, OE, OL, OP, L, A, E, P (OverWintering Adult, ... , Larvae, Adult, Egg, Pupae)

#### Parameters

CalcType, Version, LowerDevelopmentThreshold, UpperDevelopmentThreshold, ObligateDiapause, OverwinteringStage, StartDate, EggDD, LarvaeDD, PupDD, AdultDD, PreOvipositionDD, PeakOvipositionAdultDD, OwAdultDd, OwLarvaeDD, OwEggDd, OwPupaeDd, PercentageToOvipositionPeak, Comments, DistroMean, DistroVar, XDist1, XDist2, DistroShape, PemNumGens

#### Pest events

Should be listed in a table like the following : StageName, StageEventDD, StageEventLabel, Comments, IsOverwinterEvent
These pest events will appear on maps and optionally on charts.
Here, focus on events directly useful to producer and the adviser.

* StageName : E, L, P, A, OA, OE, OL, OP => For model internal use.
* StageEventDD : The degree-days counted from the start of the "StageName" (never a cumulative value since biofix or January 1st). It cannot exceed the duration of the stage. The event is dated once per generation, so do not repeat it for each flight or generation.
* For the overwintering stage (OA, OE, OL, OP) : a fraction between 0 and 1 of the stage duration (0.5 = half-way, 1 = end of the stage), as `OWEventP` in ddrp_v3.
* StageEventLabel : Which will appear on maps and charts.
* Comments : Which will deliver more information to the user.

### Climate suitability model

Create a table with following columns :

* Version, Comments, ExclusionsStressUnits, ColdStressThreshold, ColdStressUnitsMax1, ColdStressUnitsMax2, HeatStressThreshold, HeatStressUnitsMax1, HeatStressUnitsMax2
* Version, Comments are string.
* Version will be under 1 if not validated and will follow semantic versioning (select the adequate elements for the level of validation of this model).

### List of hosts

Complete the list of hosts, taking care the the plant name is not already listed.
