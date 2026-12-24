using System.Text.RegularExpressions;
using Factory.Cli.Backlog;

namespace Factory.Cli.Okf;

/// <summary>One research note, read for its status checks.</summary>
public sealed record ResearchNote(string Path, string Status, string StaleAfter, string SupersededBy, IReadOnlyList<string> Tasks);

/// <summary>A decision or task, with its status and the research notes (paths) it cites.</summary>
public sealed record Citer(string Id, string Status, bool IsDecision, IReadOnlyList<string> Cites);

/// <summary>
/// Research status upkeep (docs/conventions.md §4.1): warns when a note's
/// status no longer matches what cites it, when its findings are due a
/// re-check, and when a deprecated note has no replacement yet. Warnings
/// only; it changes nothing. Links are read from where they already live:
/// decision and task bodies (a path or link into knowledge/research/) and the
/// note's own tasks key, so no second copy is kept.
/// </summary>
public static partial class ResearchStatus
{
    public const string Folder = "knowledge/research/";

    /// <summary>Decision statuses that no longer rely on what they cite.</summary>
    static readonly string[] Retired = ["rejected", "superseded"];

    /// <summary>The warnings for a workspace, as `path: message`, sorted by path. <paramref name="board"/>: its board, when the caller has read it.</summary>
    public static List<string> Check(string root, DateOnly today, Board? board = null)
    {
        var notes = LoadNotes(root);
        if (notes.Count == 0) return [];
        var (citers, done) = LoadCiters(root, notes.Select(n => n.Path).ToHashSet(StringComparer.Ordinal), board);
        return Warnings(notes, citers, done, today, p => File.Exists(System.IO.Path.Combine(root, p)));
    }

    /// <summary>Prints each warning; returns how many there were.</summary>
    public static int Run(string root, Output output)
    {
        var warnings = Check(root, Today());
        foreach (var w in warnings) output.Warn("research: " + w);
        return warnings.Count;
    }

