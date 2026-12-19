using System.Globalization;
using System.Text.RegularExpressions;

namespace Factory.Cli.Usage;

/// <summary>
/// How sessions start: each one's start context, first tool calls and doc reads,
/// then the sessions that read each doc. From start rows only, so any adapter can
/// feed it (docs/usage-report.md §1.2).
/// </summary>
public static partial class StartsReport
{
    /// <summary>Tool calls shown per session.</summary>
    const int FirstCalls = 3;

    const int TextWidth = 110;

    public static void Render(Output output, IReadOnlyList<StartRow> rows)
    {
        var sessions = rows.GroupBy(r => r.Session).OrderByDescending(s => s.First().Time).ToList();
        var contexts = rows.Where(r => r.Kind == StartRow.Start).Select(r => r.Context).Order().ToList();
        output.Say($"How {sessions.Count} session(s) started, newest first (times in UTC)");
        foreach (var s in sessions)
        {
            var start = s.FirstOrDefault(r => r.Kind == StartRow.Start);
            output.Say("");
            output.Say($"{s.First().Time.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}  {s.Key}  "
                + $"start context {(start is null ? "-" : UsageReport.Compact(start.Context))}");
            var n = 0;
            foreach (var call in s.Where(r => r.Kind == StartRow.Call).Take(FirstCalls))
                output.Say($"  call {++n}   {call.Tool}: {Shorten(Told(call.Text))}");
            foreach (var extent in (string[])[StartRow.Whole, StartRow.Section])
            {
                var docs = s.Where(r => r.Kind == StartRow.Read && r.Extent == extent).GroupBy(r => r.Text)
                    .Select(g => g.Count() > 1 ? $"{g.Key} ({g.Count()})" : g.Key).ToList();
                if (docs.Count > 0) output.Say($"  {extent,-8} {string.Join(", ", docs)}");
            }
        }

        if (contexts.Count > 0)
        {
            output.Say("");
            var mid = contexts.Count / 2;
            var median = contexts.Count % 2 == 1 ? contexts[mid] : (contexts[mid - 1] + contexts[mid]) / 2.0;
            output.Say($"Start context: median {UsageReport.Compact(median)}, range {UsageReport.Compact(contexts[0])} to {UsageReport.Compact(contexts[^1])}");
        }

        var totals = rows.Where(r => r.Kind == StartRow.Read).GroupBy(r => r.Text)
            .Select(g => (Doc: g.Key, Sessions: g.Select(r => r.Session).Distinct().Count(),
                Whole: g.Count(r => r.Extent == StartRow.Whole), Section: g.Count(r => r.Extent == StartRow.Section)))
            .OrderByDescending(d => d.Sessions).ThenBy(d => d.Doc, StringComparer.Ordinal).ToList();
        output.Say("");
        if (totals.Count == 0) { output.Say("Docs read: none"); return; }
        output.Say("Docs read");
        output.Say($"  {"sessions",8} {"whole",6} {"section",8}  doc");
        foreach (var d in totals) output.Say($"  {d.Sessions,8} {d.Whole,6} {d.Section,8}  {d.Doc}");
    }

    // Every shell call of an agent may open with the same set-up; what follows is what it did.
    [GeneratedRegex("""^\s*(?:(?:cd\s+(?:"[^"]*"|'[^']*'|[^\s;&|]+)|eval\s+"\$\([^)]*factory env\)")\s*(?:&&|;|\s)\s*)+""")]
    private static partial Regex SetUp();

    static string Told(string text)
    {
        var rest = SetUp().Replace(text, "");
        return (rest.Length > 0 ? rest : text).Trim();
    }

    static string Shorten(string s)
    {
        s = Tsv.Clean(s);
        return s.Length <= TextWidth ? s : s[..(TextWidth - 1)] + "…";
    }
}
