using Factory.Cli.Work;

namespace Factory.Cli.Tui;

/// <summary>
/// What `factory view` shows of a knowledge doc beside its text, by doc type:
/// the list's columns when only that type is listed, and the facts in the
/// heading. A type not in the tables (one new to the registry) gets no columns
/// and shows its stage. Values are frontmatter keys, but for a retrospective's
/// counts, read from its body. Notices are listed as their own kind, not here.
/// </summary>
public static class DocView
{
    const string FindingCount = "findings", UnansweredCount = "without follow-up";

    static readonly Dictionary<string, string[]> Columns = new()
    {
        ["idea"] = ["priority", "stage"],
        ["question"] = ["priority"],
        ["research"] = ["stale_after"],
        ["retrospective"] = [FindingCount, UnansweredCount],
        ["repo"] = ["footprint"],
        ["interface"] = ["kind", "version"],
    };

    static readonly Dictionary<string, string[]> Facts = new()
    {
        ["idea"] = ["priority", "stage", "change"],
        ["question"] = ["priority", "stage", "answer"],
        ["research"] = ["stale_after", "superseded_by"],
        ["retrospective"] = [FindingCount, UnansweredCount, "stage"],
        ["repo"] = ["footprint", "store", "resource", "ai_disclosure"],
        ["system"] = ["resource", "team", "domain"],
        ["interface"] = ["owner", "consumers", "kind", "version", "resource"],
    };

    /// <summary>What is shown as columns when only docs of <paramref name="type"/> are listed.</summary>
    public static IReadOnlyList<string> ColumnsOf(string type) => Columns.GetValueOrDefault(type, []);

    /// <summary>One key's cell in the list; empty when the doc has no value for it.</summary>
    public static List<Span> Cell(WorkDoc d, string key, DateOnly today)
    {
        var value = Value(d, key);
        if (value.Length == 0) return [];
        if (key is FindingCount or UnansweredCount) return [new(value, ToneOf(d, key, value, today)), new($" {key}", Tone.Muted)];
        return key == "stale_after" ? [new("until ", Tone.Muted), new(value, ToneOf(d, key, value, today))] : [new(value, ToneOf(d, key, value, today))];
    }

    /// <summary>The heading's lines for a doc: its description, its short facts on one line, then each long one on its own.</summary>
    public static List<List<Span>> Heading(WorkDoc d, DateOnly today)
    {
        var lines = new List<List<Span>>();
        if (Value(d, "description") is { Length: > 0 } about) lines.Add([new(about, Tone.Text)]);
        var brief = new List<Span>();
        var longer = new List<List<Span>>();
        foreach (var key in Facts.GetValueOrDefault(d.Type, ["stage"]))
        {
            var value = Value(d, key);
            if (value.Length == 0) continue;
            var spans = new List<Span> { new(Label(key) + " ", Tone.Muted), new(value, ToneOf(d, key, value, today)) };
            if (key == "stale_after" && Past(d, today)) spans.Add(new(" (past: re-check its findings)", Tone.Problem));
            if (key is "answer" or "ai_disclosure" or "resource" or "superseded_by")
            {
                longer.Add(spans);
                continue;
            }
            if (brief.Count > 0) brief.Add(new("  ", Tone.Text));
            brief.AddRange(spans);
        }
        if (brief.Count > 0) lines.Add(brief);
        return [.. lines, .. longer];
    }

    /// <summary>Whether a research note still in use is past its stale_after date (conventions §4.1).</summary>
    static bool Past(WorkDoc d, DateOnly today) => d.Type == "research" && d.Status != "deprecated"
        && DateOnly.TryParseExact(Value(d, "stale_after"), "yyyy-MM-dd", out var stale) && stale < today;

    static string Value(WorkDoc d, string key) => key switch
    {
        FindingCount => Count(d.Retro?.Findings.Count),
        UnansweredCount => Count(d.Retro?.Unanswered.Count),
        _ => d.Keys?.GetValueOrDefault(key, "") ?? "",
    };

    static string Count(int? n) => n is > 0 ? $"{n}" : "";

    static string Label(string key) => key == "ai_disclosure" ? "AI disclosure" : key.Replace('_', ' ');

    static Tone ToneOf(WorkDoc d, string key, string value, DateOnly today) => key switch
    {
        "priority" => ViewModel.PriorityTone(value),
        "stale_after" when Past(d, today) => Tone.Problem,
        "answer" => Tone.Text,
        UnansweredCount => Tone.Problem,
        _ => Tone.Subtle,
    };
}
