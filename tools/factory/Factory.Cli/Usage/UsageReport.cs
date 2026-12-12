using System.Globalization;
using Factory.Cli.Usage.ClaudeCode;

namespace Factory.Cli.Usage;

/// <summary>Sums of a group of rows.</summary>
public sealed record UsageTotals(
    int Calls, long Input, long CacheWrite5m, long CacheWrite1h, long CacheRead, long Output,
    double Weighted, long PeakContext, long MeanContext, int Misses, long MissTokens)
{
    public long CacheWrite => CacheWrite5m + CacheWrite1h;
}

/// <summary>
/// The usage report: per session, agent, model and task, from usage rows only,
/// so any adapter can feed it (docs/usage-report.md).
/// </summary>
public static class UsageReport
{
    /// <summary>A call is a cache miss when it comes this long after the agent's previous call...</summary>
    public static readonly TimeSpan MissIdle = TimeSpan.FromMinutes(5);

    /// <summary>...and writes at least this many tokens to the cache.</summary>
    public const long MissWrite = 10_000;

    /// <summary>The calls that are cache misses: a large write after the agent sat idle.</summary>
    public static HashSet<UsageRow> Misses(IEnumerable<UsageRow> rows)
    {
        var misses = new HashSet<UsageRow>(ReferenceEqualityComparer.Instance);
        foreach (var agent in rows.Where(r => r.Kind == UsageRow.Call && r.Time is not null)
                     .GroupBy(r => (r.Session, r.Agent)))
        {
            UsageRow? prev = null;
            foreach (var r in agent.OrderBy(r => r.Time))
            {
                if (prev is not null && r.Time - prev.Time >= MissIdle && r.CacheWrite >= MissWrite) misses.Add(r);
                prev = r;
            }
        }
        return misses;
    }

    public static UsageTotals Sum(IReadOnlyCollection<UsageRow> rows, ISet<UsageRow> misses)
    {
        var calls = rows.Where(r => r.Kind == UsageRow.Call).ToList();
        var missed = rows.Where(misses.Contains).ToList();
        return new UsageTotals(
            calls.Count,
            rows.Sum(r => r.Input), rows.Sum(r => r.CacheWrite5m), rows.Sum(r => r.CacheWrite1h),
            rows.Sum(r => r.CacheRead), rows.Sum(r => r.Output),
            rows.Sum(r => (ModelRates.For(r.Model) ?? ModelRates.Fallback).Weigh(r)),
            calls.Count > 0 ? calls.Max(r => r.Context) : 0,
            calls.Count > 0 ? (long)Math.Round(calls.Average(r => r.Context)) : 0,
            missed.Count, missed.Sum(r => r.CacheWrite));
    }

