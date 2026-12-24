using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Factory.Cli.Work;

namespace Factory.Cli.Backlog;

/// <summary>
/// `factory index --review`: items that may be missing a link or be out of
/// date. Spotting these takes judgement, so they are candidates, never
/// failures: a person or agent checks each one, then adds the link, records
/// `no change:`, settles the guess, or leaves it. Each kind is a pure function,
/// rows in, candidates out. Changes nothing.
/// </summary>
public static partial class LinkReview
{
    public const int SchemaVersion = 1;

    /// <summary>
    /// One candidate: its <see cref="Kind"/>, the items involved as `factory links`
    /// takes them, why it was listed, and where in a file, when it is in one.
    /// </summary>
    public sealed record Candidate(string Kind, IReadOnlyList<string> Items, string Reason, string? Where = null)
    {
        /// <summary>The commands that look closer at each item.</summary>
        public IEnumerable<string> Look => Items.Select(i => $"factory links {i}");
    }

    /// <summary>Every candidate in the workspace, cheapest kind first.</summary>
    public static List<Candidate> Candidates(string ws, DecisionLinks.Data data, ToolReads reads)
    {
        var g = data.Graph;
        var done = g.TaskStatuses.Count > 0 ? g.TaskStatuses[^1] : "Done";
        // A task is done by the last status of its own board.
        var tasks = g.Tasks.Select(t => t.Repo is not null && g.StatusesOf(t.Repo) is { Count: > 0 } s && Board.Is(t.Status, s[^1]) ? t with { Status = done } : t).ToList();
        return [
            .. DecisionsWithNoChange(g.Decisions, data.Related),
            .. DecisionTasksWithNoDecision(tasks, done, data.Related),
            .. ProposalsWithNoLine(data.Lines, g.Changes),
            .. SettledGuesses(MarkdownFiles(ws), tasks.Where(t => t.OnlyIn is null
                && string.Equals(t.Status, done, StringComparison.OrdinalIgnoreCase)).Select(t => t.Id).ToList()),
            .. UncitedDocs(g.Docs, Citers(ws), g.Docs.SelectMany(g.Cites)),
            .. FastLaneCode(ws, g, tasks, done, reads),
        ];
    }

