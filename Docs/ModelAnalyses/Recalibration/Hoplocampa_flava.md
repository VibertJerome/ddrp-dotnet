# Hoplocampa flava (plum sawfly) — recalibration of the spring emergence and of the pest events

- DDRP configuration **29** (`ddrp.DDRPConfiguration`), engine configuration 65, public PMFL model 35.
- Analysis: `Docs/ModelAnalyses/Hoplocampa flava - Model analyses.xlsx` (a literature summary, no data table).
- Migrations: `DDRP.EF/Migrations/20261203121000_RecalibrateHoplocampaPestEvents.cs` and
  `20261207160000_SetHoplocampaStageLabels.cs` (not applied).
- Tests: `DDRP.UnitTests/Engine/Species/HoplocampaEventCalibrationTests.cs`.
- R export: `BackwardCompatibility/SppParams/PlumSawfly.params`.

All degree-days (DD) are above 4 °C. Unless stated otherwise they are accumulated from 1 January on the air temperature
at 2 m, the frame of the model.

## Decisions (2026-12-07)

The spring emergence is refitted on Nježić (2017, doctoral dissertation, University of Banja Luka, chapter 5; the PDF
is filed as "Luka - 2017"), the only source in the frame of the model, and the pest events are converted to the
R ddrp_v3 rule (DD since the start of the stage of the event, fraction of the stage for the overwintering events).

| Parameter | Before | After | Source |
| --- | --- | --- | --- |
| `OverwinteringLarvaeDD` | 0 | **200** | first adults at 200 DD (Nježić 2017) |
| `EmergenceDistributionMean` | 95 | **200** | same |
| `EmergenceDistributionVar` | 169 | **196** | standard deviation 14 DD between years |
| Emergence bounds | 70–120 | **170–230** | mean ± 2 standard deviations, rounded |
| `PupaeDD` | 82 | **0** | the overwintering stage carries the whole post-diapause development |
| `ObligateDiapause` | NULL | **1** | univoltine species |
| Shape lognormal, LDT / UDT 4 / 30 °C, SingleSine, adult 110 (pre-oviposition 20, peak 50), egg 80, larvae 390, `PemNumGens` 1 | | unchanged | |

| Id | Event | Before | After |
| --- | --- | --- | --- |
| 147 | First adult emergence | Pupae, 95 | **OverwinteringLarvae, fraction 1** (200 DD) |
| 146 | Trap placement | Pupae, 60 | **OverwinteringLarvae, fraction 0.86** (172 DD) |
| 145 | Overwintering start | OverwinteringLarvae, 0 | **deleted** |
| 148 | Start oviposition | Adult, 20 | unchanged |
| 149 | Peak oviposition | Adult, 50 | unchanged |
| 150 | Larval fruit exit | Larvae, 390 | unchanged |

## Why the emergence changes

### The emergence was counted twice

With an overwintering stage of 0 DD, an emergence distribution of mean 95 DD and a pupal stage of 82 DD, the two
simulation paths described different models: the single trajectory became adult at 82 cumulative DD (13 March on the
synthetic weather), the cohorts at 70–120 + 82 = 152–202 DD (6 April).

### The 86–95 DD belong to another frame

Tamošiūnas et al. (2014; plum orchard, central Lithuania, 2010–2012, white sticky traps) accumulate the **soil
temperature at 10 cm** from **the day the soil reaches 4 °C** (close to 1 April there):

| Year | First catch | DD at first catch | 25 % of the flight | 50 % | 75 % |
| --- | --- | --- | --- | --- | --- |
| 2010 | 3 May | 115 | 15 May | 17 May | 19 May |
| 2011 | 27 April | 75 | 29 April | 6 May | 13 May |
| 2012 | 27 April | 67 | 29 April | 1 May | 4 May |
| Mean ± SD | | 86 ± 26 (84 ± 26 from 1 April) | | | |

The 95 ± 28 DD of the workbook is the two-year value of Tamošiūnas et al. (2013). The 60 DD for trap placement is
called "provisionary" by the authors and has no derivation. Applied to air temperature from 1 January in a southern
climate, these sums are reached three to four weeks too early.

### Nježić (2017): the frame of the model

Plum orchard at Banja Luka (Bosnia and Herzegovina, latitude 44.8° N), 2012–2016, five white sticky traps checked
daily, weather station 4.5 km away. First catch between 12 March and 12 April (mean 28 March). *H. flava* and
*H. minuta* are counted together.

| Temperature | Start of accumulation | DD at first catch, LDT 4 °C | LDT 4.5 °C |
| --- | --- | --- | --- |
| Air at 2 m | 1 January | **200 ± 14** | 177 ± 15 |
| Air at 2 m | 15 January | 181 ± 8 | 161 ± 11 |
| Air at 2 m | 1 February | 152 ± 21 | 138 ± 24 |
| Soil at 5 cm | 1 January | 169 ± 10 | 145 ± 10 |
| Soil at 5 cm | 15 January | 163 ± 12 | 132 ± 13 |
| Soil at 5 cm | 1 February | 151 ± 23 | 134 ± 21 |

