// Quantitative parity report: C# DDRP engine versus R ddrp_v3 golden outputs.
// Usage (from the repository root):
//   dotnet run --project BackwardCompatibility/RParity/report -- [referenceRoot] [outputDir]
// Writes summary.csv, cohorts.csv and transitions.csv, and prints Markdown tables used in PARITY_REPORT.md.
// With --db: compares the CTIFL database configurations with the original ddrp_v3 files (see DbComparison.cs).

using System.Globalization;
using System.Text;
using DDRP.Engine.Cohorts;
using DDRP.Engine.DegreeDays;
using DDRP.Engine.Maps;
using DDRP.Engine.Simulation;
using DDRP.Engine.Species;
using DDRP.UnitTests.Support;
using static DDRP.UnitTests.Support.RParityData;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

if (args is ["--db", ..])
{
    DbComparison.Run(args[1..]);
    return;
}

var root = Path.GetFullPath(args.Length > 0 ? args[0] : "DDRP.UnitTests/Reference/RParity");
var outDir = Path.GetFullPath(args.Length > 1 ? args[1] : "BackwardCompatibility/RParity/report/results");
Directory.CreateDirectory(outDir);
const double Exact = 1e-9;

var summary = new List<CaseResult>();
var cohortRows = new StringBuilder("species,calctype,cohort,r_ow_dd,cs_ow_dd,abs_diff_dd,r_weight,cs_weight,abs_diff_weight\n");
var transitionRows = new StringBuilder("species,calctype,cohort,index,r_date,cs_date,r_stage,r_gen,cs_stage,cs_gen,shift_days\n");
var weather = ReadCsv(Path.Combine(root, "weather.csv"));

