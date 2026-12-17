# Dysaphis plantaginea (rosy apple aphid) — pest event recalibration to the R ddrp_v3 event rule

- Public PMFL model 27, engine configuration 2, DDRP configuration **19** (version `0.5.0-alpha`).
- Analysis: `Docs/ModelAnalyses/Dysaphis plantaginea - Model analyses.xlsx` / `.pdf` (Graf et al. 1985,
  doi:10.1111/j.1439-0418.1985.tb02011.x and doi:10.1111/j.1439-0418.1985.tb01990.x; Graf et al. 2006,
  doi:10.1111/j.1570-7458.2006.00411.x).
- Migration: `DDRP.EF/Migrations/20261203110000_RecalibrateDysaphisPestEvents.cs` (not applied).
- Tests: `DDRP.UnitTests/Engine/Species/DysaphisEventCalibrationTests.cs`.
- R export: `BackwardCompatibility/SppParams/RosyAppleAphid.params`.

Only `ddrp.PestEvent` rows change. No stage duration or other model parameter is modified. Labels and comments are
not modified. Rows read from the dev database (read-only) on 2026-12-03.

## Model parameters used for the conversion (unchanged)

| Parameter | Value |
| --- | --- |
| Stage order | OverwinteringEgg (0), Larvae (1), Adult (2) — R `stgorder <- c("OE", "L", "A")`. **No Egg stage**: the generations after the fundatrix are viviparous |
| Overwintering stage | OverwinteringEgg, `OverwinteringEggDD` = 125 (nominal) |
| Emergence (hatch) distribution | normal, mean 143 DD, variance 149 DD² (σ = 12.2 DD), bounds 115–170 DD |
| Cohorts (point simulation, 7 bounded, 99 %) | hatch at 120.5, 127.9, 135.2, 142.6, 150.0, 157.4, 164.8 DD (weights 4.7, 11.6, 20.1, 24.5, 20.7, 12.3, 5.2 %) |
| `EggDD` / `LarvaeDD` / `AdultDD` | 133.2 (unused: Egg is not in the stage order) / 126.1 / 429.4 |
| `AdultPreOvipositionDD`, `AdultOvipositionPeakDD` | 15, 99 |
| LDT / UDT, method, start | 4.5 / 30 °C, SingleSine, 1 January |
| `PemNumGens`, `ObligateDiapause` | NULL, NULL |

## Current rows

| Id | Stage | DD | IsOverwinterEvent | Label (EN) | Label (FR) | Comment (EN) |
| --- | --- | --- | --- | --- | --- | --- |
| 91 | Egg | 125 | 1 | Onset of hatch (7%) | Début de l'éclosion (7%) | Onset of hatch (≈5–10%) often occurs a bit before 143 DD (e.g., ~120–130 DD). |
| 92 | Egg | 143 | 1 | Median of hatch (50%) | Médiane de l'éclosion (50%) | Median (~50%) near ≈143 DD. |
| 94 | Egg | 160 | 1 | Near-completion | Quasi-complète | Near-completion (~90–95%) around ≈155–165 DD, depending on how much spread you assume (k). |

The three values are cumulative degree-days since 1 January (workbook, synthesis: "Spring emergence (egg hatch → first
fundatrices)"; sheet `DD_Model_Dplantaginea`, row `egg_hatch`: DD10/50/90 = 130/143/160, clock start 1 January). They
are quantiles of the emergence distribution of the model itself: with the normal law (143, variance 149),
P(hatch ≤ 125 DD) = 7.0 %, P(≤ 143 DD) = 50 %, P(≤ 160 DD) = 91.8 %.

They are stored on the stage `Egg`, which is not in the stage order. Under the old rule they were therefore always
compared with the cumulative degree-days. With the new rule the three are reported in `PestEventConfigurationIssues`
("stage Egg is not in the stage order") and none is dated.

## Proposed rows

| Id | Stage | DD old → new | IsOverwinterEvent | Label | Change |
| --- | --- | --- | --- | --- | --- |
| 91 | Egg → **OverwinteringEgg** | 125 → **0.874125874125874** | 1 | Onset of hatch (7%) | stage; cumulative DD → fraction 125 / 143 |
| 92 | Egg → **OverwinteringEgg** | 143 → **1** | 1 | Median of hatch (50%) | stage; cumulative DD → fraction 1 (end of the stage) |
| 94 | Egg | 160 | 1 | Near-completion | **deleted** (cannot be expressed, see open question 1) |

## Rationale per event

- **92 "Median of hatch (50%)", 143 DD → OverwinteringEgg, fraction 1.** The hatch of the overwintering eggs is the end
  of the overwintering stage. 143 DD is the mean of the emergence distribution, i.e. the overwintering duration of the
  mean cohort. Fraction 1 dates each cohort on its own hatch; the weighted mean over the cohorts is the median hatch
  (symmetric distribution). Same construction as "50% adult emergence" of Chamaepsila rosae and "50% Spring Emergence"
  of Halyomorpha halys.
