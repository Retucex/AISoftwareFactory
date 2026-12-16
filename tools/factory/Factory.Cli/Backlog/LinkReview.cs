using System.Text.Encodings.Web;
using System.Text.Json;
using Factory.Cli.Work;

namespace Factory.Cli.Backlog;

/// <summary>
/// `factory index --review`: items that may be missing a link or be out of
/// date. Spotting these takes judgement, so they are candidates, never
/// failures: a person or agent checks each one, then adds the link, records
/// `no change:`, settles the guess, or leaves it. Each kind is a pure function,
/// rows in, candidates out. Changes nothing.
/// </summary>
public static class LinkReview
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
    public static List<Candidate> Candidates(string ws, DecisionLinks.Data data)
    {
        var g = data.Graph;
        var done = g.TaskStatuses.Count > 0 ? g.TaskStatuses[^1] : "Done";
        return [
            .. DecisionsWithNoChange(g.Decisions, data.Related),
            .. DecisionTasksWithNoDecision(g.Tasks, done, data.Related),
            .. ProposalsWithNoLine(data.Lines, g.Changes),
        ];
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
