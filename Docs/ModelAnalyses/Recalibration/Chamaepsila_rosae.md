# Chamaepsila rosae (carrot rust fly) — pest event recalibration to the R ddrp_v3 event rule

- Public PMFL model 14, engine configuration 34.
- DDRP configuration **24**: overwintering pupae, stage order `OP, A, E, L, P` (export `CarrotRustFly_1.params`).
- DDRP configuration **33**: overwintering larvae, stage order `OL, P, A, E, L` (export `CarrotRustFly_2.params`).
- Migration: `DDRP.EF/Migrations/20261203113000_RecalibrateChamaepsilaPestEvents.cs` (not applied).
- Tests: `DDRP.UnitTests/Engine/Species/ChamaepsilaEventCalibrationTests.cs`.
- Source of the values: `Docs/ModelAnalyses/Chamaepsila rosae - Model analyses.xlsx` (synthesis table, rows 279-312) and
  the rows of `ddrp.PestEvent` read on 2026-12-03.

No model parameter is changed. Stage durations used below (both configurations, thresholds 3 / 30 °C, single sine,
biofix 1 January): egg 106 DD, larvae 511 DD, pupae 333 DD, adult 259 DD (pre-oviposition 101 DD, oviposition 59 DD,
peak of oviposition 29.5 DD after its start); one full generation = 1209 DD. Overwintering stage: 326 DD (pupae,
emergence distribution normal, mean 331, variance 49, bounds 300-360) or 300 DD (larvae, mean 319, variance 49,
bounds 270-368).

## Event rule (reminder)

An event belongs to one stage and is reached on the first day the cohort is in that stage with `StageEventDD`
degree-days accumulated since the start of the stage, once per generation (0 = overwintering generation). For the
overwintering stage the value is a fraction (0-1) of the cohort's own overwintering duration. With cohorts, the date
of an event is the weighted mean of the cohort dates.

## Configuration 24 (overwintering pupae)

### Current rows

| Id | Stage | DD | OW | Label (en) | Comment (en) |
| --- | --- | --- | --- | --- | --- |
| 120 | OverwinteringPupae | 0 | 1 | Overwintered pupae (diapause) | Pupal stage persists through winter. |
| 121 | Pupae | 326 | 0 | First adult emergence | End of diapause → first flight. |
| 122 | Pupae | 337 | 0 | 50% adult emergence | Peak of emergence window. |
| 123 | Adult | 0 | 0 | Adult emergence / flight start | Use as day 0 for adult within-stage DDs. |
| 124 | Adult | 101 | 0 | First eggs (end of pre-ovip) | Pre-oviposition complete; oviposition begins. |
| 125 | Adult | 130.5 | 0 | Peak oviposition | ~50% of eggs laid (within oviposition). |
| 126 | Adult | 160 | 0 | End of oviposition | Egg laying largely finished. |
| 127 | Adult | 259 | 0 | Adult stage ends | Lifespan limit. |
| 128 | Larvae | 0 | 0 | Egg hatch → larval feeding starts | Young larvae begin tunneling. |
| 129 | Larvae | 255 | 0 | Mid-larval development | Main feeding → highest damage risk. |
| 130 | Larvae | 511 | 0 | Larval pupation starts | Mature larvae leave roots to pupate. |
| 157 | Adult | 326 | 0 | 1st flight - start | Threshold based on total DD. |
| 158 | Adult | 456.5 | 0 | 1st flight - peak | Threshold based on total DD. |
| 159 | Adult | 585 | 0 | 1st flight - end | Threshold based on total DD. |
| 160 | Adult | 1535 | 0 | 2nd flight - start | Threshold based on total DD. |
| 161 | Adult | 1665.5 | 0 | 2nd flight - peak | Threshold based on total DD. |
| 162 | Adult | 1794 | 0 | 2nd flight - end | Threshold based on total DD. |
| 163 | Adult | 2744 | 0 | Autumn flight 1 - start | Threshold based on total DD. |
| 164 | Adult | 2874.5 | 0 | Autumn flight 1 - peak | Threshold based on total DD. |
| 165 | Adult | 3003 | 0 | Autumn flight 1 - end | Threshold based on total DD. |
| 166 | Adult | 3953 | 0 | Autumn flight 2 - start | Threshold based on total DD. |
| 167 | Adult | 4083.5 | 0 | Autumn flight 2 - peak | Threshold based on total DD. |
| 168 | Adult | 4212 | 0 | Autumn flight 2 - end | Threshold based on total DD. |