- **91 "Onset of hatch (7%)", 125 DD → OverwinteringEgg, fraction 125 / 143 = 0.874125874125874.** The event precedes
  the hatch of the mean cohort, so it lies inside the overwintering stage. The fraction applies to each cohort's own
  duration and the date is the weighted mean over the cohorts: the fraction that keeps the stored threshold is the
  value divided by the distribution mean (the mean cohort is dated exactly at 125 DD since 1 January; checked by the
  tests). The denominator is the distribution mean (143), not the nominal `OverwinteringEggDD` (125), because the
  cohort durations come from the distribution (see open question 2).
- **94 "Near-completion", 160 DD → deleted.** 160 DD is later than the hatch of the mean cohort: as a fraction it would
  be 160 / 143 = 1.119 > 1, which is not a valid overwintering event. The only stage-relative form is
  160 − 143 = 17 DD into the larval stage (nymphs of the fundatrix), but a larval event is dated for **every**
  generation, and "near-completion of hatch" has no meaning for the viviparous generations 1 and later (five more
  occurrences on the synthetic weather). It cannot be expressed without an engine or model change, so no value was
  invented; the row is removed so that the configuration reports no issue, and the migration `Down` restores it.
  **This deletion is a proposal to be confirmed** (open question 1).
- **IsOverwinterEvent** stays 1 on rows 91 and 92, which now really belong to the overwintering stage (generation 0).

## Deleted events

- **94 "Near-completion"** (Egg, 160 DD). Not a repetition for a later generation: deleted because it cannot be
  expressed with the R rule (see above and open question 1). No other event is deleted.

## Before / after on the synthetic weather

Weather: `DDRP.UnitTests/Reference/RParity/weather.csv` (2023, about 3 180 DD above 4.5 °C, six generations
G0–G5), latitude 44, 7 cohorts.
"Before (old rule)" = first day the cumulative degree-days since 1 January reach the value (the stage Egg is not in
the stage order, so the old rule always used the cumulative comparison). "Before (current engine)" = current rows with
the new rule. "After" = current engine with the proposed rows (weighted mean of the cohorts).

| Id | Event | Before (old rule) | Before (current engine) | After |
| --- | --- | --- | --- | --- |
| 91 | Onset of hatch (7%) | 2023-03-30 | not dated (reported issue) | 2023-03-30 (G0) |
| 92 | Median of hatch (50%) | 2023-04-04 | not dated (reported issue) | 2023-04-03 (G0) |
| 94 | Near-completion | 2023-04-06 | not dated (reported issue) | deleted |

The median moves by one day: it is now the rounded weighted mean of the seven cohort hatch dates instead of the day
the cumulative degree-days cross 143. For reference, the cumulative degree-days reach the bounds of the distribution
(115 and 170 DD) on 2023-03-27 and 2023-04-08.

Alternative for event 94 (not retained), Larvae 17 DD: 2023-04-06 (G0), then 2023-05-28 (G1), 2023-07-01 (G2),
2023-07-30 (G3), 2023-08-31 (G4), 2023-10-15 (G5).

## R export (`.params`)

ddrp_v3 has one event per stage. The two remaining events are on the overwintering stage, so only one is exported:
`OWEventP <- 1` with `OWEventLabel <- "Median of hatch (50%)"` (end of the overwintering egg stage; it needs no
assumption on the denominator of the fraction). The previous export already had `OWEventP <- 1` but with the label
"Onset of hatch (7%)", which did not match. "Onset of hatch (7%)" (`OWEventP` 0.874125874125874) is documented in a
comment and not exported. There is no larvae or adult event, and no egg or pupae stage: `eggEventDD`,
`larvaeEventDD`, `pupaeEventDD`, `adultEventDD` and `PEMnumgens` are not exported (Pest Event Maps stay off, as for
`CarrotRustFly_1.params`). The R harness was not run.

## Decisions (2026-12-07)

The sections above and the open questions below describe the first proposal. Decisions taken:

1. Event 94 "Near-completion": deleted (option a).
2. `OverwinteringEggDD`: 125 → **143** (mean of the hatch distribution), in the same migration; `OWeggDD` 143 in
   the export. The fraction of event 91 is unchanged; the engine now exposes 125 and 143 DD for events 91 and 92.
3. Two events added, dated for every generation: "Adults (end of nymphal development)" (Larvae, 126.1 DD; the
   fundatrices in generation 0) and "First larviposition" (Adult, 15 DD = `AdultPreOvipositionDD`). Identifiers are
   assigned by the database.

Dates on the synthetic weather after the migration (point / cohort simulation): onset of hatch 03-30 / 03-30; median
of hatch 04-04 / 04-03; adults G0 04-21, first larviposition G0 04-23; then adults G1 06-05 / 06-04, G2 07-07,
G3 08-04, G4 09-07, G5 10-30.