    public static DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow);

    public static List<string> Warnings(IReadOnlyList<ResearchNote> notes, IReadOnlyList<Citer> citers, string done,
        DateOnly today, Func<string, bool> exists)
    {
        var cmp = StringComparer.OrdinalIgnoreCase;
        var byId = citers.Where(c => !c.IsDecision).GroupBy(c => c.Id, cmp).ToDictionary(g => g.Key, g => g.First(), cmp);
        var warnings = new List<(string Path, string Message)>();
        foreach (var n in notes.OrderBy(n => n.Path, StringComparer.Ordinal))
        {
            void Add(string m) => warnings.Add((n.Path, m));
            if (n.Status == "deprecated")
            {
                if (n.SupersededBy.Length == 0) Add("deprecated with no superseded_by: its replacement research is not done yet");
                else if (!exists(Resolve(n.Path, n.SupersededBy)))
                    Add($"superseded_by names {n.SupersededBy}, which does not exist");
                continue;
            }
            if (n.SupersededBy.Length > 0) Add($"has superseded_by but its status is {n.Status}: set status: deprecated, or remove the key");

            if (n.StaleAfter.Length == 0) Add("no stale_after: set the date its findings need re-checking");
            else if (DateOnly.TryParseExact(n.StaleAfter, "yyyy-MM-dd", out var stale) && stale < today)
                Add($"past stale_after ({n.StaleAfter}): re-check its findings, then move the date or deprecate it");

            if (n.Status != "draft") continue;
            var decisions = citers.Where(c => c.IsDecision && c.Cites.Contains(n.Path) && !Retired.Contains(c.Status, cmp)).ToList();
            if (decisions.Count > 0)
            {
                if (decisions.All(d => cmp.Equals(d.Status, "accepted")))
                    Add($"looks stable: every decision citing it is accepted ({Ids(decisions)}); set status: stable");
                continue;
            }
            var tasks = citers.Where(c => !c.IsDecision && c.Cites.Contains(n.Path))
                .Concat(n.Tasks.Select(t => byId.GetValueOrDefault(t)).OfType<Citer>())
                .DistinctBy(t => t.Id, cmp).ToList();
            if (tasks.Count > 0 && tasks.All(t => cmp.Equals(t.Status, done)))
                Add($"looks stable: every task citing it is {done} ({Ids(tasks)}); set status: stable");
        }
        return warnings.Select(w => $"{w.Path}: {w.Message}").ToList();
    }

    static string Ids(IEnumerable<Citer> cs) =>
        string.Join(", ", cs.Select(c => c.Id).Order(Comparer<string>.Create(IdOrder.Compare)));

    /// <summary>A superseded_by value, relative to the note, as a workspace path.</summary>
    public static string Resolve(string notePath, string target)
    {
        var parts = notePath.Split('/')[..^1].ToList();
        foreach (var seg in target.Replace('\\', '/').Split('/'))
        {
            if (seg is "" or ".") continue;
            if (seg == "..") { if (parts.Count > 0) parts.RemoveAt(parts.Count - 1); }
            else parts.Add(seg);
        }
        return string.Join('/', parts);
    }

    /// <summary>The research notes (paths) <paramref name="text"/> names, as a path or a link.</summary>
    public static List<string> Cited(string text, IReadOnlySet<string> notes) =>
        NoteRef().Matches(text).Select(m => Folder + m.Groups[1].Value + ".md").Where(notes.Contains).Distinct().ToList();

    static List<ResearchNote> LoadNotes(string root)
    {
        var dir = System.IO.Path.Combine(root, Folder);
        if (!Directory.Exists(dir)) return [];
        var notes = new List<ResearchNote>();
        foreach (var file in Directory.EnumerateFiles(dir, "*.md"))
        {
            var fm = Frontmatter.Parse(File.ReadAllText(file));
            if (fm.Get("type") != "research") continue;
            notes.Add(new ResearchNote(Folder + System.IO.Path.GetFileName(file), fm.Get("status"), fm.Get("stale_after"),
                fm.Get("superseded_by"), fm.GetList("tasks")));
        }
        return notes;
    }

    /// <summary>Decisions and tasks (open and completed, not archived) of the workspace's board and those in targets/, and the workspace's done status.</summary>
    static (List<Citer> Citers, string Done) LoadCiters(string root, IReadOnlySet<string> notes, Board? board)
    {
        var (citers, done) = CitersOn(root, notes, board);
        foreach (var (_, folder) in Repos.TargetBoards(root))
        {
            var (more, theirs) = CitersOn(folder, notes, null);
            citers.AddRange(more.Select(c => !c.IsDecision && Board.Is(c.Status, theirs) ? c with { Status = done } : c));
        }
        return (citers, done);
    }

    static (List<Citer> Citers, string Done) CitersOn(string root, IReadOnlySet<string> notes, Board? board)
    {
        var citers = new List<Citer>();
        var backlog = System.IO.Path.Combine(root, "backlog");
        if (board is null && File.Exists(System.IO.Path.Combine(backlog, "config.yml"))) board = Board.Load(root, "index");

        var decisions = System.IO.Path.Combine(backlog, "decisions");
        if (Directory.Exists(decisions))
            foreach (var file in Directory.EnumerateFiles(decisions, "*.md"))
            {
                var text = File.ReadAllText(file);
                var fm = Frontmatter.Parse(text);
                if (fm.Get("id") is { Length: > 0 } id)
                    citers.Add(new Citer(id, fm.Get("status"), true, Cited(text, notes)));
            }
        if (board is not null)
        {
            citers.AddRange(board.Tasks.Select((t, i) => new Citer(t.Id, t.Status, false, Cited(board.Texts[i], notes))));
            return (citers, board.Done);
        }
        // Task files with no config.yml: not a board, but they cite notes all the same.
        foreach (var folder in new[] { "tasks", "completed" })
        {
            var dir = System.IO.Path.Combine(backlog, folder);
            if (!Directory.Exists(dir)) continue;
            foreach (var file in Directory.EnumerateFiles(dir, "*.md"))
            {
                var text = File.ReadAllText(file);
                if (Board.ReadTask(text) is { } t) citers.Add(new Citer(t.Id, t.Status, false, Cited(text, notes)));
            }
        }
        return (citers, "Done");
    }

    // knowledge/research/<name>, with or without .md: a bare path, a reference, or a markdown link target.
    [GeneratedRegex(@"knowledge/research/([a-z0-9]+(?:-[a-z0-9]+)*)(?![a-z0-9-])")] private static partial Regex NoteRef();
}
