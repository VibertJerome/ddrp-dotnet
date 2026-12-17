# Aphis spiraecola — recalibration of the model and of its pest events

- Public PMFL model 31, engine configuration 60, DDRP configuration **20** (version 0.5.0-alpha).
- Analysis: `Docs/ModelAnalyses/Aphis spiraecola - Model analyses.xlsx` / `.pdf`; articles in the Zotero library (not versioned: publisher copyright).
- Migrations: `DDRP.EF/Migrations/20261203111000_RecalibrateAphisSpiraecolaPestEvents.cs` and
  `20261207162000_SetAphisSpiraecolaStageLabels.cs` (not applied).
- Tests: `DDRP.UnitTests/Engine/Species/AphisSpiraecolaEventCalibrationTests.cs`.
- R export: `BackwardCompatibility/SppParams/GreenCitrusAphid.params`.

All degree-days (DD) are above 7.2 °C.

## Decisions (2026-12-07)

The pest events are converted to the R ddrp_v3 rule (DD since the start of the stage of the event, fraction of the
stage for the overwintering event), and the stage durations are refitted on the raw tables of the analysis workbook,
checked against the articles.

| Parameter | Before | After | Source |
| --- | --- | --- | --- |
| `OverwinteringAdultDD` | 107.5 | 107.5 | unchanged (Satar and Uygun 2008, Washington navel) |
| `LarvaeDD` | 125 | **107.5** | Satar and Uygun 2008; Komazaki 1982 on the linear range |
| `AdultDD` | 270 | **64** | mean generation time minus development, citrus tables |
| `AdultOvipositionPeakDD` | 28 | **64** | same value (R `adultDD`) |
| `EmergenceDistributionShape` | `SkewedNormal` | **`normal`** | shape read by the engine and by ddrp_v3 |
| `EmergenceDistributionVar` | 10 | **80** | standard deviation 9 DD (see below) |
| Mean 107.5, bounds 80–140, LDT/UDT 7.2/35 °C, SingleSine, start 01/01 | | unchanged | |

| Id | Event | Before | After |
| --- | --- | --- | --- |
| 95 | "Appearance the 1st overwintering adults" → **"First new adults in spring"** / "Premiers nouveaux adultes au printemps" | OverwinteringAdult, 108 | OverwinteringAdult, **fraction 1** |
| 97 | "1st generation adults" → **"New adults (end of nymphal development)"** / "Nouveaux adultes (fin du développement nymphal)" | Adult, 244 | **Larvae, 107.5** |
| 96 | "First immatures " → **"First larviposition"** / "Premières larvipositions" | Larvae, 136 | **Adult, 8** |

No event is deleted. Events 96 and 97 are dated for every generation.

## Why the stage durations change

### Larval stage: 125 → 107.5 DD

The 125 DD came from the workbook regression of the pre-reproductive period of Komazaki (1982, *Citrus unshiu*)
through 7.2 °C over the six temperatures, including 29.5 and 30.1 °C. At these temperatures development slows down
(survival at the start of larviposition falls to 0.65 and 0.37, R0 to 5.7 and 1.0), so the points are outside the
linear range and pull the slope down.

| Series (citrus) | Interval | Authors' fit | Forced to 7.2 °C |
| --- | --- | --- | --- |
| Komazaki 1982, 14.7–27.2 °C | birth → first larviposition | 7.9 °C, 101.0 DD (Table 5, linear part) | 107.4 DD |
| Satar and Uygun 2008, Washington navel, 15–25 °C | birth → adult moult | 7.2 °C, 107.5 DD | 107.9 DD |

The two independent citrus series agree within 0.5 DD. They also show that the pre-larviposition delay is negligible
(Wang and Tsai 2000: most females reproduce within 24 h of the adult moult above 15 °C). The former "two estimates of
the nymphal development" (107.5 and 125 DD) are therefore one value.

Other hosts, for sensitivity only: loquat 7.4 °C / 113.6 DD, *Pyracantha* 5.8 °C / 131.6 DD (Satar and Uygun 2008);
*Polyscias crispata* 2.3 °C / 197.8 DD (Wang and Tsai 2000). Tissot (1926, outdoor rearing, Gainesville): 13 days at a
mean of 54.8 °F and 6.7 days at 73.2 °F, i.e. 72 and 105 DD.

### Adult stage: 270 → 64 DD

270 DD was the adult longevity (Komazaki 1982), so the engine generation (larval + adult stage) lasted 395 DD, about
2.5 times the published generation time, and generations 2 and later were dated too late. The adult stage now ends at
the mean birth of the next generation: mean generation time T = ln R0 / rm minus the development time, converted to
DD above 7.2 °C at each temperature.