With the new rule and these rows, `PestEventConfigurationIssues` reports 13 events: 122 (337 DD > 333 DD of the pupal
stage) and 157-168 (326 to 4212 DD > 259 DD of the adult stage).

### Proposed rows

| Id | Stage | DD | OW | Label (en) | Change |
| --- | --- | --- | --- | --- | --- |
| 120 | OverwinteringPupae | 0 | 1 | Overwintered pupae (diapause) | unchanged |
| 121 | **OverwinteringPupae** | **0.985** | **1** | First adult emergence | stage, value, flag |
| 122 | **OverwinteringPupae** | **1** | **1** | 50% adult emergence | stage, value, flag |
| 123 | Adult | 0 | 0 | Adult emergence / flight start | unchanged |
| 124 | Adult | 101 | 0 | First eggs (end of pre-ovip) | unchanged |
| 125 | Adult | 130.5 | 0 | Peak oviposition | unchanged |
| 126 | Adult | 160 | 0 | End of oviposition | unchanged |
| 127 | Adult | 259 | 0 | Adult stage ends | unchanged |
| 128 | Larvae | 0 | 0 | Egg hatch → larval feeding starts | French label only (was stored in English) |
| 129 | Larvae | 255 | 0 | Mid-larval development | unchanged |
| 130 | Larvae | 511 | 0 | Larval pupation starts | unchanged |
| 157-168 | | | | 12 flight events | **deleted** |

### Rationale

