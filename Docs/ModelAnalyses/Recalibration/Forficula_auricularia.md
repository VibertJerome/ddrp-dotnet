# Forficula auricularia — recalibration of the model and of its pest events

- Public PMFL model 32, engine configuration 61, DDRP configurations **22** (single-brood populations, SBP) and **23**
  (double-brood populations, DBP).
- Analysis: `Docs/ModelAnalyses/Forficula auricularia - Model analyses.xlsx`; articles in the Zotero library (not versioned: publisher copyright).
- Migrations: `DDRP.EF/Migrations/20261203112000_RecalibrateForficulaPestEvents.cs` and
  `20261207163000_SetForficulaStageLabels.cs` (not applied).
- Tests: `DDRP.UnitTests/Engine/Species/ForficulaEventCalibrationTests.cs`.
- R exports: `BackwardCompatibility/SppParams/EuropeanEarwig_1.params` (configuration 22) and
  `EuropeanEarwig_2.params` (configuration 23).

All degree-days (DD) are above 6 °C, accumulated from 1 January on the air temperature.

## Decisions (2026-12-07)

The pest events are converted to the R ddrp_v3 rule (DD since the start of the stage of the event, fraction of the
stage for the overwintering event) and the model is refitted on the field phenology of Helsen et al. (1998), the only
source expressed in the frame of the model. The two configurations receive the same values: Moerkens et al. (2011)
found no difference of development between single- and double-brood populations.

| Parameter | Before | After | Source |
| --- | --- | --- | --- |
| `OverwinteringAdultDD` | NULL | **25** | mean of the emergence distribution |
| `EggDD` | 166 | 166 | unchanged (Moerkens et al. 2011; not validated at 6 °C) |
| `LarvaeDD` | 586 | **689** | 50 % adults at 880 DD (Helsen et al. 1998) |
| `ObligateDiapause` | NULL | **1** | the adults of the year overwinter |
| `PemNumGens` | NULL | **1** | one generation per year |
| LDT 6 °C, UDT 30 / 32 °C, SingleSine, distribution 1–60 (mean 25, variance 200, normal), `AdultDD` 1000 / 1200 | | unchanged | |

| Id (22 / 23) | Event | Before | After |
| --- | --- | --- | --- |
| 102 / 107 | "overwintered adult spring activity" → **"Start of egg development"** / "Début du développement des œufs" | OverwinteringAdult, 1 DD | OverwinteringAdult, **fraction 1** |
| 98 / 103 | "egg deposition complete" → **"Egg hatch"** / "Éclosion des œufs" | Egg, 150 | Egg, **166** |
| 99 / 104 | "N4 (canopy peak)" / "N4 canopy peak (first brood)" | Larvae, 650 (cumulative) | Larvae, **426** |
| 100 / 105 | "adult emergence" | Pupae, 875 / 850 (cumulative) | Pupae, **0**; `IsOverwinterEvent` 1 → 0 on 105 |
| 101 / 106 | "first oviposition (autumn nest)" / "first oviposition (early; enables 2nd brood)" | Adult, 1075 / 950 (cumulative) | **deleted** |

## Two frames that were mixed

| Source | Frame | Values |
| --- | --- | --- |
| Helsen et al. 1998 (Kesteren, NL, 1981–1994, double-brood) | DD above 6 °C from 1 January, air temperature, sine wave; dates at which 50 % of the first brood entered the stage | 50 % N4 at **617 DD** (SE 11, 12 years, mean deviation 2.8 days, maximum 5); 50 % adults at **880 DD** (SE 14, 8 years, mean deviation 2.9 days); fourth instar 269 DD (SE 9, 7 years); highest shelter-trap catches when the nymphs enter the fourth instar, 600–750 DD |
| Moerkens et al. 2011 (Table 3) | one lower threshold per transition, soil temperature at 5 cm during the nesting phase, fastest individual (first appearance) | hatching T0 5.3 °C, 165.7 ± 14.9 DD; moult 1 7.5 °C, 101.3 ± 11.5; moult 2 8.0 °C, 87.0 ± 12.0; moult 3 8.7 °C, 90.7 ± 20.2; moult 4 8.4 °C, 141.6 ± 23.1; maximum thresholds 19.0 °C (eggs) and 23.3–23.5 °C (nymphs); 100 % mortality at 23 °C (eggs) and 28 °C (nymphs) |

