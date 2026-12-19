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
        return [
            .. DecisionsWithNoChange(g.Decisions, data.Related),
            .. DecisionTasksWithNoDecision(g.Tasks, done, data.Related),
            .. ProposalsWithNoLine(data.Lines, g.Changes),
            .. SettledGuesses(MarkdownFiles(ws), g.Tasks.Where(t => t.OnlyIn is null
                && string.Equals(t.Status, done, StringComparison.OrdinalIgnoreCase)).Select(t => t.Id).ToList()),
            .. UncitedDocs(g.Docs, Citers(ws), g.Docs.SelectMany(g.Cites)),
            .. FastLaneCode(ws, g, done, reads),
            .. RelatedPairs(
                g.Decisions.Select(d => (d.Id, d.Title + "\n" + g.DecisionText(d))).ToList(),
                data.Lines.Select(l => (Item(l), l.Name.Replace('-', ' ') + "\n" + l.Text)).ToList(),
                Linked(data)),
        ];
    }

    /// <summary>A change as `factory links` takes it: `change:&lt;name&gt;`, with --repo for a target repo's store.</summary>
    static string Item(DecisionLinks.ChangeLine l) => l.Repo is null ? $"change:{l.Name}" : $"--repo {l.Repo} change:{l.Name}";

    /// <summary>Whether a decision and a change name each other on either side.</summary>
    static Func<string, string, bool> Linked(DecisionLinks.Data data) => (decision, change) =>
        data.Lines.Any(l => Item(l) == change && l.Decisions is { } ids && ids.Contains(decision, StringComparer.OrdinalIgnoreCase))
        || (data.Related.TryGetValue(decision, out var entries) && data.Lines.Any(l => Item(l) == change
            && entries.Any(e => string.Equals(e.Name, "change:" + l.Name, StringComparison.OrdinalIgnoreCase))));

    /// <summary>
    /// The score at or above which a pair is listed. Tuned on the toolkit's own
    /// workspace (2026-12-16, 14 decisions, 5 changes): its one real link scored
    /// 0.56 and every unlinked pair 0.13 or less.
    /// </summary>
    public const double Cutoff = 0.15;

    /// <summary>Words too common in any decision or proposal to say what it is about.</summary>
    static readonly HashSet<string> Stop = [.. ("that this with from when what which their there they them then than have been were will would should "
        + "could each into only also more most other some such these those does done make made uses used using about after before same over "
        + "under like your just very where while because through every many much must here").Split(' ')];

    /// <summary>
    /// A decision and a change that do not name each other (<paramref name="linked"/>)
    /// and whose texts overlap strongly, highest score first. The score is the
    /// cosine of their TF-IDF vectors over all the decisions and changes given:
    /// words of four letters or more, task and decision IDs left out, so a word
    /// every text uses counts for nothing and a rare shared word counts most.
    /// </summary>
    public static IEnumerable<Candidate> RelatedPairs(IReadOnlyList<(string Id, string Text)> decisions,
        IReadOnlyList<(string Item, string Text)> changes, Func<string, string, bool> linked, double cutoff = Cutoff)
    {
        var counts = decisions.Select(d => d.Text).Concat(changes.Select(c => c.Text)).Select(Terms).ToList();
        var n = counts.Count;
        var df = counts.SelectMany(c => c.Keys).GroupBy(w => w).ToDictionary(g => g.Key, g => g.Count());
        var vectors = counts.Select(c =>
        {
            var v = c.Where(kv => df[kv.Key] < n).ToDictionary(kv => kv.Key, kv => (1 + Math.Log(kv.Value)) * Math.Log((double)n / df[kv.Key]));
            var norm = Math.Sqrt(v.Values.Sum(x => x * x));
            return norm == 0 ? v : v.ToDictionary(kv => kv.Key, kv => kv.Value / norm);
        }).ToList();

        var pairs = new List<(double Score, string Decision, string Change, List<string> Shared)>();
        for (var i = 0; i < decisions.Count; i++)
            for (var j = 0; j < changes.Count; j++)
            {
                if (linked(decisions[i].Id, changes[j].Item)) continue;
                var (a, b) = (vectors[i], vectors[decisions.Count + j]);
                var shared = a.Keys.Where(b.ContainsKey).Select(w => (w, s: a[w] * b[w])).OrderByDescending(x => x.s).ThenBy(x => x.w, StringComparer.Ordinal).ToList();
                var score = shared.Sum(x => x.s);
                if (score >= cutoff) pairs.Add((score, decisions[i].Id, changes[j].Item, shared.Take(5).Select(x => x.w).ToList()));
            }
        return pairs.OrderByDescending(p => p.Score).ThenBy(p => p.Decision, Comparer<string>.Create(IdOrder.Compare)).ThenBy(p => p.Change, StringComparer.Ordinal)
            .Select(p => new Candidate("possibly-related", [p.Decision, p.Change],
                $"score {p.Score.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}, sharing {string.Join(", ", p.Shared)}; neither names the other: if the change builds the decision, add the Decisions: line and change:<name>"));
    }

    static Dictionary<string, int> Terms(string text) =>
        Word().Matches(Comment().Replace(text.ToLowerInvariant(), ""))
            .Select(m => m.Value).Where(w => w.Length >= 4 && !Stop.Contains(w) && !Id().IsMatch(w))
            .GroupBy(w => w).ToDictionary(g => g.Key, g => g.Count());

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
        var files = new[] { "backlog/tasks", "backlog/completed", "backlog/archive/tasks", "backlog/decisions" }.SelectMany(d => Files(d, "*.md"))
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
                if (name.StartsWith('.') || Skipped.Contains(name) || (dir == ws && name == "backlog")) continue;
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
            .Where(d => !related.TryGetValue(d.Id, out var entries)
                || !entries.Any(e => e.NoChange || e.Name.StartsWith("change:", StringComparison.OrdinalIgnoreCase)))
            .OrderBy(d => d.Id, Comparer<string>.Create(IdOrder.Compare))
            .Select(d => new Candidate("decision-with-no-change", [d.Id],
                $"accepted, and its Related list names no change: add change:<name> for the change that builds it, or a `no change: <why>` bullet"));

    [GeneratedRegex(@"^\s*>\s*\[!question\][-+]?\s*Guess", RegexOptions.IgnoreCase)] private static partial Regex GuessCallout();
    [GeneratedRegex(@"\b[A-Za-z]+-\d+(\.\d+)*\b")] private static partial Regex TaskMention();
    [GeneratedRegex(@"(?<![\w./-])knowledge/[A-Za-z0-9_/-]+(?:\.md)?")] private static partial Regex KnowledgePath();
    [GeneratedRegex(@"\]\(<?([^)\s>]+)>?\)")] private static partial Regex LinkTarget();
    [GeneratedRegex(@"[a-z][a-z0-9]+(?:-[a-z0-9]+)*")] private static partial Regex Word();
    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline)] private static partial Regex Comment();
    [GeneratedRegex(@"^(task|decision)-\d")] private static partial Regex Id();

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
