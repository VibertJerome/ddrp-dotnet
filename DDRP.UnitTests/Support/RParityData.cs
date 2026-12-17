using System.Globalization;
using DDRP.Engine.DegreeDays;
using DDRP.Engine.Species;

namespace DDRP.UnitTests.Support;

/// <summary>
/// Reads the R ddrp_v3 golden outputs and parameter files (BackwardCompatibility/RParity).
/// Shared by <c>RParityTests</c> and the parity report tool (BackwardCompatibility/RParity/report),
/// so both compare the engine with R under exactly the same inputs.
/// </summary>
internal static class RParityData
{
    /// <summary>Number of cohorts used by ddrp_v3 in the harness runs.</summary>
    public const int CohortCount = 7;

    /// <summary>Population fraction covered by cohorts in ddrp_v3 (hard-coded <c>perc = .99</c>).</summary>
    public const double CohortPercentage = 0.99;

    /// <summary>Lists every (species, degree-day method) pair with golden outputs under <paramref name="root"/>.</summary>
    public static IEnumerable<(string Species, string CalcType)> Cases(string root)
    {
        if (!Directory.Exists(root))
            yield break;
        foreach (var speciesDir in Directory.GetDirectories(root).Order(StringComparer.Ordinal))
            foreach (var calcDir in Directory.GetDirectories(speciesDir).Order(StringComparer.Ordinal)
                         .Where(dir => File.Exists(Path.Combine(dir, "run.properties"))))
                yield return (Path.GetFileName(speciesDir), Path.GetFileName(calcDir));
    }

    /// <summary>Builds engine parameters from the R .params file, in the R-compatible configuration.</summary>
    public static PestParameters LoadParameters(string root, string species, string calcType)
    {
        var p = RParams.Read(Path.Combine(root, species + ".params"));
        var stageOrder = p.Vector("stgorder").Select(MapStage).ToList();
        return new PestParameters
        {
            FullName = p.Text("fullname") ?? species,
            StageOrder = stageOrder,
            OverwinteringStage = MapStage(p.Text("owstage")!),
            CalcType = ParseCalcType(calcType),
            ObligateDiapause = p.Number("obligate_diapause") == 1,
            PhotoperiodBiofixHours = null,
            EggLDT = p.Number("eggLDT") ?? 0, EggUDT = p.Number("eggUDT") ?? 0,
            LarvaeLDT = p.Number("larvaeLDT") ?? 0, LarvaeUDT = p.Number("larvaeUDT") ?? 0,
            PupaeLDT = p.Number("pupaeLDT") ?? 0, PupaeUDT = p.Number("pupaeUDT") ?? 0,
            AdultLDT = p.Number("adultLDT") ?? 0, AdultUDT = p.Number("adultUDT") ?? 0,
            EggDD = p.Number("eggDD") ?? 0, LarvaeDD = p.Number("larvaeDD") ?? 0,
            PupDD = p.Number("pupDD") ?? 0, AdultDD = p.Number("adultDD") ?? 0,
            OWEggDD = p.Number("OWeggDD") ?? 0, OWLarvaeDD = p.Number("OWlarvaeDD") ?? 0,
            OWPupaeDD = p.Number("OWpupaeDD") ?? 0, OWAdultDD = p.Number("OWadultDD") ?? 0,
            DistroMean = p.Number("distro_mean") ?? 0, DistroVar = p.Number("distro_var") ?? 0,
            XDist1 = p.Number("xdist1"), XDist2 = p.Number("xdist2"),
            DistroShape = p.Text("distro_shape") ?? string.Empty,
            ExclusionsStressUnits = true,
            ColdStressThreshold = p.Number("coldstress_threshold") ?? 0,
            ColdStressUnitsMax1 = p.Number("coldstress_units_max1") ?? 0,
            ColdStressUnitsMax2 = p.Number("coldstress_units_max2") ?? 0,
            HeatStressThreshold = p.Number("heatstress_threshold") ?? 0,
            HeatStressUnitsMax1 = p.Number("heatstress_units_max1") ?? 0,
            HeatStressUnitsMax2 = p.Number("heatstress_units_max2") ?? 0,
            PestEvents = LoadEvents(p, stageOrder),
        };
    }