The model accumulates above 6 °C from 1 January: it is Helsen's frame. The former cumulative events (650, 875) were
Helsen's sums; the former `LarvaeDD` = 586 was the sum of the five thresholds of Moerkens
(165.7 + 101.3 + 87.0 + 90.7 + 141.6 = 586.3), which counts the egg stage twice and adds degree-days computed above
5.3 to 8.7 °C for the fastest individuals. With 586 the adult stage started at 25 + 166 + 586 = 777 DD, about 100 DD
before the observed 50 % adults.

The model of Moerkens cannot be reproduced by the engine: it needs the soil temperature and an oviposition rule (soil
temperature below 5 °C after 1 October for SBP, above 6 °C after 1 January for DBP).

## Stage durations

- **Overwintering stage (mean 25 DD) + egg stage (166 DD)**: unchanged. Only their sum with the first three instars is
  observed (617 DD); the hatch at 191 DD is not validated (the nymphs stay in the nest until the second or third
  instar).
- **Larval stage, 689 DD**: 880 − 25 − 166. The fourth instar starts 426 DD into the stage (617 DD) and lasts 263 DD
  (269 ± 9 in Helsen et al.).
- **Pupal stage, 0 DD**: kept as the carrier of "adult emergence" (earwigs have no pupae). A cohort stays one day in it.
- **Adult stage**: not recalibrated and no longer left. With the obligate diapause the cycle stops at the adults of the
  year, which overwinter and oviposit in autumn (SBP) or after winter (DBP).

## Events

