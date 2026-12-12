using System.Globalization;
using Factory.Cli.Backlog;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory next [--label L] [--limit N] [--workspace DIR]`: what to work on.
/// Tasks in progress first (resume these), each with its latest note and what
/// still blocks it; then To Do tasks whose dependencies are all done, by
/// priority. For a fresh session and for `continue` (workflow.md §1).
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
        output.Say("Details: backlog task view <id>. Start one: backlog task edit <id> -s \"In Progress\".");
        return 0;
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

    /// <summary>TASK-6.7 after TASK-6 and before TASK-10: prefix, then each number.</summary>
    sealed class IdOrder : IComparer<BacklogTask>
    {
        public static readonly IdOrder Instance = new();

        public int Compare(BacklogTask? a, BacklogTask? b)
        {
            var (pa, na) = Split(a?.Id ?? "");
            var (pb, nb) = Split(b?.Id ?? "");
            var c = string.Compare(pa, pb, StringComparison.OrdinalIgnoreCase);
            if (c != 0) return c;
            for (var i = 0; i < Math.Min(na.Length, nb.Length); i++)
                if (na[i] != nb[i]) return na[i].CompareTo(nb[i]);
            return na.Length.CompareTo(nb.Length);
        }

        static (string Prefix, long[] Numbers) Split(string id)
        {
            var dash = id.LastIndexOf('-');
            var prefix = dash >= 0 ? id[..dash] : "";
            var nums = id[(dash + 1)..].Split('.')
                .Select(p => long.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : long.MaxValue).ToArray();
            return (prefix, nums);
        }
    }
}
