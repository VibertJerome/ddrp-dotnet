# Grapholita funebrana (plum fruit moth) - pest event recalibration

- DDRP configuration `26` (`ddrp.DDRPConfiguration`), engine configuration `40`, public PMFL model `20`.
- Analysis: `Docs/ModelAnalyses/Grapholita funebrana - Model analyses.xlsx` / `.pdf` (sheets `model_analyses`, `Venette et al. (2003)`, `AI`, `emergence`).
- Migration: `DDRP.EF/Migrations/20261203115000_RecalibrateGrapholitaFunebranaPestEvents.cs` (not applied).
- Tests: `DDRP.UnitTests/Engine/Species/GrapholitaFunebranaEventCalibrationTests.cs`.
- R export: `BackwardCompatibility/SppParams/PlumFruitMoth.params`.

Only `ddrp.PestEvent` rows change. Stage durations, thresholds and the (absent) emergence distribution are untouched.

## Model parameters used (unchanged)

| Parameter | Value |
| --- | --- |
| Stage order | OverwinteringAdult, Egg, Larvae, Pupae, Adult |
| Overwintering stage | OverwinteringAdult, 80 DD |
| Egg / Larvae / Pupae / Adult | 75 / 175 / 146 / 277 DD |
| Thresholds, method, biofix | 10 / 30 °C, SingleSine, 1 January |
| Emergence distribution | none (mean, variance, bounds and shape are `NULL`): one trajectory, no cohort spread |

## Current rows

| Id | Stage | DD | OW event | Label (En) | Comment (En) |
| --- | --- | --- | --- | --- | --- |
| 131 | Egg | 37.5 | 0 | Mid-development / ~50 % hatch | Halfway through egg stage; total ≈ 75 DD₁₀ |
| 132 | Egg | 75 | 0 | 100 % hatch → larval entry | Critical moment for ovicidal treatment; larvae bore into fruit within hours |
| 133 | Larvae | 87.5 | 0 | Mid-larval (≈ 50 % developed) | Active feeding inside fruit; visible frass & gummosis |
| 134 | Larvae | 175 | 0 | 100 % larval → pupal transition | Mature larvae exit fruit and seek pupation sites |
| 135 | Pupae | 80 | 0 | Mid-pupal (≈ 50 % developed) | First adults may begin to eclose under warm conditions |
| 136 | Pupae | 160 | 0 | 100 % pupal → adult emergence | Completion of metamorphosis; adults begin flight activity |
| 137 | Adult | 30 | 1 | First male catch in traps | Biofix for emergence model; signals start of reproductive period |
| 138 | Adult | 150 | 1 | 50 % adult emergence | Mean emergence point for overwintering generation |
| 139 | Adult | 280 | 1 | 96 % adult emergence | End of overwintering emergence → switch to summer gen. |

## Proposed rows

| Id | Stage | DD | OW event | Label (En) | Change |
| --- | --- | --- | --- | --- | --- |
| 131 | Egg | 37.5 | 0 | Mid-development / ~50 % hatch | unchanged |
| 132 | Egg | 75 | 0 | 100 % hatch → larval entry | unchanged |
| 133 | Larvae | 87.5 | 0 | Mid-larval (≈ 50 % developed) | unchanged |
| 134 | Larvae | 175 | 0 | 100 % larval → pupal transition | unchanged |
| 135 | Pupae | **73** | 0 | Mid-pupal (≈ 50 % developed) | 80 → 73 |
| 136 | Pupae | **146** | 0 | 100 % pupal → adult emergence | 160 → 146 |
| 137 | **OverwinteringAdult** | **0.375** | 1 | First male catch in traps | Adult 30 DD → fraction 0.375 of the overwintering stage |
| 138 | - | - | - | 50 % adult emergence | **deleted** (open question 1) |
| 139 | - | - | - | 96 % adult emergence | **deleted** (open question 1) |

Labels and comments are not modified.

## Rationale per event