    /// <summary>
    /// Maps the ddrp_v3 pest event parameters: one event per stage (<c>eggEventDD</c>...), in degree-days since the
    /// start of the stage, and the overwintering-stage event as a fraction of its duration (<c>OWEventP</c>).
    /// </summary>
    private static PestEventParameter[] LoadEvents(RParams p, List<string> stageOrder)
    {
        var events = new List<PestEventParameter>();
        foreach (var (prefix, stage) in new[] { ("egg", Stages.Egg), ("larvae", Stages.Larvae), ("pupae", Stages.Pupae), ("adult", Stages.Adult) })
            if (p.Number(prefix + "EventDD") is { } degreeDays && degreeDays != 0 && stageOrder.Contains(stage))
                events.Add(new PestEventParameter
                {
                    StageKey = stage, Stage = stage, DegreeDays = degreeDays, Label = p.Text(prefix + "EventLabel") ?? stage
                });
        if (p.Number("OWEventP") is { } fraction)
            events.Add(new PestEventParameter
            {
                StageKey = stageOrder[0], Stage = stageOrder[0], DegreeDays = fraction, IsBiofix = true,
                Label = p.Text("OWEventLabel") ?? stageOrder[0]
            });
        return [.. events];
    }

    /// <summary>Maps a ddrp_v3 <c>calctype</c> folder name to the engine method.</summary>
    public static DegreeDayMethod ParseCalcType(string calcType) => calcType switch
    {
        "average" => DegreeDayMethod.Average,
        "triangle" => DegreeDayMethod.Triangle,
        "singleSine" => DegreeDayMethod.SingleSine,
        _ => throw new ArgumentException(calcType)
    };

    /// <summary>Maps a ddrp_v3 stage abbreviation (<c>stgorder</c>) to the engine stage key.</summary>
    public static string MapStage(string abbreviation) => abbreviation switch
    {
        "OE" => Stages.OverwinteringEgg,
        "OL" => Stages.OverwinteringLarvae,
        "OP" => Stages.OverwinteringPupae,
        "OA" => Stages.OverwinteringAdult,
        "E" => Stages.Egg,
        "L" => Stages.Larvae,
        "P" => Stages.Pupae,
        "A" => Stages.Adult,
        _ => throw new ArgumentException($"Unknown ddrp_v3 stage '{abbreviation}'.")
    };

    /// <summary>Reads a numeric cell written by the harness (round-trip <c>%.17g</c>).</summary>
    public static double Num(IReadOnlyDictionary<string, string> row, string column)
        => double.Parse(row[column], NumberStyles.Float, CultureInfo.InvariantCulture);

    /// <summary>Reads a harness CSV file (no quoting) into rows keyed by column name.</summary>
    public static List<Dictionary<string, string>> ReadCsv(string path)
    {
        var lines = File.ReadAllLines(path).Where(line => line.Length > 0).ToArray();
        var header = lines[0].Split(',');
        return [.. lines.Skip(1).Select(line =>
        {
            var cells = line.Split(',');
            return header.Select((name, i) => (name, cells[i])).ToDictionary(c => c.name, c => c.Item2);
        })];
    }

    /// <summary>Minimal reader for ddrp_v3 .params files (R assignments of numbers, strings and c() vectors).</summary>
    private sealed class RParams
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.Ordinal);

        public static RParams Read(string path)
        {
            var result = new RParams();
            foreach (var raw in File.ReadAllLines(path))
            {
                var line = StripComment(raw);
                foreach (var statement in line.Split(';'))
                {
                    // R accepts both "<-" and "=" (e.g. upstream JPSB.params: "OWlarvaeDD = 204").
                    var parts = statement.Contains("<-", StringComparison.Ordinal)
                        ? statement.Split("<-", 2)
                        : statement.Split('=', 2);
                    if (parts.Length == 2 && IsIdentifier(parts[0].Trim()))
                        result._values[parts[0].Trim()] = parts[1].Trim();
                }
            }
            return result;
        }

        public double? Number(string name)
            => _values.TryGetValue(name, out var value)
               && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                ? number
                : null;

        public string? Text(string name)
            => _values.TryGetValue(name, out var value) ? value.Trim('"') : null;

        public List<string> Vector(string name)
        {
            var value = _values[name];
            var inner = value[(value.IndexOf('(') + 1)..value.LastIndexOf(')')];
            return [.. inner.Split(',').Select(item => item.Trim().Trim('"'))];
        }

        private static bool IsIdentifier(string name)
            => name.Length > 0 && (char.IsLetter(name[0]) || name[0] == '.')
               && name.All(ch => char.IsLetterOrDigit(ch) || ch is '_' or '.');

        private static string StripComment(string line)
        {
            var inQuotes = false;
            for (var i = 0; i < line.Length; i++)
            {
                if (line[i] == '"') inQuotes = !inQuotes;
                else if (line[i] == '#' && !inQuotes) return line[..i];
            }
            return line;
        }
    }
}
