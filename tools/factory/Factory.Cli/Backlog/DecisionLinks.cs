using System.Text.RegularExpressions;
using Factory.Cli.Footprints;
using Factory.Cli.Work;

namespace Factory.Cli.Backlog;

/// <summary>
/// A decision and the change that builds it name each other (docs/conventions.md §5.1):
/// the decision's Related list holds `change:&lt;name&gt;`, and the proposal opens
/// What Changes with a `Decisions:` line. This reports (1) either side missing,
/// (2) a `Decisions:` line naming no decision, and (3) a Related entry shaped
/// like an ID that names nothing. Run by `factory index`; changes nothing.
/// </summary>
public static partial class DecisionLinks
{
    /// <summary>
    /// One change and the decisions its `Decisions:` line names; <see cref="Decisions"/>
    /// is null when the proposal has no such line. <see cref="Repo"/> names its
    /// targets/&lt;repo&gt;/ store, null for the workspace's own.
    /// </summary>
    public sealed record ChangeLine(string Name, string? Repo, IReadOnlyList<string>? Decisions);

    /// <summary>
    /// What the decision checks and the link review read: the work graph (with
    /// the board's statuses), each decision's Related list and each change's
    /// `Decisions:` line, in <see cref="WorkGraph.Changes"/> order. Decisions go by their <see cref="Key"/>.
    /// </summary>
    public sealed record Data(WorkGraph Graph, IReadOnlyDictionary<string, IReadOnlyList<RelatedEntry>> Related, IReadOnlyList<ChangeLine> Lines);

    /// <summary>What a decision is called where several boards count: its ID on the workspace's board, `shop's decision-1` on a repo's.</summary>
    public static string Key(WorkDecision d) => Key(d.Repo, d.Id);

    static string Key(string? repo, string id) => repo is null ? id : $"{repo}'s {id}";

    /// <summary>Reads the workspace, or null with no board or when a tool is missing (LinkCheck has said so).</summary>
    public static Data? Load(string ws, ToolReads reads)
    {
        if (!File.Exists(Path.Combine(ws, "backlog", "config.yml"))) return null;
        if (LinkCheck.Find("backlog") is null) return null;
        if (LinkCheck.Stores(ws).Count > 0 && LinkCheck.Find("openspec") is null) return null;
        var graph = WorkLoader.Load(ws, "index", statuses: true, reads: reads);
        var related = graph.Decisions.ToDictionary(Key, graph.DecisionRelated, StringComparer.OrdinalIgnoreCase);
        var renumbered = OldNumbers.Load(ws);
        return new(graph, related, graph.Changes.Select(c => Line(c, ReadProposal(ws, c)))
            .Zip(graph.Changes, (line, c) => OnBoards(line, c.Archived && renumbered.Count > 0 ? Renumbered(line, related, renumbered) : line, related)).ToList());
    }

    /// <summary>
    /// A repo's change with the decisions on that repo's own board by their <see cref="Key"/>. One its board lacks is the
    /// workspace's, and so is one a move gave another number (<paramref name="renumbered"/>).
    /// </summary>
    internal static ChangeLine OnBoards(ChangeLine line, ChangeLine renumbered, IReadOnlyDictionary<string, IReadOnlyList<RelatedEntry>> related) =>
        line.Repo is null || line.Decisions is null ? line : line with
        {
            Decisions = line.Decisions.Zip(renumbered.Decisions!, (id, now) => id == now && related.ContainsKey(Key(line.Repo, id)) ? Key(line.Repo, id) : now).ToList(),
        };

    /// <summary>
    /// An archived change of a repo whose board moved, with the decisions its line names by the numbers they have
    /// now: it was written before `factory footprint` recreated them, and archived changes are not edited.
    /// </summary>
    internal static ChangeLine Renumbered(ChangeLine line, IReadOnlyDictionary<string, IReadOnlyList<RelatedEntry>> related, IReadOnlyList<string[]> record) =>
        line.Repo is null || line.Decisions is null ? line : line with
        {
            Decisions = line.Decisions.Select(id =>
            {
                var now = OldNumbers.Now(record, line.Repo, id).Where(related.ContainsKey).ToList();
                // A change archived after the move may name a new number that is also an old one: its decision names it back.
                return now.Find(n => related[n].Any(e => StringComparer.OrdinalIgnoreCase.Equals(ChangeName(e), line.Name))) ?? now.FirstOrDefault() ?? id;
            }).ToList(),
        };

    static ChangeLine Line(WorkChange c, string? proposal) =>
        new(c.Name, c.Repo, proposal is null ? null : ParseDecisionsLine(proposal));