| Source | Host | Values per temperature (DD) | Mean |
| --- | --- | --- | --- |
| Komazaki 1982 (14.7–27.2 °C) | *Citrus unshiu* | 53.5, 64.6, 47.4, 37.8 | 50.8 |
| Satar and Uygun 2008 (15–25 °C) | Washington navel | 67.9, 72.0, 84.7, 86.0 | 77.7 |
| Wang and Tsai 2000 (15–28 °C) | *Polyscias crispata* | 49.9, 83.2, 53.4, 85.3 | 68.0 |

The mean of the eight citrus values is 64.2 DD: `AdultDD` = `AdultOvipositionPeakDD` = **64**. A generation lasts
171.5 DD. The spread (38 to 86 DD) makes this the least precise parameter of the model. Satar and Uygun's printed
"generation time T0" (cohort generation time, longer than ln R0 / rm) is not used.

### Emergence distribution: `normal`, variance 80

`SkewedNormal` is read neither by the engine (`RunSimulationWithCohorts` threw "A usable emergence distribution is
required") nor by ddrp_v3. The stored variance of 10 (standard deviation 3.2 DD) did not match the bounds 80–140.
Evidence for a standard deviation of about 9 DD: the standard errors of Satar and Uygun (n ≈ 44) give an individual
standard deviation of the nymphal development of 4.6 to 10.2 DD (mean 8.3); the per-temperature DD values of the two
citrus series spread with a standard deviation of 9.4 DD (94 to 120 DD).

## Events

- **Overwintering stage, fraction 1 — "First new adults in spring".** The comment defines the event as the first new
  adults produced by the overwintered viviparous females at ≈ 107.5 DD: the end of the overwintering stage.
- **Larvae, 107.5 DD — "New adults (end of nymphal development)".** End of the larval stage, dated for every
  generation (same pattern as *Dysaphis plantaginea*). The former label "1st generation adults" would have been shown
  for every generation.
- **Adult, 8 DD — "First larviposition".** One day at 15 °C; upper bound from Wang and Tsai (2000), who give no
  pre-reproductive table. ddrp_v3 ignores events at 0 DD, so the event cannot sit on the first day of the stage.

## Stage labels

The stage keys are unchanged; the display labels used for aphids are set (`StageOrder.StageLabelFr` /
`StageLabelEn`), as for *Dysaphis plantaginea*:

| Stage key | Default label | Label |
| --- | --- | --- |
| `OverwinteringAdult` | Adulte hivernant / Overwintering adult | **Femelles hivernantes** / **Overwintering females** |
| `Larvae` | Larve / Larvae | **Larves** / **Nymphs** |
| `Adult` | Adulte / Adult | **Femelles vivipares** / **Viviparous females** |

## Dates on the synthetic weather

Weather: `DDRP.UnitTests/Reference/RParity/weather.csv` (2023, 2 499 DD above 7.2 °C), latitude 44, nominal
trajectory. "Before" = old rule with the old rows.

| Event | Before | After |
| --- | --- | --- |
| First new adults in spring (G0) | 2023-04-14 | 2023-04-13 |
| First immatures / first larviposition | 2023-04-19 (cumulative 136 DD) | G1 2023-05-01, G2 2023-05-19, then every generation |
| New adults | 2023-05-26 as dated by the old rule (intended cumulative 244 DD: 2023-05-04) | G1 2023-04-30, G2 2023-05-18, G3 2023-06-02, then every generation |

The first nymphs of spring are born when the new adults appear (13 April); they are no longer dated by a separate
event. The year holds at least twelve generations (six before).

## Field data (not a validation)

Gómez-Marco et al. (2016, clementine, Valencia): small colonies were marked between 1 and 23 April (2011–2013); in
2013 shoot occupancy rose from about 11 April to a maximum about 2 May (read from a figure of the *Ecosistemas*
summary). The model dates the first new adults in mid-April on the synthetic weather: the order of magnitude agrees,
but the Valencia weather was not used. Their degree-days are sums of the daily mean temperature above 0 °C from the
marking of the colonies; they cannot be converted to 7.2 °C without the daily temperatures.

## Known limits

- The overwintering "stage" is the nymphal development of the first spring generation, counted from 1 January; the
  model has no host-flush condition.
- The adult stage duration is a population statistic (birth of the next generation), not a measured stage.
- Andreev, Rasheva and Kutinkova (2009, apple, Bulgaria) could not be read: the PDF stored in Zotero
  and the publisher's download link both contain another article of the same issue.
- R parity: see `BackwardCompatibility/RParity/PARITY_REPORT.md`.

## References

- Komazaki S. 1982. Appl. Entomol. Zool. 17(1): 75–81.
- Satar S., Uygun N. 2008. IOBC/wprs Bulletin 38: 216–224.
- Wang J.-J., Tsai J. H. 2000. Ann. Entomol. Soc. Am. 93(4): 874–883.
- Tissot A. N. 1926. Florida Entomologist 10(2): 26–27.
- Gómez-Marco F., Tena A., Jaques J. A., Urbaneja A. 2016. J. Pest Sci. 89: 69–79; Gómez-Marco F. 2016. Ecosistemas 25(2): 114–118.