    /// <summary>
    /// The texts that can cite a knowledge doc: tasks (open, completed and
    /// archived), decisions, every store's change proposals, active and archived,
    /// and the knowledge docs but the index; as (relative path, text).
    /// </summary>
    static IEnumerable<(string Path, string Text)> Citers(string ws)
    {
        IEnumerable<string> Files(string dir, string pattern, bool deep = false) =>
            Directory.Exists(Path.Combine(ws, dir))
                ? Directory.EnumerateFiles(Path.Combine(ws, dir), pattern, deep ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
                : [];
        var stores = LinkCheck.Stores(ws).Select(s => Path.GetRelativePath(ws, s));
        var files = Repos.TargetBoards(ws).Select(b => $"targets/{b.Id}/").Prepend("")
            .SelectMany(b => new[] { "backlog/tasks", "backlog/completed", "backlog/archive/tasks", "backlog/decisions" }.Select(d => b + d)).SelectMany(d => Files(d, "*.md"))
            .Concat(stores.SelectMany(s => Files(Path.Combine(s, "openspec", "changes"), "proposal.md", deep: true)))
            .Concat(Files("knowledge", "*.md", deep: true));
        foreach (var file in files)
        {
            var rel = Path.GetRelativePath(ws, file).Replace('\\', '/');
            if (rel != "knowledge/index.md") yield return (rel, File.ReadAllText(file));
        }
    }

    /// <summary>
    /// A knowledge doc that no citer names by path (`knowledge/&lt;id&gt;.md`, or a
    /// relative link that resolves to it) or in its sources (<paramref name="sources"/>, the
    /// items docs cite there as `factory links` shows them), and that names no task or change in
    /// its own frontmatter. Repo docs are registrations, linked by label, and notices are loaded, not cited: both are skipped.
    /// </summary>
    public static IEnumerable<Candidate> UncitedDocs(IReadOnlyList<WorkDoc> docs, IEnumerable<(string Path, string Text)> citers,
        IEnumerable<WorkItem>? sources = null)
    {
        var cited = (sources ?? []).Where(i => i.Kind == ItemKind.Doc).Select(i => i.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var (path, text) in citers)
        {
            var dir = Path.GetDirectoryName(path)?.Replace('\\', '/') ?? "";
            var named = KnowledgePath().Matches(text).Select(m => m.Value)
                .Concat(LinkTarget().Matches(text).Select(m => Resolve(dir, Uri.UnescapeDataString(m.Groups[1].Value))));
            foreach (var n in named)
                if (WorkGraph.DocId(n) is { } id && "knowledge/" + id + ".md" != path) cited.Add(id);
        }
        return docs.Where(d => d.Type is not ("repo" or "notice") && d.Tasks.Count == 0 && d.Change.Length == 0 && !cited.Contains(d.Id))
            .OrderBy(d => d.Id, StringComparer.Ordinal)
            .Select(d => new Candidate("uncited-doc", [$"knowledge/{d.Id}.md"],
                "no task, decision, change proposal or other knowledge doc cites it: link it from the work that relies on it, or mark it deprecated if nothing does"));
    }

    /// <summary>A link target resolved against the folder of the file it is in, as a workspace path.</summary>
    static string Resolve(string dir, string target)
    {
        var t = target.Split('#')[0];
        if (t.Contains("://", StringComparison.Ordinal) || t.Length == 0) return "";
        var parts = new List<string>(dir.Length == 0 ? [] : dir.Split('/'));
        foreach (var seg in t.Split('/'))
        {
            if (seg is "." or "") continue;
            if (seg == "..") { if (parts.Count > 0) parts.RemoveAt(parts.Count - 1); }
            else parts.Add(seg);
        }
        var path = string.Join('/', parts);
        return path.StartsWith("knowledge/", StringComparison.Ordinal) ? path : "";
    }

    /// <summary>Folders never read for guesses: the board, tools' and builds' folders.</summary>
    static readonly string[] Skipped = ["node_modules", "bin", "obj"];

    /// <summary>Every .md file of the workspace outside backlog/ and dot-folders, as (relative path, text).</summary>
    static IEnumerable<(string Path, string Text)> MarkdownFiles(string ws)
    {
        var options = new EnumerationOptions { RecurseSubdirectories = false, AttributesToSkip = FileAttributes.ReparsePoint };
        var dirs = new Stack<string>([ws]);
        while (dirs.Count > 0)
        {
            var dir = dirs.Pop();
            foreach (var sub in Directory.EnumerateDirectories(dir, "*", options))
            {
                var name = Path.GetFileName(sub);
                if (name.StartsWith('.') || Skipped.Contains(name) || (name == "backlog" && File.Exists(Path.Combine(sub, "config.yml")))) continue;
                dirs.Push(sub);
            }
            foreach (var file in Directory.EnumerateFiles(dir, "*.md", options))
                yield return (Path.GetRelativePath(ws, file).Replace('\\', '/'), File.ReadAllText(file));
        }
    }

    /// <summary>
    /// A `> [!question] Guess` callout whose text, all its lines, names a task in
    /// <paramref name="done"/>; one candidate per callout, at its first line.
    /// </summary>
    public static IEnumerable<Candidate> SettledGuesses(IEnumerable<(string Path, string Text)> files, IReadOnlyCollection<string> done)
    {
        var isDone = done.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var found = new List<Candidate>();
        foreach (var (path, text) in files)
        {
            var lines = text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                if (!GuessCallout().IsMatch(lines[i])) continue;
                var start = i;
                var body = new List<string> { lines[i] };
                while (i + 1 < lines.Length && lines[i + 1].TrimStart().StartsWith('>') && !GuessCallout().IsMatch(lines[i + 1]))
                    body.Add(lines[++i]);
                var tasks = TaskMention().Matches(string.Join('\n', body)).Select(m => m.Value)
                    .Where(isDone.Contains).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                if (tasks.Count > 0)
                    found.Add(new Candidate("settled-guess", tasks,
                        $"a Guess callout names {string.Join(", ", tasks)}, now done: check the guess, then drop the callout or say what is still unchecked",
                        $"{path}:{start + 1}"));
            }
        }
        return found.OrderBy(c => c.Where, StringComparer.Ordinal);
    }