- **131, 132 (Egg 37.5 and 75)** - already stage-relative: half and end of the 75 DD egg stage (Charmillot et al. 1979). Under the old rule they were nevertheless dated once only, as cumulative values during the overwintering stage (see the comparison below). No value change; they are now dated in the egg stage of every generation.
- **133, 134 (Larvae 87.5 and 175)** - half and end of the 175 DD larval stage. No value change.
- **135 (Pupae 80 → 73)** - the label means the half-way point of the pupal stage. 80 DD is half of the 160 DD of Charmillot et al. (1979) (workbook sheet `AI`: "½ pupal stage"), but the configured pupal stage is 146 DD (average of 160 and 131 DD, workbook cell `E118`). Half of the configured stage is 73 DD. With 80 DD the event would sit at 55 % of the stage.
- **136 (Pupae 160 → 146)** - the label means the end of the pupal stage (adult emergence). 160 DD exceeds the 146 DD stage: the event was unreachable as a stage event (reported in `PestEventConfigurationIssues`) and used to be read as a cumulative value. Set to the stage duration.
- **137 (Adult 30 → OverwinteringAdult 0.375)** - "First male moths caught in pheromone traps" at 30 DD (base 10 °C) after the start of accumulation (Charmillot et al. 1979, workbook sheet `Venette et al. (2003)` row 13). It is a cumulative value since 1 January for the overwintering generation, hence an event of the overwintering stage: 30 / 80 = 0.375. It stays the only `IsOverwinterEvent = 1` row. The `.params` export already used `OWEventP <- 0.375`.

## Deleted events

| Id | Old row | Reason |
| --- | --- | --- |
| 138 | Adult 150, "50 % adult emergence" | Point of the emergence curve of the overwintering generation, 150 DD after 1 January. Not a stage event: see open question 1. |
| 139 | Adult 280, "96 % adult emergence" | Same, 280 DD after 1 January (Kocourek et al. 1995). It also exceeds the 277 DD adult stage, so it would be reported in `PestEventConfigurationIssues`. |

No event repeated another one for a later flight or generation. `Down` restores both rows with their identifiers.

## Decisions (2026-12-07)

The sections above and the open questions below describe the first proposal (events only). After review of the
workbook (sheets `AI` and `emergence`), option **b** of open question 1 was chosen: the migration also configures the
emergence distribution. Final content of the migration:

| Item | Before | After |
| --- | --- | --- |
| Emergence distribution | none | normal, mean 150 DD, variance 3600 DD² (standard deviation 60 DD, sheet `emergence`), bounds 80-280 DD |
| `OverwinteringAdultDD` | 80 (start of the flight, about 10 % emergence) | **150** (median, as for the other CTIFL models) |
| 135 Mid-pupal | Pupae 80 | Pupae **73** |
| 136 100 % pupal → adult emergence | Pupae 160 | Pupae **146** |
| 137 First male catch in traps | Adult 30 | OverwinteringAdult, fraction **0.2** (30 / 150) |
| 138 50 % adult emergence | Adult 150 | OverwinteringAdult, fraction **1**; French label fixed ("50 % émergence d'adultes") |
| 139 96 % adult emergence | Adult 280 | deleted: upper bound of the distribution, read on the cohort curves |
| new: First eggs (end of pre-oviposition) | - | Adult **35** (`AdultPreOvipositionDD`); identifier assigned by the database |

The standard deviation is the 60 DD checked in sheet `emergence` (12 % at 80 DD, 50 % at 150 DD, 98.5 % at 280 DD);
sheet `AI` mentions "±70". The stage `OverwinteringAdult` is kept as it is (open question 4).

Dates on the synthetic weather after the migration (point simulation / cohort simulation, 7 cohorts):

