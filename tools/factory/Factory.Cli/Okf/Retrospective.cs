using System.Text.RegularExpressions;
using Factory.Cli.Backlog;
using Factory.Cli.Work;

namespace Factory.Cli.Okf;

/// <summary>
/// A retrospective's findings and follow-ups (docs/conventions.md §4.2): every
/// numbered row of its Findings table has an `F&lt;n&gt;` bullet under Follow-ups
/// that names a task, a decision or `no action: &lt;why&gt;`.
/// </summary>
public sealed partial class Retrospective
{
    public const string Folder = "knowledge/retros/";

    /// <summary>One follow-up bullet; <see cref="Id"/> is the task or decision it names, null for `no action`.</summary>
    public sealed record FollowUp(int Finding, string? Id);

    /// <summary>The finding numbers, in table order.</summary>
    public List<int> Findings { get; } = [];
    public List<FollowUp> FollowUps { get; } = [];

    /// <summary>The findings with no follow-up bullet, or only one that names nothing usable.</summary>
    public List<int> Unanswered => Findings.Where(n => FollowUps.All(f => f.Finding != n)).ToList();

    readonly List<string> malformed = [];
    bool hasTable;

    public static Retrospective Parse(string text)
    {
        var r = new Retrospective();
        var section = "";
        var tableLines = 0;
        foreach (var raw in Comment().Replace(text, "").Split('\n'))
        {
            var line = raw.Trim();
            if (Heading().Match(line) is { Success: true } h) { section = h.Groups[1].Value.ToLowerInvariant(); continue; }
            if (section == "findings" && line.StartsWith('|'))
            {
                r.hasTable = true;
                if (++tableLines <= 2) continue; // the header and the line under it
                var cell = line[1..].Split('|', 2)[0].Trim();
                if (!int.TryParse(cell.TrimStart('F', 'f'), out var n)) r.malformed.Add($"a Findings row has no number in its first column (got \"{cell}\")");
                else if (r.Findings.Contains(n)) r.malformed.Add($"two findings are numbered {n}");
                else r.Findings.Add(n);
            }
            else if (section == "follow-ups" && Bullet().Match(line) is { Success: true } b && int.TryParse(b.Groups[1].Value, out var f))
            {
                var item = b.Groups[2].Value.Trim();
                if (item.Length == 0) continue; // not filled in: reported as missing
                if (NoAction().IsMatch(item)) r.FollowUps.Add(new(f, null));
                else if (WorkLoader.ParseEntry(item) is { } e && DecisionLinks.IsTaskOrDecision(e.Name)) r.FollowUps.Add(new(f, e.Name));
                else r.malformed.Add($"F{f}'s follow-up must be a task ID, a decision ID or \"no action: <why>\"");
            }
        }
        return r;
    }

    /// <summary>What is wrong in the doc itself, before any ID is looked up.</summary>
    public List<string> Errors()
    {
        if (!hasTable) return ["no table under a Findings heading"];
        var missing = Unanswered.Where(n => !malformed.Any(m => m.StartsWith($"F{n}'s ", StringComparison.Ordinal)));
        return [.. malformed, .. missing.Select(n => $"finding F{n} has no follow-up")];
    }

    /// <summary>
    /// Looks up each retrospective's follow-up IDs, printing the ones that name
    /// nothing as failures, and warns about a settled one still open. Returns
    /// the number of failures.
    /// </summary>
    public static int Run(string root, Func<string, bool> exists, Output output)
    {
        var dir = Path.Combine(root, Folder);
        if (!Directory.Exists(dir)) return 0;
        var failures = 0;
        foreach (var file in Directory.EnumerateFiles(dir, "*.md").Order(StringComparer.Ordinal))
        {
            var text = File.ReadAllText(file);
            var fm = Frontmatter.Parse(text);
            if (fm.Get("type") != "retrospective") continue;
            var path = Folder + Path.GetFileName(file);
            var r = Parse(text);
            var broken = r.FollowUps.Where(f => f.Id is not null && !exists(f.Id)).ToList();
            foreach (var f in broken) output.Bad($"{path}: F{f.Finding}'s follow-up {f.Id} names nothing in the workspace");
            failures += broken.Count;
            if (broken.Count == 0 && r.Errors().Count == 0 && fm.Get("status") == "open")
                output.Warn($"retrospective: {path}: looks closed: every finding has a follow-up; set status: closed");
        }
        return failures;
    }

    [GeneratedRegex(@"^##\s+(.+?)\s*$")] private static partial Regex Heading();
    [GeneratedRegex(@"^[-*]\s+F(\d+):(.*)$", RegexOptions.IgnoreCase)] private static partial Regex Bullet();
    [GeneratedRegex(@"^no action:\s*\S", RegexOptions.IgnoreCase)] private static partial Regex NoAction();
    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline)] private static partial Regex Comment();
}