    /// <summary>A Done task labelled `decision` that no decision's Related list names.</summary>
    public static IEnumerable<Candidate> DecisionTasksWithNoDecision(IReadOnlyList<WorkTask> tasks, string done,
        IReadOnlyDictionary<string, IReadOnlyList<RelatedEntry>> related)
    {
        var named = related.Values.SelectMany(e => e).Select(e => e.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return tasks.Where(t => t.OnlyIn is null && string.Equals(t.Status, done, StringComparison.OrdinalIgnoreCase)
                && t.Labels.Contains("decision", StringComparer.OrdinalIgnoreCase) && !named.Contains(t.Id))
            .OrderBy(t => t.Id, Comparer<string>.Create(IdOrder.Compare))
            .Select(t => new Candidate("decision-task-with-no-decision", [t.Id],
                $"{done} and labelled decision, but no decision's Related list names it: record the decision (backlog decision create) and name {t.Id} in its Related list, or add it to the Related list of the decision it led to"));
    }

    /// <summary>A change, active or archived, whose proposal has no `Decisions:` line.</summary>
    public static IEnumerable<Candidate> ProposalsWithNoLine(IReadOnlyList<DecisionLinks.ChangeLine> lines, IReadOnlyList<WorkChange> changes) =>
        lines.Zip(changes)
            .Where(x => x.First.Decisions is null)
            .Select(x => x.Second)
            .OrderBy(c => c.Name, StringComparer.Ordinal).ThenBy(c => c.Repo, StringComparer.Ordinal)
            .Select(c => new Candidate("proposal-with-no-decisions-line",
                [c.Repo is null ? $"change:{c.Name}" : $"--repo {c.Repo} change:{c.Name}"],
                $"{(c.Archived ? "archived" : "active")}, and its proposal has no Decisions: line: open What Changes with Decisions: <ids> or Decisions: none",
                ProposalPath(c)));

    /// <summary>A change's proposal.md, relative to the workspace root.</summary>
    static string ProposalPath(WorkChange c)
    {
        var store = c.Repo is null ? "" : $"targets/{c.Repo}/";
        var folder = c.Archived ? $"archive/{c.Folder ?? c.Name}" : c.Name;
        return $"{store}openspec/changes/{folder}/proposal.md";
    }

    /// <summary>An accepted decision whose Related list names no `change:` and has no `no change:` bullet.</summary>
    public static IEnumerable<Candidate> DecisionsWithNoChange(IReadOnlyList<WorkDecision> decisions,
        IReadOnlyDictionary<string, IReadOnlyList<RelatedEntry>> related) =>
        decisions.Where(d => string.Equals(d.Status, "accepted", StringComparison.OrdinalIgnoreCase))
            .Where(d => !related.TryGetValue(DecisionLinks.Key(d), out var entries)
                || !entries.Any(e => e.NoChange || e.Name.StartsWith("change:", StringComparison.OrdinalIgnoreCase)))
            .OrderBy(d => d.Id, Comparer<string>.Create(IdOrder.Compare))
            .Select(d => new Candidate("decision-with-no-change", [d.Repo is null ? d.Id : $"--repo {d.Repo} {d.Id}"],
                $"accepted, and its Related list names no change: add change:<name> for the change that builds it, or a `no change: <why>` bullet"));

    [GeneratedRegex(@"^\s*>\s*\[!question\][-+]?\s*Guess", RegexOptions.IgnoreCase)] private static partial Regex GuessCallout();
    [GeneratedRegex(@"\b[A-Za-z]+-\d+(\.\d+)*\b")] private static partial Regex TaskMention();
    [GeneratedRegex(@"(?<![\w./-])knowledge/[A-Za-z0-9_/-]+(?:\.md)?")] private static partial Regex KnowledgePath();
    [GeneratedRegex(@"\]\(<?([^)\s>]+)>?\)")] private static partial Regex LinkTarget();

    /// <summary>Prints the candidates as text lines, or as one JSON document.</summary>
    public static void Report(IReadOnlyList<Candidate> candidates, Output output, bool json)
    {
        if (json) { WriteJson(output.Writer, candidates); return; }
        output.Say(candidates.Count == 0
            ? "Review: no candidates"
            : $"Review: {candidates.Count} candidate(s) to check by hand (they never fail index)");
        foreach (var c in candidates)
        {
            output.Say($"  ?     {c.Kind}: {string.Join(", ", c.Items)}{(c.Where is null ? "" : $" ({c.Where})")}");
            output.Say($"          {c.Reason}");
            foreach (var look in c.Look) output.Say($"          {look}");
        }
    }

    static void WriteJson(TextWriter writer, IReadOnlyList<Candidate> candidates)
    {
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            w.WriteStartObject();
            w.WriteNumber("schemaVersion", SchemaVersion);
            w.WriteString("kind", "link-review");
            w.WriteStartArray("candidates");
            foreach (var c in candidates)
            {
                w.WriteStartObject();
                w.WriteString("kind", c.Kind);
                w.WriteStartArray("items");
                foreach (var i in c.Items) w.WriteStringValue(i);
                w.WriteEndArray();
                w.WriteString("reason", c.Reason);
                if (c.Where is not null) w.WriteString("where", c.Where);
                w.WriteStartArray("look");
                foreach (var l in c.Look) w.WriteStringValue(l);
                w.WriteEndArray();
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }
        writer.Write(Output.Utf8.GetString(stream.ToArray()) + "\n");
    }
}