| Event | G0 | G1 | G2 | G3 |
| --- | --- | --- | --- | --- |
| First male catch in traps | 04-07 / 04-07 | | | |
| 50 % adult emergence | 05-06 / 05-07 | | | |
| Mid-development / ~50 % hatch | | 05-11 / 05-12 | 07-14 / 07-14 | 09-06 / 09-08 |
| 100 % hatch → larval entry | | 05-16 / 05-17 | 07-16 / 07-16 | 09-10 / 09-11 |
| Mid-larval | | 05-27 / 05-28 | 07-21 / 07-22 | 09-20 / 09-23 |
| 100 % larval → pupal transition | | 06-05 / 06-06 | 07-28 / 07-29 | 10-06 / 10-08 |
| Mid-pupal | | 06-12 / 06-13 | 08-03 / 08-04 | 10-26 / 10-27 |
| 100 % pupal → adult emergence | | 06-19 / 06-20 | 08-08 / 08-09 | - / 11-08 |
| First eggs (end of pre-oviposition) | | 06-21 / 06-22 | 08-11 / 08-12 | - |

Compared with the first proposal (overwintering stage at 80 DD), every date of generations 1 to 3 is later: the
trajectory is now the median individual, not the first ones (generation 1: 6 to 12 days later). First-generation
adult emergence falls at about 560 cumulative DD (workbook: summer generation 10 % at ~450 DD, 50 % at ~630 DD).