- **121 "First adult emergence" (comment "End of diapause → first flight")**. 326 is `OWpupaeDD` ("DDs until OW pupae
  first adult" in the workbook): a cumulative value since 1 January that describes the end of the overwintering
  stage, not the summer pupal stage it was stored on (on that stage it would now be dated 7 DD before the end of every
  summer pupal stage). It becomes an event of the overwintering stage. The fraction applies to each cohort's own
  duration and the date is the weighted mean over cohorts, so the fraction that keeps the stored threshold is
  326 / 331 (distribution mean) = 0.985. The date on the synthetic weather is unchanged (17 April).
- **122 "50% adult emergence" (comment "Peak of emergence window")**. 337 DD is the laboratory value for 50 % emergence
  (Stevenson 1981, refitted with a 3 °C threshold); as a cumulative value it cannot be a pupal-stage event (337 > 333)
  and, as a fraction of the mean cohort (337 / 331 = 1.018), it would exceed 1. In the model, 50 % emergence is by
  construction the mean of the emergence distribution (331 DD): fraction **1** (each cohort's emergence), whose
  weighted mean over cohorts is the median emergence date. The event moves from 337 to about 331 DD (one day earlier
  on the synthetic weather), which is the value the model itself uses for emergence.
- **123-127 (adult), 128-130 (larvae)**: already degree-days since the start of their stage, within the stage
  duration (259 and 511 DD); they are now dated for every generation. 127 (259 DD) and 130 (511 DD) equal the stage
  duration and are reached on the last day of the stage.
- **128**: `StageEventFr` contained the English text; set to "Éclosion des œufs → début de l'alimentation larvaire".

### Deleted events

157-168 ("1st flight", "2nd flight", "Autumn flight 1", "Autumn flight 2", each with start / peak / end). Their values
are 326 + n × 1209 + {0, 130.5, 259} DD: the overwintering duration, n full generations, then the adult events at 0 DD
(123, flight start), 130.5 DD (125, peak, same threshold as the peak of oviposition) and 259 DD (127, end of the adult
stage). They only repeat 123, 125 and 127 for each flight; these three are now dated once per generation
(generation 0 = 1st flight, generation 1 = 2nd flight, ...).

## Configuration 33 (overwintering larvae)

### Current rows

| Id | Stage | DD | OW | Label (en) | Comment (en) |
| --- | --- | --- | --- | --- | --- |
| 108 | Larvae | 0 | 1 | Overwintered larvae (spring start) | Larvae present in soil as winter ends. |
| 110 | Larvae | 255 | 0 | Mid-larval development | Main feeding → highest damage risk. |
| 111 | Larvae | 511 | 0 | Larval pupation starts | Larval damage tails off as pupation begins. |
| 112 | Pupae | 0 | 0 | Pupal formation | Newly formed pupae from OW larvae. |
| 113 | Pupae | 167 | 0 | Mid-pupal development | Metamorphosis halfway. |
| 114 | Pupae | 333 | 0 | Adult emergence | Adults begin to appear. |
| 115 | Adult | 0 | 0 | Adult emergence / flight start | First trap catches. |
| 116 | Adult | 101 | 0 | First eggs (end of pre-ovip) | Pre-oviposition complete; oviposition begins. |
| 117 | Adult | 130.5 | 0 | Peak oviposition | ~50% of total eggs laid (within oviposition). |
| 118 | Adult | 160 | 0 | End of oviposition | Egg laying largely finished. |
| 119 | Adult | 259 | 0 | Adult stage ends | Lifespan limit (if needed for models). |
| 169 | Adult | 633 | 0 | 1st flight - start | Threshold based on total DD. |
| 170 | Adult | 763.5 | 0 | 1st flight - peak | Threshold based on total DD. |
| 171 | Adult | 892 | 0 | 1st flight - end | Threshold based on total DD. |
| 172 | Adult | 1842 | 0 | 2nd flight - start | Threshold based on total DD. |
| 173 | Adult | 1972.5 | 0 | 2nd flight - peak | Threshold based on total DD. |
| 174 | Adult | 2101 | 0 | 2nd flight - end | Threshold based on total DD. |
| 175 | Adult | 3051 | 0 | Autumn flight 1 - start | Threshold based on total DD. |
| 176 | Adult | 3181.5 | 0 | Autumn flight 1 - peak | Threshold based on total DD. |
| 177 | Adult | 3310 | 0 | Autumn flight 1 - end | Threshold based on total DD. |
| 178 | Adult | 4260 | 0 | Autumn flight 2 - start | Threshold based on total DD. |
| 179 | Adult | 4390.5 | 0 | Autumn flight 2 - peak | Threshold based on total DD. |
| 180 | Adult | 4519 | 0 | Autumn flight 2 - end | Threshold based on total DD. |

### Proposed rows

| Id | Stage | DD | OW | Label (en) | Change |
| --- | --- | --- | --- | --- | --- |
| 108 | **OverwinteringLarvae** | 0 | 1 | Overwintered larvae (spring start) | stage |
| 110 | Larvae | 255 | 0 | Mid-larval development | unchanged |
| 111 | Larvae | 511 | 0 | Larval pupation starts | unchanged |
| 112 | Pupae | 0 | 0 | Pupal formation | unchanged |
| 113 | Pupae | 167 | 0 | Mid-pupal development | unchanged |
| 114 | Pupae | 333 | 0 | Adult emergence | unchanged |
| 115 | Adult | 0 | 0 | Adult emergence / flight start | unchanged |
| 116 | Adult | 101 | 0 | First eggs (end of pre-ovip) | unchanged |
| 117 | Adult | 130.5 | 0 | Peak oviposition | unchanged |
| 118 | Adult | 160 | 0 | End of oviposition | unchanged |
| 119 | Adult | 259 | 0 | Adult stage ends | unchanged |
| 169-180 | | | | 12 flight events | **deleted** |

### Rationale

- **108 "Overwintered larvae (spring start)"** is flagged as the overwintering event but was stored on the summer
  larval stage: with the new rule it would be dated at egg hatch of generations 1, 2, ... with a wrong label, and never
  for the overwintering generation. It moves to `OverwinteringLarvae` with fraction 0 (start of the season).
- **110-119**: already degree-days since the start of their stage and within the stage durations. Pupae and adults
  follow the overwintering larvae, so 112-119 are dated from generation 0; 110-111 from generation 1.
- **169-180 deleted**: 300 (overwintering larvae) + 333 (pupae) + n × 1209 + {0, 130.5, 259} DD, i.e. the adult events
  115, 117 and 119 repeated for each flight.

## Before / after on the synthetic weather

`DDRP.UnitTests/Reference/RParity/weather.csv` (2023, 3621 DD above 3 °C over the year), dates of
`DDRPModelService.RunSimulationWithCohorts` (7 cohorts, weighted mean). "Before" = old rule: stage-relative when the
cohort is in the event stage and the value fits in the stage, otherwise first day the cumulative degree-days since
1 January reach the value (one date per event).

### Configuration 24

| Id | Event | Before | After (generation 0 / 1 / 2 / 3) |
| --- | --- | --- | --- |
| 120 | Overwintered pupae (diapause) | 01-01 | 01-01 |
| 121 | First adult emergence | 04-17 (326 DD) | 04-17 |
| 122 | 50% adult emergence | 04-18 (337 DD) | 04-17 |
| 123 | Adult emergence / flight start | 04-18 | 04-18 / 07-06 / 09-05 |
| 124 | First eggs (end of pre-ovip) | 04-27 | 04-27 / 07-10 / 09-10 |
| 125 | Peak oviposition | 04-29 | 04-29 / 07-11 / 09-12 |
| 126 | End of oviposition | 05-02 | 05-02 / 07-12 / 09-15 |
| 127 | Adult stage ends | 05-09 | 05-09 / 07-17 / 09-21 |
| 128 | Egg hatch → larval feeding starts | 05-18 | – / 05-18 / 07-22 / 09-30 |
| 129 | Mid-larval development | 06-03 | – / 06-03 / 08-03 / 10-23 |
| 130 | Larval pupation starts | 06-17 | – / 06-17 / 08-17 / 12-26 |
| 157 / 158 / 159 | 1st flight start / peak / end | 04-17 / 04-29 / 05-09 | deleted → 123 / 125 / 127, generation 0 |
| 160 / 161 / 162 | 2nd flight start / peak / end | 07-04 / 07-11 / 07-16 | deleted → 123 / 125 / 127, generation 1 |
| 163 / 164 / 165 | Autumn flight 1 start / peak / end | 09-04 / 09-12 / 09-21 | deleted → 123 / 125 / 127, generation 2 |
| 166 / 167 / 168 | Autumn flight 2 start / peak / end | not reached | deleted (generation 3 adults not reached either) |

### Configuration 33

| Id | Event | Before | After (generation 0 / 1 / 2) |
| --- | --- | --- | --- |
| 108 | Overwintered larvae (spring start) | 01-01 | 01-01 |
| 112 | Pupal formation | 04-17 | 04-17 / 07-05 / 09-05 |
| 113 | Mid-pupal development | 05-02 | 05-02 / 07-12 / 09-14 |
| 114 | Adult emergence | 05-13 | 05-13 / 07-19 / 09-25 |
| 115 | Adult emergence / flight start | 05-14 | 05-14 / 07-20 / 09-26 |
| 116 | First eggs (end of pre-ovip) | 05-21 | 05-21 / 07-24 / 10-04 |
| 117 | Peak oviposition | 05-23 | 05-23 / 07-26 / 10-06 |
| 118 | End of oviposition | 05-25 | 05-25 / 07-27 / 10-09 |
| 119 | Adult stage ends | 05-31 | 05-31 / 08-01 / 10-18 |
| 110 | Mid-larval development | 06-21 | – / 06-21 / 08-20 |
| 111 | Larval pupation starts | 07-04 | – / 07-04 / 09-04 |
| 169 / 170 / 171 | 1st flight start / peak / end | 05-12 / 05-22 / 05-30 | deleted → 115 / 117 / 119, generation 0 |
| 172 / 173 / 174 | 2nd flight start / peak / end | 07-18 / 07-25 / 07-31 | deleted → 115 / 117 / 119, generation 1 |
| 175 / 176 / 177 | Autumn flight 1 start / peak / end | 09-24 / 10-05 / 10-17 | deleted → 115 / 117 / 119, generation 2 |
| 178 / 179 / 180 | Autumn flight 2 start / peak / end | not reached | deleted |

The "before" dates of the stage-relative events are those of their first occurrence; the "before" dates of the flight
events are computed from the cumulative degree-days of the same weather. The retained adult events reproduce the
deleted flight dates within one or two days (the flights were computed for the nominal cohort, the new dates are
cohort-weighted).

## R export (`BackwardCompatibility/SppParams`)

ddrp_v3 keeps one event per stage. Exported:

| File | `OWEventP` | `larvaeEventDD` | `pupaeEventDD` | `adultEventDD` |
| --- | --- | --- | --- | --- |
| `CarrotRustFly_1.params` (configuration 24) | 0.985 "First adult emergence" | 255 "Mid-larval development" | none | 101 "First eggs (end of pre-ovip)" |
| `CarrotRustFly_2.params` (configuration 33) | 0 "Overwintered larvae (spring start)" | 255 "Mid-larval development" | 333 "Adult emergence" | 101 "First eggs (end of pre-ovip)" |

Choices: emergence of the overwintering generation is carried by the overwintering event (24) or the pupal event at
the end of the stage (33), so the adult event is the start of egg laying (start of the risk for the crop) rather than
a second "emergence"; the larval event is the period of highest damage. Previous exports: file 1 had
`larvaeEventDD` 0, `pupaeEventDD` 326 "First adult emergence" (cumulative, wrong stage), `adultEventDD` 0,
`OWEventP` 0; file 2 had `pupaeEventDD` 0 and `adultEventDD` 0.

`eggEventDD` (both files), `pupaeEventDD` (file 1) and `PEMnumgens` are **not exported**: DDRP defines no egg event
for this species (and no pupal event in configuration 24), and upstream ddrp_v3 only produces Pest Event Maps when
every event parameter and `PEMnumgens` exist. Pest event parity therefore stays skipped for both files (as before).
The golden outputs must be regenerated by the main session if the harness copies the `.params` files.

## Decisions (2026-12-07)

The open questions below were settled as follows. The tables above describe the proposal before these decisions.
This DDRP model is due to be replaced by the SWAT model, so the events are kept as they are apart from the points below.

1. Event 121: option (a), fraction 0.985.
2. Near-identical emergence dates: every event is kept.
3. Flight labels: 125 and 117 are renamed "Peak oviposition / flight peak" ("Pic d'oviposition / pic de vol"); 127 and
   119 are renamed "Adult stage ends / end of flight" ("Fin du stade adulte / fin de vol"). Same values.
4. Cohort means for "start" events: nothing to do (R rule).
5. Events added so that the R harness can compare event dates: "Mid-egg development" (Egg, 53 DD, comment
   "Embryonic development halfway.") in both configurations, and "Mid-pupal development" (Pupae, 167 DD, same texts
   as event 113) in configuration 24. Their identifiers are assigned by the database. Both exports now carry
   `eggEventDD` 53, `pupaeEventDD` (167 in file 1, 333 in file 2) and `PEMnumgens` 3 (`PemNumGens` stays NULL in the
   database: the engine dates every generation reached), so ddrp_v3 produces its pest event maps for this species.
6. Asymmetry between the two configurations: left as is.

## Open questions (as raised before the decisions)

1. **"First adult emergence" (121) — which "first"?** The proposal keeps the stored threshold (326 DD → fraction
   0.985 of the mean cohort), dated the same day as "50% adult emergence" on the synthetic weather (5 DD apart).
   Options: (a) keep 0.985; (b) 300 / 331 = 0.906, the lower bound of the emergence distribution (true first
   emergence of the model, about 3 days earlier on the synthetic weather); (c) delete it, since 122 and 123 already
   date the emergence. Note that `OverwinteringPupaeDD` = 326 while the distribution mean is 331.
2. **Three near-identical dates in configuration 24, generation 0**: 121 (04-17), 122 (04-17) and 123 "Adult emergence
   / flight start" (04-18). Same for 114 / 115 in configuration 33 (end of pupae, start of adults, every generation).
   Keep them all, or keep one emergence event per configuration?
3. **Flight labels**: after the deletion the word "flight" only remains in "Adult emergence / flight start". If the
   flight peak and end must stay visible, rename 125 / 117 to "Peak oviposition / flight peak" and 127 / 119 to
   "Adult stage ends / end of flight" (labels only, same values). Not done: labels are authoritative.
4. **Events dated as "start" are cohort means**: with cohorts, an event at 0 DD of a stage is dated at the weighted
   mean of the cohort dates, i.e. the median start, not the first individuals. This is the R rule, not a calibration
   issue.
5. **Egg (and pupal) events for the R Pest Event Maps**: the workbook proposes `eggEventDD` = 53 (mid-egg
   development) and `pupaeEventDD` = 167 (mid-pupal development, already event 113 in configuration 33). Adding an
   egg event to both configurations and a pupal event to configuration 24, then `PemNumGens`, would allow the R
   harness to compare event dates. Not done: these events do not exist in the database.
6. **Asymmetry between the two configurations**: 24 has "Egg hatch → larval feeding starts" (Larvae 0) and no pupal
   event; 33 has pupal events and no egg-hatch event. Align them?
