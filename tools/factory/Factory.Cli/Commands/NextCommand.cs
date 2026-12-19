using System.Globalization;
using Factory.Cli.Backlog;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory next [--label L] [--limit N] [--workspace DIR]`: what to work on.
/// Tasks in progress first (resume these), each with its latest note and what
/// still blocks it; then To Do tasks whose dependencies are all done, by
/// priority; then active changes with every slice done (to archive) and those
/// with no slices yet. For a fresh session and for `continue` (workflow.md §1).
/// Ends with a count of research status warnings, when there are any.
/// </summary>
public static class NextCommand
{
    public static int Run(string[] args, string cwd, Output output)
    {
        string? workspace = null, label = null;
        var limit = 5;
        for (var i = 0; i < args.Length; i++)
        {
            string Value() => i + 1 < args.Length ? args[++i] : throw new FactoryException($"next: {args[i]} needs a value");
            switch (args[i])
            {
                case "--workspace": workspace = Value(); break;
                case "--label": label = Value(); break;
                case "--limit":
                    var v = Value();
                    if (!int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out limit) || limit < 1)
                        throw new FactoryException($"next: --limit must be a whole number of at least 1, not {v}");
                    break;
                default: throw new FactoryException($"next: unknown option {args[i]}");
            }
        }
        var root = Workspace.Resolve("next", workspace, cwd);
        Board board;
        try { board = Board.Load(root); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException("next: reading backlog/ failed");
        }

        var tasks = board.Tasks.Where(t => label is null || t.Labels.Contains(label, StringComparer.OrdinalIgnoreCase)).ToList();
        // Blocked ones last: they cannot be resumed until what they wait on is done.
        var inProgress = tasks.Where(board.InProgress)
            .OrderBy(t => board.OpenDependencies(t).Count > 0).ThenBy(t => t.PriorityRank).ThenByDescending(t => t.Updated, StringComparer.Ordinal).ThenBy(t => t, IdOrder.Instance)
            .ToList();
        var ready = tasks.Where(t => Board.Is(t.Status, board.ToDo) && board.OpenDependencies(t).Count == 0)
            .OrderBy(t => t.PriorityRank).ThenBy(t => t.Ordinal ?? int.MaxValue).ThenBy(t => t, IdOrder.Instance)
            .ToList();
        var scope = label is null ? "" : $" labelled {label}";

        if (inProgress.Count == 0) output.Say($"In progress{scope}: none");
        else
        {
            output.Say($"In progress{scope} ({inProgress.Count}): resume one of these first");
            foreach (var t in inProgress)
            {
                output.Say(Line(t));
                var open = board.OpenDependencies(t);
                if (open.Count > 0) output.Say($"      waits on: {string.Join(", ", open)} (not {board.Done})");
                if (t.Note.Length > 0) output.Say($"      note: {Clip(t.Note, 400)}");
            }
        }
        output.Say("");
        if (ready.Count == 0) output.Say($"Ready to start{scope}: none");
        else
        {
            var shown = ready.Take(limit).ToList();
            output.Say($"Ready to start{scope}, by priority ({ready.Count}{(shown.Count < ready.Count ? $", first {shown.Count}" : "")})");
            foreach (var t in shown) output.Say(Line(t));
        }
        output.Say("");
        Changes(root, board, label, scope, output);
        int research;
        try { research = Okf.ResearchStatus.Check(root, Okf.ResearchStatus.Today()).Count; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { research = 0; }
        if (research > 0)
        {
            output.Say($"Research notes: {research} status warning(s); factory index lists them.");
            output.Say("");
        }
        output.Say("Details: backlog task view <id>. Start one: backlog task edit <id> -s \"In Progress\".");
        return 0;
    }

    /// <summary>
    /// The active changes no open task points at: every slice done, or no slice
    /// yet. With a label, only the change it names, the changes with a slice that
    /// carries it, and those in the store of the repo it names.
    /// </summary>
    static void Changes(string root, Board board, string? label, string scope, Output output)
    {
        var cmp = StringComparer.OrdinalIgnoreCase;
        List<string> finished = [], unsliced = [];
        try
        {
            foreach (var store in LinkCheck.Stores(root))
            {
                var repo = store == root ? null : Path.GetFileName(store);
                foreach (var change in LinkCheck.ActiveChanges(store))
                {
                    if (label is not null && !cmp.Equals(label, change) && !cmp.Equals(label, repo)
                        && !board.Tasks.Any(t => t.Labels.Contains(change, cmp) && t.Labels.Contains(label, cmp))) continue;
                    var slices = LinkCheck.SliceStatuses(change, board.Tasks.Select(t => (t.Status, t.Labels)));
                    if (slices.Count == 0) unsliced.Add($"  {change}{(repo is null ? "" : $"  [{repo}]")}");
                    else if (LinkCheck.AllDone(slices, board.Done))
                        finished.Add($"  {change}: factory tasks-md {change}{(repo is null ? "" : $" --repo {repo}")}, "
                            + $"openspec archive {change}{(repo is null ? "" : $" --store {repo}")}, "
                            + $"then factory relink {change}{(repo is null ? "" : $" --repo {repo}")}");
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException("next: reading openspec/changes/ failed");
        }
        Section($"Changes ready to archive{scope}, all slices {board.Done}", finished);
        Section($"Changes with no slices yet{scope}", unsliced);

        void Section(string title, List<string> lines)
        {
            if (lines.Count == 0) return;
            output.Say($"{title} ({lines.Count})");
            foreach (var l in lines) output.Say(l);
            output.Say("");
        }
    }

    static string Line(BacklogTask t)
    {
        var bits = new List<string>();
        if (t.Priority.Length > 0) bits.Add(t.Priority);
        if (t.Labels.Count > 0) bits.Add(string.Join(", ", t.Labels));
        if (t.AcTotal > 0) bits.Add($"AC {t.AcDone}/{t.AcTotal}");
        return $"  {t.Id,-9} {t.Title}{(bits.Count > 0 ? $"  [{string.Join("; ", bits)}]" : "")}";
    }

    static string Clip(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
}
