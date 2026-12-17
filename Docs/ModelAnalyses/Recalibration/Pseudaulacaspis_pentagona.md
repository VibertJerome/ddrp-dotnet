# Pseudaulacaspis pentagona (white peach scale) — recalibration on field data and of the pest events

- DDRP configuration **27** (`ddrp.DDRPConfiguration`), engine configuration 63, public PMFL model **40** (assigned on
  2026-12-08 by `20261208100000_SetPseudaulacaspisPublicModelId.cs`; it was `0`, the default value, which the API
  never exposes).
- Analysis: `Docs/ModelAnalyses/Pseudaulacaspis pentagona - Model analyses.xlsx`.
- Migrations: `DDRP.EF/Migrations/20261203120000_RecalibratePseudaulacaspisPestEvents.cs` and
  `20261207161000_SetPseudaulacaspisStageLabels.cs` (not applied).
- Tests: `DDRP.UnitTests/Engine/Species/PseudaulacaspisEventCalibrationTests.cs`.
- R export: `BackwardCompatibility/SppParams/WhitePeachScale.params`.

All degree-days (DD) are accumulated from 1 January on the air temperature. Unless stated otherwise they are above
10.75 °C, the threshold of the model (Zhuang et al. 2016).

## Decisions (2026-12-08)

The model is refitted on the field sums of Takeda (2004) for the overwintered females and the first hatch, and on
laboratory stage durations for the rest of the cycle; the pest events are converted to the R ddrp_v3 rule (DD since
the start of the stage of the event, fraction of the stage for the overwintering event).

| Parameter | Before | After | Source |
| --- | --- | --- | --- |
| `OverwinteringAdultDD` | 1 | **140** | 50 % of the overwintered females laying (Takeda 2004) |
| `EmergenceDistributionMean` | 117 | **140** | same |
| `EmergenceDistributionVar` | 400 | **340** | standard deviation 18 DD between females (Takeda 2004) |
| Emergence bounds | 67–167 | **90–190** | mean ± 50 DD (about 2.7 standard deviations) |
| `EggDD` | 108 | **133** | start of oviposition to 50 % hatch (Takeda 2004) |
| `LarvaeDD` | 141 | **359** | first instar 141 (Zhuang et al. 2016) + second instar 218 (Erkiliç & Uygun 1997) |
| `AdultDD` | 734 | **175** | pre-oviposition (Erkiliç & Uygun 1997) |
| Generation (egg + larvae + adult) | 983 | **667** | |
| `PemNumGens` | NULL | **3** | |
| Shape normal, LDT / UDT 10.75 / 31 °C, SingleSine, stage order OA, E, L, A | | unchanged | |

| Id | Event | Before | After |
| --- | --- | --- | --- |
| 140 | Start of oviposition | Egg, 0 (overwintering flag) | **OverwinteringAdult, fraction 1** (140 DD) |
| 141 | 50 % egg hatch / crawler emergence | Egg, 100.8 (overwintering flag) | **Egg, 133** |
| 142 | 1st instar molt to 2nd instar | Larvae, 141 | unchanged |
| 143 | "2nd instar + prepupa => Adult emergence" | Larvae, 280 (above the 141 DD stage) | **"Adult emergence", Larvae, 359** |
| 144 | "Longevity of females" | Adult, 734 | **"Start of oviposition", Adult, 175** |

The French label of event 141 is corrected ("émergence des chenilles" → "sortie des larves mobiles").

## Why the model changes

### Where the former values came from

The threshold (10.75 °C), the 100.8 DD of the egg event and the 141 DD of the first instar come from Zhuang et al.
(2016). So does the former mean of the emergence distribution: 117 DD is the abscissa of 50 % in their logistic curve
of crawler emergence (5.245 / 0.0447), counted **from the day 50 % of the females have started to lay**. It was used
as the sum from 1 January to the start of oviposition, which is another quantity.

The nominal overwintering stage lasted 1 DD, so the two simulation paths described different models: the single
trajectory started to lay on 9 March on the synthetic weather, the cohorts on 3 May.

The larval stage stopped at the molt of the first instar and the second instar was counted in the adult stage of
734 DD, whose end starts the next generation in the engine: a generation lasted 983 DD.