    public static void Render(Output output, IReadOnlyList<UsageRow> rows, IReadOnlyList<ToolTotals>? toolTotals = null,
        IReadOnlyList<string>? notes = null)
    {
        var misses = Misses(rows);
        var sessions = rows.GroupBy(r => r.Session).ToList();
        foreach (var session in sessions)
        {
            var all = session.ToList();
            var times = all.Where(r => r.Time is not null).Select(r => r.Time!.Value).ToList();
            var agents = all.Where(r => r.Agent != UsageRow.Main && r.Kind == UsageRow.Call).Select(r => r.Agent).Distinct().Count();
            output.Say($"Session {session.Key}");
            if (times.Count > 0)
                output.Say($"  {Stamp(times.Min())} to {Stamp(times.Max())} UTC, {all.Count(r => r.Kind == UsageRow.Call)} calls, {agents} subagent(s)");
            output.Say("");

            var table = new List<(string Label, UsageTotals T)>();
            foreach (var g in all.GroupBy(r => (r.Kind, r.Agent, r.AgentName, r.Model))
                         .OrderBy(g => g.Key.Kind == UsageRow.Side).ThenBy(g => g.Key.Agent != UsageRow.Main)
                         .ThenBy(g => g.Min(r => r.Time ?? DateTimeOffset.MaxValue)))
            {
                var who = g.Key.Agent == UsageRow.Main ? "main" : g.Key.AgentName;
                table.Add(($"{Shorten(who, 34)}  {g.Key.Model}", Sum(g.ToList(), misses)));
            }
            table.Add(("total", Sum(all, misses)));
            Table(output, "By agent and model", table);

            var tasks = all.Where(r => r.Kind == UsageRow.Call).GroupBy(r => r.Task).ToList();
            if (tasks.Count > 1 || tasks.Any(t => t.Key.Length > 0))
            {
                output.Say("");
                Table(output, "By task (side requests have no task)",
                    tasks.OrderBy(t => t.Min(r => r.Time ?? DateTimeOffset.MaxValue))
                        .Select(t => (t.Key.Length > 0 ? t.Key : "(no task)", Sum(t.ToList(), misses))).ToList());
            }
        }

        if (toolTotals is { Count: > 0 })
        {
            output.Say("");
            output.Say("Check against the tool's own totals (weighted)");
            foreach (var t in toolTotals.OrderBy(t => t.Model, StringComparer.Ordinal))
            {
                var rates = ModelRates.For(t.Model) ?? ModelRates.Fallback;
                // cost-state does not split writes by TTL; weigh them as this model's rows did.
                var calls = rows.Where(r => r.Model == t.Model && r.Kind == UsageRow.Call).ToList();
                var oneHour = calls.Sum(r => r.CacheWrite1h) >= calls.Sum(r => r.CacheWrite5m) && calls.Count > 0;
                var tool = t.Input * rates.Input + t.CacheWrite * (oneHour ? rates.CacheWrite1h : rates.CacheWrite5m)
                    + t.CacheRead * rates.CacheRead + t.Output * rates.Output;
                var mine = calls.Sum(rates.Weigh);
                var share = tool > 0 ? mine / tool : 1;
                output.Say($"  {t.Model,-20} transcript {Compact(mine),7} of {Compact(tool),7} ({(share * 100).ToString("0.0", CultureInfo.InvariantCulture)}%);"
                    + (mine < tool ? " the side row holds the rest" : " nothing on the side"));
            }
        }

        var unknown = rows.Select(r => r.Model).Distinct().Where(m => ModelRates.For(m) is null).ToList();
        var notesOut = (notes ?? []).ToList();
        if (unknown.Count > 0) notesOut.Add($"no rates for {string.Join(", ", unknown)}: weighted with read 0.1x, write 1.25x/2x, output 5x");
        if (rows.Select(r => r.Model).Distinct().Count() > 1)
            notesOut.Add("weighted is in units of each model's own base input price; rows of different models are not one currency");
        if (notesOut.Count > 0)
        {
            output.Say("");
            foreach (var n in notesOut) output.Say($"  note: {n}");
        }
    }

    static void Table(Output output, string title, List<(string Label, UsageTotals T)> rows)
    {
        var width = Math.Max(24, rows.Max(r => r.Label.Length));
        output.Say(title);
        output.Say($"  {"".PadRight(width)} {"calls",5} {"input",7} {"write",7} {"read",7} {"output",7} {"weighted",8} {"peak ctx",8} {"mean ctx",8} {"misses",10}");
        foreach (var (label, t) in rows)
        {
            var misses = t.Misses > 0 ? $"{t.Misses} {Compact(t.MissTokens)}" : "-";
            output.Say($"  {label.PadRight(width)} {(t.Calls > 0 ? t.Calls.ToString(CultureInfo.InvariantCulture) : "-"),5} "
                + $"{Compact(t.Input),7} {Compact(t.CacheWrite),7} {Compact(t.CacheRead),7} {Compact(t.Output),7} {Compact(t.Weighted),8} "
                + $"{(t.Calls > 0 ? Compact(t.PeakContext) : "-"),8} {(t.Calls > 0 ? Compact(t.MeanContext) : "-"),8} {misses,10}");
        }
    }

    /// <summary>1234 → 1.2k, 8859180 → 8.86M: three significant digits.</summary>
    public static string Compact(double v)
    {
        var inv = CultureInfo.InvariantCulture;
        var a = Math.Abs(v);
        if (a < 1000) return Math.Round(v).ToString(inv);
        var (div, unit) = a < 1e6 ? (1e3, "k") : a < 1e9 ? (1e6, "M") : (1e9, "G");
        var x = v / div;
        var s = Math.Abs(x) < 10 ? x.ToString("0.00", inv) : Math.Abs(x) < 100 ? x.ToString("0.0", inv) : x.ToString("0", inv);
        return s + unit;
    }

    static string Stamp(DateTimeOffset t) => t.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    static string Shorten(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
}
