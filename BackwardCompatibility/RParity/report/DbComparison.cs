// Comparison of the CTIFL database configurations with the original ddrp_v3 species files.
// Usage (from the repository root):
//   dotnet run --project BackwardCompatibility/RParity/report -- --db [paramsDir] [referenceRoot] [outputDir]
// Defaults: BackwardCompatibility/SppParams/ddrp_v3, DDRP.UnitTests/Reference/RParityUpstream,
// BackwardCompatibility/RParity/report/results/upstream_db.

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DDRP.EF.Model;
using DDRP.Engine.Cohorts;
using DDRP.Engine.Maps;
using DDRP.Engine.Simulation;
using DDRP.Engine.Species;
using static DDRP.UnitTests.Support.RParityData;

/// <summary>
/// Two questions, per original ddrp_v3 species that has a CTIFL database counterpart:
/// 1. Parameter fidelity: does the engine receive the same parameters from the database
///    (<see cref="DDRPModel(DdrpConfiguration, ClimateSuitabilityConfiguration?, int, double, CultureInfo?)"/>)
///    as from the upstream .params file?
/// 2. End to end: how far is the C# engine, built from the database configuration exactly as the Web API does,
///    from R ddrp_v3 run on the upstream file (7 cohorts, 99 %, own degree-day method, same weather)?
///    A counterfactual run maps AdultDD from AdultOvipositionPeakDD and enables stress units, to show which
///    differences come from those two database conventions.
/// </summary>
static class DbComparison
{
    /// <summary>Upstream file name to <c>ddrp.DDRPConfiguration.Id</c> (configurations 1-18, engines 42-59).</summary>
    public static readonly (string Code, int ConfigurationId)[] Mapping =
    [
        ("ALB", 1), ("ASRB", 2), ("CGN", 3), ("EAB", 4), ("ECW", 5), ("FCM", 6), ("FCM2", 7), ("JPSB", 8), ("LBAM", 9),
        ("OAB", 10), ("OWBW2", 11), ("PTLM", 12), ("SLF", 13), ("SLI", 14), ("SLYM", 15), ("STB", 16), ("SUNP", 17), ("TABS", 18),
    ];