### Overwintered females and first hatch: Takeda (2004)

Tea fields at Kanaya (Shizuoka, Japan), 1998–2002, branches sampled every one or two days. The diapause ends around
the end of December, hence the accumulation from 1 January. OV50 = 50 % of the females have started to lay; HH50 =
50 % of the egg batches are more than half hatched.

| Temperature data | Threshold | OV50 | HH50 | OV50 to HH50 |
| --- | --- | --- | --- | --- |
| Hourly | 10.5 °C | 149.1 ± 2.0 | 287.6 ± 9.5 | 138.5 ± 10.6 |
| Hourly | 10.9 °C | 134.1 ± 2.6 | 264.6 ± 8.6 | 130.6 ± 10.1 |
| Daily mean | 10.5 °C | 119.4 ± 7.3 | 256.4 ± 13.3 | 137.0 ± 11.3 |
| **Interpolated, hourly** | **10.75 °C** | **140** | **273** | **133** |

- The hourly values are used: the single sine of the model on the daily minimum and maximum is close to an hourly
  calculation, whereas daily means lose the degree-days of the days whose mean is below the threshold.
- The yearly logistic curves of the proportion of laying females have slopes of 0.079 to 0.131 per DD (mean 0.099):
  a standard deviation of about 18 DD between females, hence the variance of 340.
- The egg stage of the model runs from the start of oviposition of a female to the half hatch of its batch
  (133 DD). It is longer than the development of one egg (100.8 DD in Zhuang et al. 2016; 124 DD above 10.9 °C from
  OV50 to HH50 in the laboratory in Takeda 2004) because it includes the laying period.
- Zhuang et al. (2016) tested the hatch curve of Takeda on kiwifruit in Sichuan (2009–2014): 50 % of crawler
  emergence predicted within 2 days in 5 years out of 6 (10 days late in the cold spring of 2010).

### Rest of the cycle: laboratory durations

| Stage | Value | Source | Other values |
| --- | --- | --- | --- |
| First instar | 141 DD | Zhuang (2012), cited by Zhuang et al. 2016, kiwifruit, 10.75 °C | 135 DD (Erkiliç & Uygun 1997, 10.5 °C forced); 184 DD above 10.8 °C (Park & Kim 1990) |
| Second instar | 218 DD | Erkiliç & Uygun 1997, females, 10.5 °C forced | 188 DD above 9.8 °C (Park & Kim 1990) |
| Both instars | 359 DD | sum | 383 DD above 10.3 °C (Park & Kim 1990) |
| Pre-oviposition | 175 DD | Erkiliç & Uygun 1997, 10.5 °C forced | |

Generation of 667 DD, checked against:

- the mean generation time of Erkiliç & Uygun (1997) at 25 °C: 47.1 days on potato and 49.5 days on peach, i.e. 670
  to 705 DD;
- the field sums of Dokuyucu et al. (2024, Ankara, abstract only): crawler emergence at 43–92, 544–690 and
  1 120–1 376 DD above 12.58 °C for the three generations, i.e. about 550 to 630 DD between two generations at that
  threshold.

## Events

- **OverwinteringAdult, fraction 1 — "Start of oviposition".** End of the overwintering stage of the cohort
  (generation 0).
- **Egg, 133 DD — "50 % egg hatch / crawler emergence".** End of the egg stage, every generation. The treatment
  window is 2 to 5 days after the peak of hatching (Tatara 1999, in Takeda 2004).
- **Larvae, 141 DD — "1st instar molt to 2nd instar".** Unchanged; end of the stage that contact insecticides reach.
- **Larvae, 359 DD — "Adult emergence".** End of the larval stage. The former value (280 DD on a 141 DD stage) could
  not be reached.
- **Adult, 175 DD — "Start of oviposition".** End of the adult stage, generations 1 and later; it replaces "Longevity
  of females" (734 DD), which was the generation turnover of the former model and not a date of use.

## Stage labels

The stage keys are unchanged; three display labels are set (`StageOrder.StageLabelFr` / `StageLabelEn`):