foreach (var (species, calc) in Cases(root))
{
    var parameters = LoadParameters(root, species, calc);
    var dir = Path.Combine(root, species, calc);
    var res = new CaseResult { Species = species, Calc = calc, Stages = string.Join("-", parameters.StageOrder) };

    // 1. Daily degree-days (larval thresholds; all stage thresholds are equal in these files).
    var ddRows = ReadCsv(Path.Combine(dir, "degree_days.csv"));
    var cumDiff = new double[ddRows.Count];
    double cum = 0;
    for (var d = 0; d < ddRows.Count; d++)
    {
        var row = ddRows[d];
        var (tmin, tmax, ldt, udt) = (Num(row, "tmin"), Num(row, "tmax"), Num(row, "ldt"), Num(row, "udt"));
        var r = Num(row, calc);
        var cs = DegreeDayExtension.ComputeDegreeDays(tmax, tmin, ldt, udt, parameters.CalcType);
        var diff = Math.Abs(cs - r);
        res.DdDays++;
        res.DdMaxAbs = Math.Max(res.DdMaxAbs, diff);
        var category = parameters.CalcType switch
        {
            DegreeDayMethod.Average when tmax > udt && tmin <= udt => "D1",
            DegreeDayMethod.Triangle when tmax == tmin => "D2",
            _ => null
        };
        if (diff <= Exact) res.DdExact++;
        else if (category == "D1") { res.DdD1++; res.DdD1MaxAbs = Math.Max(res.DdD1MaxAbs, diff); }
        else if (category == "D2") { res.DdD2++; res.DdD2MaxAbs = Math.Max(res.DdD2MaxAbs, diff); }
        else res.DdUnexplained++;
        if (category is null || diff <= Exact)
            res.DdMaxAbsOutsideRegistered = Math.Max(res.DdMaxAbsOutsideRegistered, diff);

        // Counterfactual: the upstream R formula, transcribed verbatim, reproduces R on every day.
        var rTranscribed = parameters.CalcType switch
        {
            DegreeDayMethod.Average => UpstreamR.AvgDD(tmax, tmin, ldt, udt),
            DegreeDayMethod.Triangle => UpstreamR.TriDD(tmax, tmin, ldt, udt),
            _ => double.NaN
        };
        if (!double.IsNaN(rTranscribed))
            res.DdTranscribedMaxAbs = Math.Max(res.DdTranscribedMaxAbs ?? 0, Math.Abs(rTranscribed - r));

        cum += cs - r;
        cumDiff[d] = cum;
    }

    // 2. Cohort generation (C# CohortDistribution versus R CohortDistrib, 7 cohorts, perc 0.99).
    var (means, weights, _, stageDD) = DDRPExtension.ComputeCohortDegreeDayParameters(
        parameters.XDist1, parameters.XDist2, parameters.DistroMean, parameters.DistroVar,
        parameters.DistroShape, 1.5, CohortCount, CohortPercentage, parameters);
    var rCohorts = ReadCsv(Path.Combine(dir, "cohorts.csv"));
    for (var c = 0; c < rCohorts.Count; c++)
    {
        var (rm, rw) = (Num(rCohorts[c], "ow_dd"), Num(rCohorts[c], "weight"));
        res.CohortMeanMaxAbs = Math.Max(res.CohortMeanMaxAbs, Math.Abs(means[c] - rm));
        res.CohortWeightMaxAbs = Math.Max(res.CohortWeightMaxAbs, Math.Abs(weights[c] - rw));
        res.RWeightSum += rw;
        cohortRows.Append(CultureInfo.InvariantCulture,
            $"{species},{calc},{c + 1},{rm:R},{means[c]:R},{Math.Abs(means[c] - rm):R},{rw:R},{weights[c]:R},{Math.Abs(weights[c] - rw):R}\n");
    }
    res.CsWeightSum = weights.Sum();

    // 3. Daily loop on one cell, fed with the R emergence DD of each cohort.
    var model = new DDRPModel([parameters], CohortCount, CohortPercentage, CultureInfo.InvariantCulture);
    var location = new GeoHashService().Encode(44.0, 4.9, 5).ToString()!;
    model.AddLocation(location);
    foreach (var day in weather)
        model.AddClimateData(location, DateOnly.ParseExact(day["date"], "yyyy-MM-dd", CultureInfo.InvariantCulture),
            Num(day, "tmax"), Num(day, "tmin"));
    var rDaily = ReadCsv(Path.Combine(dir, "cohort_daily.csv"));
    var rCell = ReadCsv(Path.Combine(dir, "cell_daily.csv"));
    var adultIndex = parameters.StageOrder.IndexOf(Stages.Adult) + 1;
    var isOwAdult = parameters.OverwinteringStage == Stages.OverwinteringAdult;

    for (var c = 0; c < rCohorts.Count; c++)
    {
        var cohortStageDD = stageDD.ToArray();
        cohortStageDD[0] = Num(rCohorts[c], "ow_dd");
        model.RunModelForCohort(c, cohortStageDD);
        var cs = model.GetLocationResults(location, c).DailyResults;
        var r = rDaily.Where(row => row["cohort"] == (c + 1).ToString(CultureInfo.InvariantCulture)).ToList();

        var firstDivergence = -1;
        var prevStage = 1;
        var rRuleGen = 0;
        for (var d = 0; d < r.Count; d++)
        {
            var (rs, rg) = ((int)Num(r[d], "lifestage"), (int)Num(r[d], "numgen"));
            res.CohortDays++;
            if (cs[d].LifeStage == rs) res.StageAgree++;
            if (cs[d].NumGen == rg) res.GenAgree++;
            if ((cs[d].LifeStage != rs || cs[d].NumGen != rg) && firstDivergence < 0)
                firstDivergence = d;

            // Counterfactual D4: apply the upstream R generation rule (Lifestage2: OW stage 1 -> 5) to the C# stage sequence.
            if (cs[d].LifeStage != prevStage)
            {
                var stageBefore = prevStage;
                if (isOwAdult) rRuleGen += (stageBefore == 1 ? 5 : stageBefore) == 5 ? 1 : 0;
                else rRuleGen += stageBefore == adultIndex ? 1 : 0;
                prevStage = cs[d].LifeStage;
            }
            if (rRuleGen != rg) res.RRuleGenMismatch++;
        }

        if (firstDivergence >= 0)
        {
            res.DivergentCohorts++;
            // Same stage but different generation: only the generation-counting rule can explain it (D4).
            var sameStage = cs[firstDivergence].LifeStage == (int)Num(r[firstDivergence], "lifestage");
            var reason = isOwAdult && adultIndex != 5 && sameStage ? "D4"
                : Math.Abs(cumDiff[firstDivergence]) > Exact
                    ? (parameters.CalcType == DegreeDayMethod.Average ? "D1" : parameters.CalcType == DegreeDayMethod.Triangle ? "D2" : "unexplained")
                    : "unexplained";
            res.CohortReasons.Add(reason);
        }

        // Stage-entry dates: k-th change of (stage, generation) in R versus C#.
        var rT = Transitions(r.Select(x => ((int)Num(x, "lifestage"), (int)Num(x, "numgen"), x["date"])).ToList());
        var cT = Transitions(cs.Select(x => (x.LifeStage, x.NumGen, x.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))).ToList());
        // Compare stage-entry dates on the stage sequence only (generation labels differ under D4).
        var rS = Transitions(r.Select(x => ((int)Num(x, "lifestage"), 0, x["date"])).ToList());
        var cS = Transitions(cs.Select(x => (x.LifeStage, 0, x.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))).ToList());
        res.TransitionsR += rS.Count;
        res.TransitionsCs += cS.Count;
        for (var k = 0; k < Math.Min(rS.Count, cS.Count); k++)
        {
            var shift = DateOnly.Parse(cS[k].Date, CultureInfo.InvariantCulture).DayNumber - DateOnly.Parse(rS[k].Date, CultureInfo.InvariantCulture).DayNumber;
            if (rS[k].Stage != cS[k].Stage) res.TransitionStageOrderMismatch++;
            if (shift != 0) res.TransitionsShifted++;
            res.TransitionMaxShift = Math.Max(res.TransitionMaxShift, Math.Abs(shift));
            transitionRows.Append(CultureInfo.InvariantCulture,
                $"{species},{calc},{c + 1},{k + 1},{rS[k].Date},{cS[k].Date},{rS[k].Stage},{(k < rT.Count ? rT[k].Gen : -1)},{cS[k].Stage},{(k < cT.Count ? cT[k].Gen : -1)},{shift}\n");
        }

        if (c != 0) continue;
        // Cell-level cumulative outputs (identical for every cohort in R; compared on cohort 1).
        double cold = 0, heat = 0;
        for (var d = 0; d < rCell.Count; d++)
        {
            cold += cs[d].ColdStress;
            heat += cs[d].HeatStress;
            var rTotal = Num(rCell[d], "ddtotal");
            res.DdTotalMaxAbs = Math.Max(res.DdTotalMaxAbs, Math.Abs(cs[d].DdTotal - rTotal));
            // The whole DDtotal difference is the cumulated daily formula difference.
            res.DdTotalResidualMaxAbs = Math.Max(res.DdTotalResidualMaxAbs, Math.Abs(cs[d].DdTotal - rTotal - cumDiff[d]));
            res.ColdMaxAbs = Math.Max(res.ColdMaxAbs, Math.Abs(cold - Num(rCell[d], "cold_units")));
            res.HeatMaxAbs = Math.Max(res.HeatMaxAbs, Math.Abs(heat - Num(rCell[d], "heat_units")));
        }
        res.DdTotalFinalR = Num(rCell[^1], "ddtotal");
    }

    // The D4 counterfactual is only meaningful when the stage sequences are identical.
    if (res.StageAgree != res.CohortDays) res.RRuleGenMismatch = -1;
    summary.Add(res);
}