    public static void Run(string[] args)
    {
        var paramsDir = Path.GetFullPath(args.Length > 0 ? args[0] : "BackwardCompatibility/SppParams/ddrp_v3");
        var root = Path.GetFullPath(args.Length > 1 ? args[1] : "DDRP.UnitTests/Reference/RParityUpstream");
        var outDir = Path.GetFullPath(args.Length > 2 ? args[2] : "BackwardCompatibility/RParity/report/results/upstream_db");
        Directory.CreateDirectory(outDir);

        var engines = JsonSerializer.Deserialize<List<EngineSnapshot>>(
            File.ReadAllText(Path.Combine(paramsDir, "ctifl_db_configurations.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } })!;
        var weather = File.Exists(Path.Combine(root, "weather.csv")) ? ReadCsv(Path.Combine(root, "weather.csv")) : null;

        var fidelity = new StringBuilder("code,configuration_id,field,upstream,database,used_by_engine\n");
        var e2e = new StringBuilder("code,configuration_id,calctype,variant,cohort_days,stage_agree,gen_agree,max_gen_r,max_gen_cs,first_divergence,entries_r,entries_cs,mean_abs_shift_days,max_abs_shift_days,ddtotal_max_abs,cold_final_r,cold_final_cs,heat_final_r,heat_final_cs\n");
        var fidelityTable = new List<string>();
        var e2eTable = new List<string>();

        foreach (var (code, id) in Mapping)
        {
            var engine = engines.Single(e => e.DdrpConfigurations.Any(c => c.Id == id));
            var config = engine.DdrpConfigurations.Single(c => c.Id == id);
            var climate = engine.ClimateSuitabilityConfigurations.FirstOrDefault();
            var calc = config.DDCalculationType;
            var upstream = LoadParameters(paramsDir, code, calc);
            var database = new DDRPModel(config, climate, CohortCount, cultureInfo: CultureInfo.InvariantCulture).SpeciesParams;

            // 1. Parameter fidelity, on the engine parameters (what the daily loop actually reads).
            var diffs = new List<string>();
            foreach (var (field, u, d, used) in Fields(upstream, database))
            {
                if (u == d) continue;
                fidelity.Append(CultureInfo.InvariantCulture, $"{code},{id},{field},{u},{d},{(used ? "yes" : "no")}\n");
                diffs.Add($"{field} {u} → {d}" + (used ? "" : " (unused)"));
            }
            fidelityTable.Add($"| {code} | {id} | {config.AdultOvipositionPeakDD?.ToString(CultureInfo.InvariantCulture) ?? "–"} | {(diffs.Count == 0 ? "identical" : string.Join("; ", diffs))} |");

            // 2. End to end against the R golden outputs of the upstream file.
            var dir = Path.Combine(root, code, calc);
            if (weather is null || !File.Exists(Path.Combine(dir, "cohort_daily.csv")))
            {
                e2eTable.Add($"| {code} | {calc} | no R output | | | | | | |");
                continue;
            }

            var counterfactual = new DDRPModel(config, climate, CohortCount, cultureInfo: CultureInfo.InvariantCulture).SpeciesParams;
            counterfactual.AdultDD = config.AdultOvipositionPeakDD ?? counterfactual.AdultDD;
            counterfactual.ExclusionsStressUnits = true;

            foreach (var (variant, parameters) in new[] { ("upstream file", upstream), ("database", database), ("database, AdultDD = AdultOvipositionPeakDD, stress on", counterfactual) })
            {
                var m = Compare(parameters, dir, weather);
                e2e.Append(CultureInfo.InvariantCulture,
                    $"{code},{id},{calc},{variant},{m.Days},{m.StageAgree},{m.GenAgree},{m.MaxGenR},{m.MaxGenCs},{m.FirstDivergence},{m.EntriesR},{m.EntriesCs},{m.MeanShift:R},{m.MaxShift},{m.DdTotalMaxAbs:R},{m.ColdR:R},{m.ColdCs:R},{m.HeatR:R},{m.HeatCs:R}\n");
                e2eTable.Add($"| {code} | {calc} | {variant} | {Pct(m.StageAgree, m.Days)} | {Pct(m.GenAgree, m.Days)} | {m.MaxGenR} / {m.MaxGenCs} | {m.FirstDivergence} | {m.EntriesR} / {m.EntriesCs} ({m.MeanShift:F1} / {m.MaxShift}) | {m.ColdR:F0} / {m.ColdCs:F0} ; {m.HeatR:F0} / {m.HeatCs:F0} |");
            }
        }

        var enc = new UTF8Encoding(false);
        File.WriteAllText(Path.Combine(outDir, "fidelity.csv"), fidelity.ToString(), enc);
        File.WriteAllText(Path.Combine(outDir, "end_to_end.csv"), e2e.ToString(), enc);

        Console.WriteLine("### Parameter fidelity (engine parameters: upstream file → database)\n");
        Console.WriteLine("| File | Config | DB AdultOvipositionPeakDD | Differences |");
        Console.WriteLine("| --- | ---: | ---: | --- |");
        fidelityTable.ForEach(Console.WriteLine);
        Console.WriteLine("\n### End to end (C# with C# cohort generation vs R ddrp_v3 on the upstream file; 7 cohorts × 365 days)\n");
        Console.WriteLine("| File | Method | C# input | Stage agreement | Generation agreement | Max generation R / C# | First divergence | Stage entries R / C# (mean / max shift, days) | Final cold R / C# ; heat R / C# |");
        Console.WriteLine("| --- | --- | --- | ---: | ---: | ---: | --- | --- | --- |");
        e2eTable.ForEach(Console.WriteLine);
        Console.WriteLine($"\nWritten: {outDir}");
    }

    private static string Pct(int n, int d) => d == 0 ? "–" : (100.0 * n / d).ToString("F1", CultureInfo.InvariantCulture) + " %";

    /// <summary>Engine parameters compared, with whether the daily loop reads them for this species.</summary>
    private static IEnumerable<(string Field, string Upstream, string Database, bool Used)> Fields(PestParameters u, PestParameters d)
    {
        static string F(double? v) => v?.ToString("R", CultureInfo.InvariantCulture) ?? "–";
        var stages = u.StageOrder;
        bool Has(string stage) => stages.Contains(stage);
        var ow = u.OverwinteringStage;
        yield return ("stgorder", string.Join("-", u.StageOrder), string.Join("-", d.StageOrder), true);
        yield return ("owstage", u.OverwinteringStage, d.OverwinteringStage, true);
        yield return ("calctype", u.CalcType.ToString(), d.CalcType.ToString(), true);
        yield return ("obligate_diapause", u.ObligateDiapause.ToString(), d.ObligateDiapause.ToString(), true);
        yield return ("eggLDT", F(u.EggLDT), F(d.EggLDT), true);
        yield return ("eggUDT", F(u.EggUDT), F(d.EggUDT), true);
        yield return ("larvaeLDT", F(u.LarvaeLDT), F(d.LarvaeLDT), true);
        yield return ("larvaeUDT", F(u.LarvaeUDT), F(d.LarvaeUDT), true);
        yield return ("pupaeLDT", F(u.PupaeLDT), F(d.PupaeLDT), Has(Stages.Pupae) || ow == Stages.OverwinteringPupae);
        yield return ("pupaeUDT", F(u.PupaeUDT), F(d.PupaeUDT), Has(Stages.Pupae) || ow == Stages.OverwinteringPupae);
        yield return ("adultLDT", F(u.AdultLDT), F(d.AdultLDT), true);
        yield return ("adultUDT", F(u.AdultUDT), F(d.AdultUDT), true);
        yield return ("eggDD", F(u.EggDD), F(d.EggDD), true);
        yield return ("larvaeDD", F(u.LarvaeDD), F(d.LarvaeDD), true);
        yield return ("pupDD", F(u.PupDD), F(d.PupDD), Has(Stages.Pupae));
        yield return ("adultDD", F(u.AdultDD), F(d.AdultDD), true);
        // With several cohorts the overwintering-stage DD is replaced by each cohort's emergence DD (DDRP_v3.R section 3).
        yield return ("OWeggDD", F(u.OWEggDD), F(d.OWEggDD), false);
        yield return ("OWlarvaeDD", F(u.OWLarvaeDD), F(d.OWLarvaeDD), false);
        yield return ("OWpupaeDD", F(u.OWPupaeDD), F(d.OWPupaeDD), false);
        yield return ("OWadultDD", F(u.OWAdultDD), F(d.OWAdultDD), false);
        yield return ("distro_mean", F(u.DistroMean), F(d.DistroMean), true);
        yield return ("distro_var", F(u.DistroVar), F(d.DistroVar), true);
        yield return ("xdist1", F(u.XDist1), F(d.XDist1), true);
        yield return ("xdist2", F(u.XDist2), F(d.XDist2), true);
        yield return ("distro_shape", u.DistroShape, d.DistroShape, true);
        // The R harness always runs with exclusions_stressunits = 1.
        yield return ("stress units on", u.ExclusionsStressUnits.ToString(), d.ExclusionsStressUnits.ToString(), true);
        yield return ("coldstress_threshold", F(u.ColdStressThreshold), F(d.ColdStressThreshold), true);
        yield return ("coldstress_units_max1", F(u.ColdStressUnitsMax1), F(d.ColdStressUnitsMax1), true);
        yield return ("coldstress_units_max2", F(u.ColdStressUnitsMax2), F(d.ColdStressUnitsMax2), true);
        yield return ("heatstress_threshold", F(u.HeatStressThreshold), F(d.HeatStressThreshold), true);
        yield return ("heatstress_units_max1", F(u.HeatStressUnitsMax1), F(d.HeatStressUnitsMax1), true);
        yield return ("heatstress_units_max2", F(u.HeatStressUnitsMax2), F(d.HeatStressUnitsMax2), true);
    }

    /// <summary>Runs the engine on the harness weather with its own cohort generation and compares with R.</summary>
    private static Metrics Compare(PestParameters parameters, string dir, List<Dictionary<string, string>> weather)
    {
        var model = new DDRPModel([parameters], CohortCount, CohortPercentage, CultureInfo.InvariantCulture);
        var location = new GeoHashService().Encode(44.0, 4.9, 5).ToString()!;
        model.AddLocation(location);
        foreach (var day in weather)
            model.AddClimateData(location, DateOnly.ParseExact(day["date"], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                Num(day, "tmax"), Num(day, "tmin"));
        var (means, _, _, stageDD) = DDRPExtension.ComputeCohortDegreeDayParameters(
            parameters.XDist1, parameters.XDist2, parameters.DistroMean, parameters.DistroVar,
            parameters.DistroShape, 1.5, CohortCount, CohortPercentage, parameters);

        var rDaily = ReadCsv(Path.Combine(dir, "cohort_daily.csv"));
        var rCell = ReadCsv(Path.Combine(dir, "cell_daily.csv"));
        var m = new Metrics();
        var shifts = new List<int>();
        for (var c = 0; c < CohortCount; c++)
        {
            var cohortStageDD = stageDD.ToArray();
            cohortStageDD[0] = means[c];
            model.RunModelForCohort(c, cohortStageDD);
            var cs = model.GetLocationResults(location, c).DailyResults;
            var r = rDaily.Where(row => row["cohort"] == (c + 1).ToString(CultureInfo.InvariantCulture)).ToList();
            for (var d = 0; d < r.Count; d++)
            {
                var (rs, rg) = ((int)Num(r[d], "lifestage"), (int)Num(r[d], "numgen"));
                m.Days++;
                if (cs[d].LifeStage == rs) m.StageAgree++;
                if (cs[d].NumGen == rg) m.GenAgree++;
                m.MaxGenR = Math.Max(m.MaxGenR, rg);
                m.MaxGenCs = Math.Max(m.MaxGenCs, cs[d].NumGen);
                if ((cs[d].LifeStage != rs || cs[d].NumGen != rg) && string.CompareOrdinal(r[d]["date"], m.FirstDivergence) < 0)
                    m.FirstDivergence = r[d]["date"];
            }

            var rS = Entries(r.Select(x => ((int)Num(x, "lifestage"), DateOnly.Parse(x["date"], CultureInfo.InvariantCulture))).ToList());
            var cS = Entries(cs.Select(x => (x.LifeStage, x.Date)).ToList());
            m.EntriesR += rS.Count;
            m.EntriesCs += cS.Count;
            for (var k = 0; k < Math.Min(rS.Count, cS.Count); k++)
                shifts.Add(Math.Abs(cS[k].DayNumber - rS[k].DayNumber));

            if (c != 0) continue;
            double cold = 0, heat = 0;
            for (var d = 0; d < rCell.Count; d++)
            {
                cold += cs[d].ColdStress;
                heat += cs[d].HeatStress;
                m.DdTotalMaxAbs = Math.Max(m.DdTotalMaxAbs, Math.Abs(cs[d].DdTotal - Num(rCell[d], "ddtotal")));
            }
            (m.ColdR, m.ColdCs, m.HeatR, m.HeatCs) = (Num(rCell[^1], "cold_units"), cold, Num(rCell[^1], "heat_units"), heat);
        }
        m.MeanShift = shifts.Count == 0 ? 0 : shifts.Average();
        m.MaxShift = shifts.Count == 0 ? 0 : shifts.Max();
        if (m.FirstDivergence == "~") m.FirstDivergence = "none";
        return m;
    }

    private static List<DateOnly> Entries(List<(int Stage, DateOnly Date)> days)
    {
        var list = new List<DateOnly>();
        for (var d = 1; d < days.Count; d++)
            if (days[d].Stage != days[d - 1].Stage)
                list.Add(days[d].Date);
        return list;
    }

    private sealed class Metrics
    {
        public int Days, StageAgree, GenAgree, MaxGenR, MaxGenCs, EntriesR, EntriesCs, MaxShift;
        public string FirstDivergence = "~";
        public double MeanShift, DdTotalMaxAbs, ColdR, ColdCs, HeatR, HeatCs;
    }

    private sealed class EngineSnapshot
    {
        public int EngineConfigurationId { get; set; }
        public string? SpeciesCode { get; set; }
        public List<DdrpConfiguration> DdrpConfigurations { get; set; } = [];
        public List<ClimateSuitabilityConfiguration> ClimateSuitabilityConfigurations { get; set; } = [];
    }
}