| Stage key | Default label | Label |
| --- | --- | --- |
| `OverwinteringAdult` | Adulte hivernant / Overwintering adult | **Femelle hivernante** / **Overwintering female** |
| `Larvae` | Larve / Larvae | **Larves (1er et 2e stades)** / **Nymphs (1st and 2nd instars)** |
| `Adult` | Adulte / Adult | **Femelle en pré-oviposition** / **Pre-ovipositing female** |
| `Egg` | Œuf / Egg | unchanged |

## Dates on the synthetic weather

Weather: `DDRP.UnitTests/Reference/RParity/weather.csv` (2023, 1 705 DD above 10.75 °C), latitude 44. "Before" = the
former parameters with the events attached to their stages (cohort path); the single trajectory was 10 to 55 days
earlier.

| Event | Generation | Before | After |
| --- | --- | --- | --- |
| Start of oviposition | 0 | 2023-05-03 | 2023-05-07 (2023-05-08 for the single trajectory) |
| 50 % egg hatch | 1 | 2023-05-19 | 2023-05-26 |
| 1st instar molt | 1 | 2023-06-05 | 2023-06-11 |
| Adult emergence | 1 | 2023-07-02 | 2023-07-01 |
| Start of oviposition | 1 | 2023-08-05 (end of the adult stage) | 2023-07-14 |
| 50 % egg hatch | 2 | 2023-08-14 | 2023-07-23 |
| 1st instar molt | 2 | 2023-08-28 | 2023-08-04 |
| Adult emergence | 2 | 2023-10-07 | 2023-08-23 |
| Start of oviposition | 2 | not reached | 2023-09-11 |
| 50 % egg hatch | 3 | not reached | 2023-10-02 |

Two complete generations and the start of a third one, in line with the "two or three generations a year" of Takeda
(2004) and Zhuang et al. (2016). Both simulation paths now give the same dates (one day apart for the start of
oviposition, which is a weighted mean of seven cohorts).

## Known limits

- **No European field data.** The spring sums come from tea in Japan and were checked on kiwifruit in China.
- **Generations 2 and 3** rely on laboratory durations (potato tubers, Turkey); no field sum in the frame of the
  model was found.
- **Thresholds.** The laboratory durations were fitted with a threshold forced at 10.5 °C and are used at 10.75 °C
  without conversion (a few DD per stage).
- **Sources not read in full.** Ball (1980) and Park & Kim (1990) are image scans (values from the workbook and from
  the abstract); Dokuyucu et al. (2024) from its abstract. Dokuyucu et al. (2023, 2025) were set aside as in the
  workbook (no temperature below 20.6 °C, inconsistent thresholds).
- **Rain** delays hatching by a few days (Takeda 2004); not modelled.
- **Workbook.** Cell `C200` (egg stage after Zhuang et al. 2016) used the slope of another table (156 DD); it is
  corrected to `=1/0.0098` (102 DD). The PDF export of the workbook was not regenerated.
- **R parity.** ddrp_v3 takes one event per stage ("Adult emergence" exists only in DDRP) and, for this stage order
  without pupae, does not count the generations after the first one (registered divergence D4). See
  `BackwardCompatibility/RParity/PARITY_REPORT.md`.
- **Public model id 40** has to be declared on the PMFL side as well.

## References

- Takeda M. 2004. Effects of temperature on oviposition in overwintering females and hatch in first-generation
  larvae of *Pseudaulacaspis pentagona*. Appl. Entomol. Zool. 39(1): 15–26.
- Zhuang Q.G., Hou T.P., Hill M.G. 2016. Predicting white peach scale phenology on kiwifruit in Sichuan. New Zealand
  Journal of Crop and Horticultural Science 44(3): 218–226.
- Erkiliç L.B., Uygun N. 1997. Development time and fecundity of the white peach scale, *Pseudaulacaspis pentagona*,
  in Turkey. Phytoparasitica 25(1): 9–16.
- Park J.D., Kim K.J. 1990. Korean Journal of Applied Entomology 29(4): 238–243 (abstract).
- Dokuyucu Ö., Özgökçe M.S., Ülgentürk S. 2024. Phytoparasitica 53: 16 (abstract).
- Ball J.C. 1980. Florida Entomologist 63: 188–194 (values from the workbook).