The R export now carries the distribution, `OWadultDD` 150, `adultEventDD` 35 and `OWEventP` 1 ("50 % adult
emergence"); `PlumFruitMoth` joins the R parity harness.

## Open questions (first proposal)

1. **Emergence percentages of the overwintering generation (former events 138 and 139).** 150 DD and 280 DD are cumulative degree-days since 1 January. The overwintering stage lasts 80 DD, so they would be fractions 1.875 and 3.5 (not reachable); left on the adult stage they would be dated 150 DD into the adult stage of each *summer* generation, which is not what the labels say. Options:
   - **a. Keep them deleted** (this proposal): the percentages are not events.
   - **b. Configure the emergence distribution** proposed in the workbook (sheets `AI` and `emergence`: mean 150 DD, bounds 80-280 DD, normal shape, spread "±70" or "60"; the variance in DD² has to be decided). 50 % and 96 % emergence are then given by the cohorts (stage abundances), and a single event "adult emergence" on OverwinteringAdult with fraction 1 would date the emergence of each cohort. This changes model parameters (`EmergenceDistribution*`, and the meaning of `OverwinteringAdultDD`), so it is not done here.
   - **c. One event "start of emergence" on OverwinteringAdult with fraction 1** (80 DD, described in the workbook as "10 % emergence" / "max is at 80 degree-days"). This is a new label, not a conversion of 138 or 139.
2. **Mid-pupal event 135: 73 or 80 DD?** 73 DD follows the label for the configured 146 DD stage. If the comment ("first adults may begin to eclose") is what matters, 80 DD (55 % of the stage) can be kept: it is valid under the new rule too.
3. **No adult-stage event.** ddrp_v3 turns pest event maps on only when `eggEventDD`, `larvaeEventDD`, `pupaeEventDD`, `adultEventDD` and `OWEventP` are all defined. The configuration has no adult event after this migration, so the export has no `adultEventDD` and the R harness keeps PEMs off for this species. A candidate is the end of pre-oviposition (`AdultPreOvipositionDD` = 35 DD, "start of egg laying"), or the oviposition peak (`AdultOvipositionPeakDD` = 115 DD); both would be new events to validate.
4. **Stage `OverwinteringAdult` versus biology.** The workbook states that the species overwinters as a late-instar larva and pupates in early spring. The 80 DD "OverwinteringAdult" stage stands for the period from 1 January to the start of the first flight. Not changed here; it only matters for the wording of event 137 (moths are caught while the model is still in its overwintering stage).

## R export (`PlumFruitMoth.params`)

ddrp_v3 takes one event per stage. The end-of-stage events are exported because they are the ones a grower acts on (hatch for treatment timing, larvae leaving the fruit, adult emergence = start of the next flight):

| Parameter | Before | After |
| --- | --- | --- |
| `eggEventDD` / label | 37.5, "Mid-development / ~50 % hatch" | 75, "100 % hatch → larval entry" |
| `larvaeEventDD` / label | 87.5, "Mid-larval (≈ 50 % developed)" | 175, "100 % larval → pupal transition" |
| `pupaeEventDD` / label | 80, "Mid-pupal (≈ 50 % developed)" | 146, "100 % pupal → adult emergence" |
| `adultEventDD` | absent | absent (open question 3) |
| `OWEventP` / `OWEventLabel` | 0.375, "First male catch in traps" | unchanged |
| `PEMnumgens` | absent | 3 (three generations are reached on the synthetic weather; ddrp_v3 maximum is 4) |

The mid-stage events (37.5, 87.5 and 73 DD) exist only in DDRP. The R harness was not run.

## Before / after on the synthetic weather

Weather: `DDRP.UnitTests/Reference/RParity/weather.csv` (2023, 1846.8 DD base 10 °C over the year), single trajectory with the nominal stage durations.

Stage timeline (same before and after):

| Date | Stage entered | Generation | Cumulative DD |
| --- | --- | --- | --- |
| 01-01 | OverwinteringAdult | 0 | 0 |
| 04-23 | Egg | 1 | 85.3 |
| 05-06 | Larvae | 1 | 155.7 |
| 05-28 | Pupae | 1 | 334.3 |
| 06-13 | Adult | 1 | 482.9 |
| 07-06 | Egg | 2 | 763.3 |
| 07-11 | Larvae | 2 | 837.1 |
| 07-22 | Pupae | 2 | 1008.9 |
| 08-03 | Adult | 2 | 1158.4 |
| 08-27 | Egg | 3 | 1437.1 |
| 09-03 | Larvae | 3 | 1504.4 |
| 09-23 | Pupae | 3 | 1681.5 |
| 10-28 | Adult | 3 | 1823.5 |

Event dates. "Before" applies the former rule (stage-relative only when the cohort is in the event stage and the value fits the stage, otherwise cumulative degree-days; one date per event) to the same daily trajectory, because the former engine code is no longer in the working copy. "After" is the output of `DDRPModelService.RunSimulation` with the proposed rows.

| Id | Event | Before (old rows, old rule) | After G0 | After G1 | After G2 | After G3 |
| --- | --- | --- | --- | --- | --- | --- |
| 137 | First male catch in traps | 04-07 (cumulative 30 DD) | 04-07 | - | - | - |
| 131 | Mid-development / ~50 % hatch | 04-10 (cumulative, during overwintering) | - | 04-29 | 07-08 | 08-30 |
| 132 | 100 % hatch → larval entry | 04-22 (cumulative, during overwintering) | - | 05-06 | 07-11 | 09-03 |
| 133 | Mid-larval (≈ 50 % developed) | 04-24 (cumulative, during the egg stage) | - | 05-18 | 07-16 | 09-12 |
| 134 | 100 % larval → pupal transition | 05-28 (stage-relative) | - | 05-28 | 07-22 | 09-23 |
| 135 | Mid-pupal (≈ 50 % developed) | 04-23 (cumulative 80 DD, during overwintering) | - | 06-05 | 07-28 | 10-06 |
| 136 | 100 % pupal → adult emergence | 05-08 (cumulative 160 DD, during the larval stage) | - | 06-13 | 08-03 | 10-28 |
| 138 | 50 % adult emergence | 05-06 (cumulative 150 DD) | deleted | | | |
| 139 | 96 % adult emergence | 05-23 (cumulative 280 DD) | deleted | | | |

Reading:

- Only events 137 and 134 were dated at the moment their label describes. Every other egg, larval and pupal event was dated weeks too early, during a stage that is not its own, and only once in the season.
- After the migration the first-generation adult emergence (event 136) falls on 13 June at 483 cumulative DD, consistent with "the flight of the second generation began at 450-500 day-degrees" (Charmillot et al. 1979).
- The dates of 138 and 139 disappear from the output until open question 1 is settled.