    /// <summary>Checks the workspace and prints what it finds. Returns the number of problems.</summary>
    public static int Run(string ws, Data data, Output output, bool strict)
    {
        var (graph, related, lines) = data;

        // The changes and specs of a repo at specs are in its checkout, which the workspace does not read.
        var repos = Repos.Registered(ws);
        var (owners, atSpecs) = (new ItemOwners(repos.Select(r => r.Id)), repos.Where(r => r.Footprint == "specs").Select(r => r.Id).ToHashSet());
        var unread = graph.Decisions.Where(d => owners.OfDecision(d.Title, d.Repo).Repos.Any(atSpecs.Contains)).Select(Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var checkable = related.ToDictionary(r => r.Key, r => unread.Contains(r.Key) ? r.Value.Where(e => !Prefixed().IsMatch(e.Name.Trim())).ToList() : r.Value);

        // An archived decision is on no list, but a line that names it names something: one that moved to a repo's own board.
        lines = lines.Select(l => l.Decisions is null ? l : l with { Decisions = l.Decisions.Where(d => related.ContainsKey(d) || !(Archived(ws, d) || (graph.TargetBoards.Contains(l.Repo ?? "") && Archived(WorkLoader.StoreOf(ws, l.Repo), d)))).ToList() }).ToList();
        var problems = Check(related, lines).Concat(graph.Decisions.GroupBy(d => d.Repo).SelectMany(b =>
            Dangling(b.ToDictionary(Key, d => checkable[Key(d)], StringComparer.OrdinalIgnoreCase), q => Exists(ws, graph, q, b.Key)))).ToList();
        foreach (var p in problems)
            if (strict) output.Bad("links: " + p); else output.Warn("links: " + p);
        if (problems.Count == 0 && graph.Decisions.Count > 0)
            output.Ok($"links: {graph.Decisions.Count} decision(s) and their changes name each other");
        return problems.Count;
    }

    /// <summary>
    /// Whether <paramref name="query"/> names an item of the workspace, as written on the board of <paramref name="repo"/>
    /// (null: the workspace's, or a doc), where an ID is that board's; a task's prefix also names a repo's board from the workspace.
    /// </summary>
    public static bool Exists(string ws, WorkGraph graph, string query, string? repo = null) =>
        graph.Find(query).Any(i => i.Kind is not (ItemKind.Task or ItemKind.Decision) || i.Repo == repo || (repo is null && i.Kind == ItemKind.Task))
        // Archived tasks and decisions are not listed, but their IDs are still taken.
        || Archived(WorkLoader.StoreOf(ws, repo), query) || (repo is null && !IsDecision(query) && graph.TargetBoards.Any(b => Archived(WorkLoader.StoreOf(ws, b), query)));

    static bool Archived(string ws, string id) => IsTaskOrDecision(id)
        && Machine.RunSplit(LinkCheck.Find("backlog")!, ws, [DecisionId().IsMatch(id) ? "decision" : "task", "view", id, "--plain"]).Code == 0;

    /// <summary>Whether <paramref name="name"/> is shaped like a task or decision ID.</summary>
    public static bool IsTaskOrDecision(string name) => TaskId().IsMatch(name) || DecisionId().IsMatch(name);

    /// <summary>Whether <paramref name="name"/> is shaped like a decision's ID.</summary>
    public static bool IsDecision(string name) => DecisionId().IsMatch(name);

    /// <summary>
    /// A change's proposal.md, or null. No command shows an archived change or
    /// a proposal's text, so this reads the file (docs/conventions.md §5.2).
    /// </summary>
    static string? ReadProposal(string ws, WorkChange c)
    {
        var store = WorkLoader.StoreOf(ws, c.Repo);
        var file = c.Archived && c.Folder is not null
            ? Path.Combine(store, "openspec", "changes", "archive", c.Folder, "proposal.md")
            : Path.Combine(store, "openspec", "changes", c.Name, "proposal.md");
        return File.Exists(file) ? File.ReadAllText(file) : null;
    }

    /// <summary>
    /// The decision IDs on the `Decisions:` line that opens a proposal's What
    /// Changes section; empty for `Decisions: none`, null when the line is missing.
    /// </summary>
    public static List<string>? ParseDecisionsLine(string proposal)
    {
        var inside = false;
        foreach (var raw in proposal.Split('\n'))
        {
            var line = raw.Trim();
            if (WhatChanges().IsMatch(line)) { inside = true; continue; }
            if (!inside || line.Length == 0) continue;
            if (DecisionsLine().Match(line) is not { Success: true } m) return null;
            // The line may go on with a sentence: `Decisions: none. This change ...`.
            var ids = SentenceEnd().Split(m.Groups[1].Value, 2)[0].Split(',')
                .Select(x => MarkdownLink().Replace(x.Trim(), "$1").Trim().TrimEnd('.').Trim('`', '*', ' '))
                .Where(x => x.Length > 0).ToList();
            return ids is [var only] && only.Equals("none", StringComparison.OrdinalIgnoreCase) ? [] : ids;
        }
        return null;
    }

    /// <summary>Either side of a decision-change link missing, and decisions that do not exist, as messages in a stable order.</summary>
    public static List<string> Check(IReadOnlyDictionary<string, IReadOnlyList<RelatedEntry>> related, IReadOnlyList<ChangeLine> changes)
    {
        var cmp = StringComparer.OrdinalIgnoreCase;
        var problems = new List<string>();
        var withLine = changes.Where(c => c.Decisions is not null)
            .DistinctBy(c => (c.Name.ToLowerInvariant(), c.Repo?.ToLowerInvariant(), string.Join(',', c.Decisions!).ToLowerInvariant()))
            .OrderBy(c => c.Name, StringComparer.Ordinal).ThenBy(c => c.Repo, StringComparer.Ordinal).ToList();

        foreach (var c in withLine)
            foreach (var id in c.Decisions!)
            {
                var decision = related.Keys.FirstOrDefault(k => cmp.Equals(k, id));
                if (decision is null)
                    problems.Add($"{Change(c)}'s Decisions: line names {id}, which does not exist");
                else if (!related[decision].Any(e => cmp.Equals(ChangeName(e), c.Name)))
                    problems.Add($"{Change(c)} builds {decision} (its Decisions: line) but {decision}'s Related list does not name change:{c.Name}");
            }

        foreach (var (decision, entries) in related.OrderBy(kv => kv.Key, Comparer<string>.Create(IdOrder.Compare)))
            foreach (var name in entries.Select(ChangeName).OfType<string>().Distinct(cmp))
            {
                var lines = withLine.Where(c => cmp.Equals(c.Name, name)).ToList();
                if (lines.Count > 0 && !lines.Any(c => c.Decisions!.Contains(decision, cmp)))
                    problems.Add($"{decision}'s Related list names change:{name} but {Change(lines[0])}'s Decisions: line does not name {decision}");
            }
        return problems;
    }

    /// <summary>Related entries shaped like an ID that <paramref name="exists"/> finds nothing for, as messages.</summary>
    public static List<string> Dangling(IReadOnlyDictionary<string, IReadOnlyList<RelatedEntry>> related, Func<string, bool> exists) =>
        related.OrderBy(kv => kv.Key, Comparer<string>.Create(IdOrder.Compare))
            .SelectMany(kv => kv.Value.Select(e => (Decision: kv.Key, Entry: e, Query: Checkable(e))))
            .Where(x => x.Query is not null && !exists(x.Query))
            .Select(x => $"{x.Decision}'s Related list has {x.Entry.Name}, which names nothing in the workspace")
            .ToList();

    /// <summary>
    /// What to look up for an entry shaped like an ID (a task or decision ID,
    /// `change:`, `spec:` or a knowledge/ path, as its text or a link's target),
    /// or null for anything else: free text, URLs, repo names, `groma:` references.
    /// </summary>
    public static string? Checkable(RelatedEntry e)
    {
        var name = e.Name.Trim();
        if (IsTaskOrDecision(name)) return name;
        if (Prefixed().IsMatch(name)) return name;
        if (name.StartsWith("knowledge/", StringComparison.Ordinal) && WorkGraph.DocId(name) is { } id) return "doc:" + id;
        if (e.Target is { } t && t.Replace('\\', '/').TrimStart('.', '/').StartsWith("knowledge/", StringComparison.Ordinal)
            && WorkGraph.DocId(t.TrimStart('.', '/')) is { } tid) return "doc:" + tid;
        return null;
    }

    /// <summary>The change a Related entry names with `change:&lt;name&gt;`, or null.</summary>
    static string? ChangeName(RelatedEntry e) =>
        e.Name.StartsWith("change:", StringComparison.OrdinalIgnoreCase) && e.Name.Length > 7 ? e.Name[7..] : null;

    static string Change(ChangeLine c) => c.Repo is null ? $"change {c.Name}" : $"change {c.Name} (targets/{c.Repo})";

    [GeneratedRegex(@"^#{1,6}\s+What Changes\s*$", RegexOptions.IgnoreCase)] private static partial Regex WhatChanges();
    [GeneratedRegex(@"^\**Decisions:\**\s*(.*)$", RegexOptions.IgnoreCase)] private static partial Regex DecisionsLine();
    [GeneratedRegex(@"\[([^\]]+)\]\([^)]*\)")] private static partial Regex MarkdownLink();
    [GeneratedRegex(@"\.(\s|$)")] private static partial Regex SentenceEnd();
    [GeneratedRegex(@"^[A-Za-z]+-\d+(\.\d+)*$")] private static partial Regex TaskId();
    [GeneratedRegex(@"^decision-\d+$", RegexOptions.IgnoreCase)] private static partial Regex DecisionId();
    [GeneratedRegex(@"^(change|spec):\S+$", RegexOptions.IgnoreCase)] private static partial Regex Prefixed();
}