Yearly deviations from the mean for the air temperature from 1 January (Table 5.2): 0, −11, +20, −16 and +7 DD
(184 to 220 DD), i.e. 0 to 8 days. The diapause is already broken on 1 January in these conditions, which supports the
start of the accumulation on that date.

The model therefore takes 200 DD (standard deviation 14) as the duration of the overwintering stage and as the mean of
its emergence distribution. The cohorts represent the uncertainty on the first emergence, not the flight curve.

## Events

- **OverwinteringLarvae, fraction 1 — "First adult emergence".** End of the overwintering stage of the cohort.
- **OverwinteringLarvae, fraction 0.86 — "Trap placement".** 172 DD: the mean emergence minus two standard deviations.
  It is the rule proposed by Nježić for interventions that must precede the first adults (165 DD from 15 January in
  the thesis, for nematode applications).
- **"Overwintering start": deleted.** Fraction 0 is always dated on the first day of the simulation, whereas the
  diapause starts the previous summer, when the larvae leave the fruit (event 150).
- **Adult, 20 and 50 DD — "Start oviposition", "Peak oviposition".** Unchanged. The peak falls 6 days after the
  emergence on the synthetic weather; in Lithuania half of the flight was reached 4 to 14 days after the first catch.
- **Larvae, 390 DD — "Larval fruit exit".** Unchanged; dated for the larvae of the year (generation 1). With the
  obligate diapause the cycle stops there.

## Stage labels

The stage keys are unchanged; two display labels are set (`StageOrder.StageLabelFr` / `StageLabelEn`) because the
default names no longer describe the content of the stages:

| Stage key | Default label | Label |
| --- | --- | --- |
| `OverwinteringLarvae` (200 DD) | Larve hivernante / Overwintering larvae | **Larve hivernante et nymphose** / **Overwintering larva and pupation** |
| `Pupae` (0 DD, one day) | Nymphe / Pupae | **Émergence des adultes** / **Adult emergence** |
| `Adult`, `Egg`, `Larvae` | Adulte, Œuf, Larve / Adult, Egg, Larvae | unchanged |

## Dates on the synthetic weather

Weather: `DDRP.UnitTests/Reference/RParity/weather.csv` (2023, 3 324 DD above 4 °C), latitude 44. "Before" = the rows
converted to the ddrp_v3 rule without any parameter change (first adult emergence at the end of the 82 DD pupal
stage).

| Event | Before, single trajectory | Before, cohorts | After (both paths) |
| --- | --- | --- | --- |
| Trap placement | 2023-03-08 | 2023-04-01 | 2023-04-05 |
| First adult emergence | 2023-03-13 | 2023-04-06 | 2023-04-09 |
| Start oviposition | 2023-03-22 | 2023-04-09 | 2023-04-12 |
| Peak oviposition | 2023-03-27 | 2023-04-13 | 2023-04-15 |
| Larval fruit exit | 2023-05-21 | 2023-05-28 | 2023-05-29 |
| Later generations | four more cycles, June to September | same | none |

## Soil temperature: values kept for a later switch

A soil temperature model at 5 cm (then 10 cm) derived from the air temperature is planned. The post-diapause
development takes place in the soil, and the soil sum is slightly less variable than the air sum from 1 January:

- 5 cm, from 1 January: **169 ± 10 DD** (Nježić 2017);
- 10 cm, from 1 January: yearly deviations only (Table 5.1: +10, +2, +8, −5, −15 DD), the mean is not printed;
- 10 cm, from the day the soil reaches 4 °C: 86 ± 26 DD (Tamošiūnas et al. 2014, Lithuania).

Neither source states whether the soil degree-days use daily means or a sine curve. The former comment of the
configuration assumed a soil-to-air factor of 1.1; the thesis gives 200 / 169 = 1.18 from 1 January.

## Known limits

- **Two species together** in the reference data; in Lithuania their first catches differ by 0 to 3 days.
- **One site, five years**; no French observation.
- **Start on 15 January** would halve the variance (SD 8 instead of 14 DD), but the engine accumulates from the first
  weather day supplied.
- **Egg (80 DD), larval (390 DD) and adult (110 DD) stages** have no source for this species. 390 DD is close to the
  thermal constant published for the apple sawfly larva (389 DD above 7.6 °C), which would not be converted to 4 °C;
  not confirmed.
- **Prolonged diapause** (two or three years for part of the population) is not modelled.
- **R parity.** ddrp_v3 takes one event per stage: "Trap placement" and "Peak oviposition" exist only in DDRP. See
  `BackwardCompatibility/RParity/PARITY_REPORT.md`.

## References

- Nježić B. 2017. Control of plum sawflies (*Hoplocampa flava* L. and *Hoplocampa minuta* Christ) with
  entomopathogenic nematodes. Doctoral dissertation, University of Banja Luka, Faculty of Agriculture. Chapter 5.
- Tamošiūnas R., Valiuškaitė A., Survilienė E., Rasiukevičiūtė N. 2014. Zemdirbyste-Agriculture 101(1): 91–100.
- Tamošiūnas R., Duchovskienė L., Valiuškaitė A. 2013. Proc. Latvian Acad. Sci. B 67(2): 130–135 (abstract only).