// ---- Outputs ----
var enc = new UTF8Encoding(false);
var csv = new StringBuilder(CaseResult.CsvHeader + "\n");
foreach (var r in summary) csv.Append(r.ToCsv()).Append('\n');
File.WriteAllText(Path.Combine(outDir, "summary.csv"), csv.ToString(), enc);
File.WriteAllText(Path.Combine(outDir, "cohorts.csv"), cohortRows.ToString(), enc);
File.WriteAllText(Path.Combine(outDir, "transitions.csv"), transitionRows.ToString(), enc);

static string E(double v) => v == 0 ? "0" : v.ToString("0.0E+0", CultureInfo.InvariantCulture);
Console.WriteLine("### Degree-days\n");
Console.WriteLine("| Species | Method | Days | Identical (≤1e-9) | D1 days (max Δ) | D2 days (max Δ) | Unexplained | Max Δ outside D1/D2 | Upstream formula transcribed: max Δ |");
Console.WriteLine("| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
foreach (var r in summary)
    Console.WriteLine($"| {r.Species} | {r.Calc} | {r.DdDays} | {r.DdExact} | {r.DdD1} ({E(r.DdD1MaxAbs)}) | {r.DdD2} ({E(r.DdD2MaxAbs)}) | {r.DdUnexplained} | {E(r.DdMaxAbsOutsideRegistered)} | {(r.DdTranscribedMaxAbs is { } t ? E(t) : "n/a")} |");
Console.WriteLine("\n### Cohorts and cell outputs\n");
Console.WriteLine("| Species | Method | Max Δ emergence DD | Max Δ weight | Σ weights R / C# | Max Δ DDtotal | DDtotal residual after formula Δ | Max Δ cold units | Max Δ heat units | Final DDtotal (R) |");
Console.WriteLine("| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");
foreach (var r in summary)
    Console.WriteLine($"| {r.Species} | {r.Calc} | {E(r.CohortMeanMaxAbs)} | {E(r.CohortWeightMaxAbs)} | {r.RWeightSum:F6} / {r.CsWeightSum:F6} | {E(r.DdTotalMaxAbs)} | {E(r.DdTotalResidualMaxAbs)} | {E(r.ColdMaxAbs)} | {E(r.HeatMaxAbs)} | {r.DdTotalFinalR:F2} |");
Console.WriteLine("\n### Daily loop (7 cohorts × 365 days)\n");
Console.WriteLine("| Species | Method | Stages | Stage agreement | Generation agreement | R generation rule on C# stages: mismatches | Stage entries R / C# | Entries shifted | Max shift (days) | Divergent cohorts (first-divergence cause) |");
Console.WriteLine("| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |");
foreach (var r in summary)
    Console.WriteLine($"| {r.Species} | {r.Calc} | {r.Stages} | {r.StageAgree}/{r.CohortDays} | {r.GenAgree}/{r.CohortDays} | {(r.RRuleGenMismatch < 0 ? "n/a (stages differ, D1/D2)" : r.RRuleGenMismatch.ToString(CultureInfo.InvariantCulture))} | {r.TransitionsR} / {r.TransitionsCs} | {r.TransitionsShifted} | {r.TransitionMaxShift} | {(r.DivergentCohorts == 0 ? "0" : $"{r.DivergentCohorts} ({string.Join(", ", r.CohortReasons.GroupBy(x => x).Select(g => $"{g.Key}×{g.Count()}"))})")} |");
Console.WriteLine($"\nWritten: {outDir}");

static List<(int Stage, int Gen, string Date)> Transitions(List<(int Stage, int Gen, string Date)> days)
{
    var list = new List<(int, int, string)>();
    for (var d = 1; d < days.Count; d++)
        if (days[d].Stage != days[d - 1].Stage || days[d].Gen != days[d - 1].Gen)
            list.Add(days[d]);
    return list;
}

/// <summary>Verbatim transcriptions of the upstream R degree-day functions (DDRP_v3_funcs.R, commit 0e0a8d1).</summary>
static class UpstreamR
{
    // Cond(condition, a, b) = condition * a + (!condition) * b, evaluated on scalars.
    private static double Cond(bool condition, double a, double b) => condition ? a : b;

    /// <summary>AvgDD, DDRP_v3_funcs.R lines 1036-1041.</summary>
    public static double AvgDD(double tmax, double tmin, double LDT, double UDT)
        => Cond(tmax < LDT, 0, Cond(tmin > UDT, 0,
               Cond(tmax > UDT, (UDT + tmin) / 2 - LDT,
                   Cond((tmax + tmin) / 2 - LDT < 0, 0, (tmax + tmin) / 2 - LDT))));

    /// <summary>TriDD, DDRP_v3_funcs.R lines 1045-1057.</summary>
    public static double TriDD(double tmax, double tmin, double LDT, double UDT)
    {
        tmax = Cond(tmax == tmin, tmax + 0.01, tmax);
        var tmp1 = 6 * ((tmax - LDT) * (tmax - LDT)) / (tmax - tmin);
        var tmp2 = 6 * ((tmax - UDT) * (tmax - UDT)) / (tmax - tmin);
        return Cond(tmax < LDT, 0,
            Cond(tmin >= UDT, UDT - LDT,
                Cond(tmax < UDT && tmin <= LDT, tmp1 / 12,
                    Cond(tmin <= LDT && tmax >= UDT, (tmp1 - tmp2) / 12,
                        Cond(tmin > LDT && tmax >= UDT, 6 * (tmax + tmin - 2 * LDT) / 12 - tmp2 / 12,
                            Cond(tmin > LDT && tmax < UDT, 6 * (tmax + tmin - 2 * LDT) / 12, 0))))));
    }
}

sealed class CaseResult
{
    public string Species = "", Calc = "", Stages = "";
    public int DdDays, DdExact, DdD1, DdD2, DdUnexplained;
    public double DdMaxAbs, DdMaxAbsOutsideRegistered, DdD1MaxAbs, DdD2MaxAbs;
    public double? DdTranscribedMaxAbs;
    public double CohortMeanMaxAbs, CohortWeightMaxAbs, RWeightSum, CsWeightSum;
    public int CohortDays, StageAgree, GenAgree, RRuleGenMismatch, DivergentCohorts;
    public List<string> CohortReasons = [];
    public int TransitionsR, TransitionsCs, TransitionsShifted, TransitionMaxShift, TransitionStageOrderMismatch;
    public double DdTotalMaxAbs, DdTotalResidualMaxAbs, ColdMaxAbs, HeatMaxAbs, DdTotalFinalR;

    public const string CsvHeader = "species,calctype,stages,dd_days,dd_identical,dd_d1_days,dd_d1_max_abs,dd_d2_days,dd_d2_max_abs,dd_unexplained,dd_max_abs_outside_registered,dd_upstream_transcribed_max_abs,"
        + "cohort_dd_max_abs,cohort_weight_max_abs,r_weight_sum,cs_weight_sum,cohort_days,stage_agree,gen_agree,r_rule_gen_mismatch,divergent_cohorts,first_divergence_causes,"
        + "stage_entries_r,stage_entries_cs,stage_entries_shifted,stage_entry_max_shift_days,stage_order_mismatch,ddtotal_max_abs,ddtotal_residual_max_abs,cold_units_max_abs,heat_units_max_abs,ddtotal_final_r";

    public string ToCsv() => string.Join(",", Species, Calc, Stages, DdDays, DdExact, DdD1, R(DdD1MaxAbs), DdD2, R(DdD2MaxAbs), DdUnexplained,
        R(DdMaxAbsOutsideRegistered), DdTranscribedMaxAbs is { } t ? R(t) : "", R(CohortMeanMaxAbs), R(CohortWeightMaxAbs), R(RWeightSum), R(CsWeightSum),
        CohortDays, StageAgree, GenAgree, RRuleGenMismatch, DivergentCohorts, string.Join(";", CohortReasons),
        TransitionsR, TransitionsCs, TransitionsShifted, TransitionMaxShift, TransitionStageOrderMismatch,
        R(DdTotalMaxAbs), R(DdTotalResidualMaxAbs), R(ColdMaxAbs), R(HeatMaxAbs), R(DdTotalFinalR));

    private static string R(double v) => v.ToString("R", CultureInfo.InvariantCulture);
}