- **Overwintering stage, fraction 1 — "Start of egg development".** The former comment ("overwintered adults emerge
  from nests") describes an event the model cannot date: families leave the nest in May, whereas the overwintering
  stage ends at 25 DD (early March). The end of the stage is the start of the egg stage.
- **Egg, 166 DD — "Egg hatch".** "Egg deposition complete" was dated 150 DD into the 166 DD egg stage, shortly before
  hatch.
- **Larvae, 426 DD — "N4 (canopy peak)".** 50 % fourth instars at 617 DD, when catches in the trees are highest.
- **Pupae, 0 DD — "adult emergence".** End of the larval stage: 50 % adults at 880 DD.
- **Adult — "first oviposition": deleted.** Oviposition is triggered by the soil temperature (autumn for SBP, after
  winter for DBP), not by degree-days since the adult moult; the converted events (200 / 100 DD) dated it in June. The
  second clutch of DBP is laid by the overwintered females about one month after the first hatch (about 15 % of the
  females in Crumb et al. 1941), not by the adults of the year.

## Stage labels

The stage keys are unchanged; two display labels are set for both configurations (`StageOrder.StageLabelFr` /
`StageLabelEn`):

| Stage key | Default label | Label |
| --- | --- | --- |
| `Larvae` (689 DD, N1 to N4) | Larve / Larvae | **Larves** / **Nymphs** |
| `Pupae` (0 DD, one day; earwigs have no pupal stage) | Nymphe / Pupae | **Émergence des adultes** / **Adult emergence** |
| `OverwinteringAdult`, `Egg`, `Adult` | Adulte hivernant, Œuf, Adulte / Overwintering adult, Egg, Adult | unchanged |

## Dates on the synthetic weather

Weather: `DDRP.UnitTests/Reference/RParity/weather.csv` (2023, about 2 770 DD above 6 °C), latitude 44, nominal
trajectory. "Before" = old rule with the old rows (configuration 22).

| Event | Before | After |
| --- | --- | --- |
| Overwintering event | 2023-01-09 (1 DD after 1 January) | 2023-03-07 |
| Egg event | 2023-04-18 (150 DD) | 2023-04-20 (hatch) |
| N4 (canopy peak) | 2023-06-02 (650 DD cumulative) | 2023-05-30 (617 DD) |
| adult emergence | 2023-06-17 (875 DD cumulative) | 2023-06-19 (880 DD) |
| first oviposition | 2023-06-30 | deleted |

The N4 and adult dates stay close to those of the old cumulative thresholds, which already were Helsen's values; the
stage trajectory now agrees with them (adults 7 days later than with `LarvaeDD` = 586). No second generation is
produced.

## Cross-checks

- Lordan et al. 2015 (four apple orchards, Catalonia, 2010–2013, same frame): maximum of N4 in the trees at 613 DD,
  maximum of adults at 1 035 DD; first occurrences very scattered (first N3 from 3 to 433 DD), nymphs present in ground
  shelters from October to June. No date of the model of Moerkens matched the observations (0 to 29 days of
  difference with Helsen's sums).
- Reeves et al. 2025 (18 pear orchards, Kent, 2011–2021, model of Moerkens, SBP): peak of fourth instars predicted
  21 June and observed 18 June; peak of adults predicted 17 August and observed 15 August.
- Crumb et al. 1941 (Puyallup, laboratory at 15.6–21.1 °C, n = 136): instars of 12.9, 10.2, 11.2 and 16.2 days; in the
  field hatch from about 8 April, adults from late June, majority in late July.
- Perrin et al. 2025 (Avignon): no hatch at 28 and 30 °C; egg to adult in 83.0 days at 20 °C and 75.4 days at 25 °C.

## Known limits

- **Second brood of DBP not modelled.** Configuration 23 dates the first brood only. In Crumb et al. the adults of the
  second brood appear about seven weeks after those of the first.
- **Narrow spread.** The emergence distribution (1–60 DD, standard deviation 14 DD) is unchanged. The Weibull functions
  of Moerkens (Table 5) give a wider variation (standard deviation of about 50 DD for the fourth instar of SBP, 80 DD
  for DBP), but in their own degree-days, counted from the first appearance; they were not converted.
- **Mediterranean climate.** Winter activity and overlapping broods make Helsen's sums less reliable (Lordan et al.).
- **Upper threshold.** Helsen et al. used no upper threshold; 30 / 32 °C are kept although development stops near
  23–28 °C (Moerkens; Perrin).
- **`StartDate` 01/10 of configuration 23** is not used by the engine (accumulation starts with the first weather day).
- **R parity.** ddrp_v3 ignores events at 0 DD, so "adult emergence" has no R counterpart; see
  `BackwardCompatibility/RParity/PARITY_REPORT.md`.
- Goodacre (1997) is a scan without text layer and was not read; the table of Crumb et al. is rebuilt from a scrambled
  OCR layer.

## References

- Helsen H., Vaal F., Blommers L. 1998. Int. J. Pest Manage. 44(2): 75–79.
- Moerkens R., Gobin B., Peusens G., Helsen H., Hilton R., Dib H., Suckling D. M., Leirs H. 2011. Agric. For. Entomol. 13(3): 301–312.
- Lordan J., Alegre S., Moerkens R., Sarasúa M.-J., Alins G. 2015. Span. J. Agric. Res. 13(1): e10-003.
- Reeves L. A., Belien T., Senapathi D., Garratt M. P. D., Fountain M. T. 2025. J. Pest Sci., doi:10.1007/s10340-025-01874-6.
- Crumb S. E., Eide P. M., Bonn A. E. 1941. USDA Technical Bulletin 766.
- Perrin et al. 2025. Biological Control 206: 105802.