R parity (export with `PEMnumgens` 4 and placeholder `eggEventDD` / `pupaeEventDD` 0, since the stage order has no
egg or pupae stage): the dates of the two new events are identical to ddrp_v3 for the 7 cohorts, generations 0 to 4,
in `singleSine` and `triangle`; `average` differs through D1. The R output has no date for the overwintering-stage
event of this model, so the hatch event is not compared.

Known limit, documented in `Docs/ModelAnalyses/Dysaphis plantaginea - Event recalibration 2026-12-07.xlsx` together with
the literature check: generations 1 and later follow the DDRP convention (a generation lasts the nymphal plus the
whole adult duration, about 555 DD), whereas viviparous generations overlap and follow each other much faster.

## Stage labels (2026-12-07)

Migration `20261207153000_SetDysaphisStageLabels` gives the three stages the names used for aphids (display only,
the stage keys and every parameter are unchanged; same mechanism as Halyomorpha halys):

| Stage key | Duration | French label | English label | Holds |
| --- | --- | --- | --- | --- |
| `OverwinteringEgg` | 143 DD | Œufs d'hiver | Overwintering eggs | Sexual eggs laid in autumn on apple |
| `Larvae` | 126.1 DD | Larves | Nymphs | The four nymphal instars (French aphid literature: "larves") |
| `Adult` | 429.4 DD | Femelles vivipares | Viviparous females | Parthenogenetic females: fundatrices in generation 0, wingless or winged virginoparae afterwards |

A label applies to every generation, so the morphs (fundatrix, fundatrigenia, winged migrant to plantain) are told
apart by the generation number only. The autumn sexual morphs (gynoparae, males, oviparae) are not modelled.

## Open questions (first proposal)

1. **Event 94 "Near-completion" (160 DD, about 92 % of hatch).** Options:
   - (a) *implemented*: delete it. The end of hatch remains visible in the cohort trajectories (last cohort hatches at
     164.8 DD) and in the stage abundances;
   - (b) store it as `Larvae`, 17 DD (160 − 143): right date for generation 0 (2023-04-06), but the same label is then
     dated for every viviparous generation, where it is wrong;
   - (c) keep the row untouched until the engine can date quantiles of the emergence distribution (for instance an
     overwintering event flagged "population quantile", dated on the cohort whose cumulative weight reaches the
     quantile); until then it stays in `PestEventConfigurationIssues`. If (c) is preferred, remove the `DELETE` block
     and its `Down` counterpart from the migration.

   The same engine extension would also give the exact meaning of "7 %" to event 91 (see question 3).
2. **`OverwinteringEggDD` = 125 versus distribution mean 143.** The cohort durations come from the distribution, so the
   dates are correct, but the nominal stage duration is 125 DD (it is the *onset* value). Consequences: the event
   output `DdrpEventDate.DegreeDays` shows 109.27 and 125 DD (fraction × 125) instead of 125 and 143, and a
   single-trajectory run (no cohorts), which uses the nominal duration, would hatch at 125 DD and date the onset at
   109 DD (inferred from the code, not measured). Option: set
   `OverwinteringEggDD` = 143 (and `OWeggDD` in the export) in a parameter migration; the fraction of event 91 would be
   unchanged. Not done here (model parameter).
3. **Percentages in the labels.** "7%" and "50%" are population quantiles; the R rule dates a fraction of each cohort's
   duration and averages the cohort dates. For the median this is equivalent. For the onset the result is "the mean
   cohort has reached 125 DD", which gives the same date as before but is not literally "7 % of the eggs have hatched"
   (the first cohort, 4.7 % of the population, hatches at 120.5 DD).
4. **`EggDD` = 133.2 is unused.** The stage Egg is not in the stage order. 133.2 DD is the Graf 2006 regression for egg
   development, whereas the hatch distribution uses 143 DD (Graf 1985). No effect on the events; kept as is.
5. **No event after hatch.** The model has no larvae or adult event (for instance fundatrix adults at the end of the
   larval stage, 126.1 DD, or the first larviposition at `AdultPreOvipositionDD` = 15 DD), so nothing is dated for
   generations 1 and later and the R Pest Event Maps stay off. Adding such events needs a decision on what is useful to
   growers (the migration to plantain is gated by photoperiod and crowding in the analysis, not by degree-days).
6. **`PemNumGens`** is NULL in the database; not exported.

## Validation

`dotnet test --project DDRP.UnitTests/DDRP.UnitTests.csproj --treenode-filter "/*/*/DysaphisEventCalibrationTests/*"`:
4 tests passed — no `PestEventConfigurationIssues`; both events are fractions of the overwintering stage; each is dated
once, for generation 0, onset before median (2023-03-30, 2023-04-03); the mean cohort reaches them as an overwintering
egg on the first days with 125 and 143 DD since 1 January.
