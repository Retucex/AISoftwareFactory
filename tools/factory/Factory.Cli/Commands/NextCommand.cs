using System.Globalization;
using Factory.Cli.Backlog;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory next [--label L] [--limit N] [--workspace DIR]`: what to work on.
/// Tasks in progress first (resume these), each with its latest note and what
/// still blocks it; then To Do tasks whose dependencies are all done, by
/// priority; then active changes with every slice done (to archive) and those
/// with no slices yet. For a fresh session and for `continue` (workflow.md §1).
/// Ends with a count of research status warnings, when there are any. In a
/// registered repo it covers that repo's work only; outside any repo, the
/// default workspace.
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
        var place = Locate(workspace, cwd);
        Print(place, Read(place, label), label, limit, output);
        return 0;
    }

    /// <summary>A folder with an openspec/ of active changes; <paramref name="Repo"/> names the repo of a targets/ store.</summary>
    sealed record Store(string Folder, string? Repo);

    /// <summary>
    /// What next covers from where it runs. <paramref name="BoardDir"/> holds the board. <paramref name="Repo"/> is
    /// the one repo covered (null: the whole workspace), and <paramref name="Shared"/> says that the board is the
    /// workspace's, where that repo's tasks are those labelled with its name. <paramref name="Fallback"/>: the
    /// default workspace, used because the folder is in no repo.
    /// </summary>
    sealed record Place(string BoardDir, List<Store> Stores, string? Repo = null, bool Shared = false, bool Fallback = false);

    /// <summary>A task to show, with what still blocks it on its own board.</summary>
    sealed record TaskItem(BacklogTask Task, List<string> WaitsOn);

    sealed record ChangeItem(string Name, string? Repo);

    /// <summary>What was read, in the order it is shown. <paramref name="Done"/> is the board's last status.</summary>
    sealed record Work(string Done, List<TaskItem> InProgress, List<TaskItem> Ready, List<ChangeItem> Finished, List<ChangeItem> Unsliced, int Research);

    /// <summary>
    /// --workspace or a factory.yml here or above gives the workspace; else a registered repo gives its own
    /// work, read from this checkout; outside any repo it is the machine's default workspace (decision-5:
    /// fine to read from, never to write to unasked).
    /// </summary>
    static Place Locate(string? given, string cwd)
    {
        if (!string.IsNullOrEmpty(given) || Toolkit.FindUp(cwd, Workspace.ConfigFile) is not null)
            return Whole(Workspace.Resolve("next", given, cwd));
        if (Repos.Top(cwd) is not { } top)
        {
            if (Machine.Workspaces() is not [var first, ..])
                throw new FactoryException("next: no workspace is listed on this machine; make one with: factory init <folder>");
            return Whole(Workspace.Resolve("next", first, cwd)) with { Fallback = true };
        }
        if (Repos.OriginUrl(top) is not { } url || Repos.Find(url) is not { } reg)
            throw new FactoryException($"next: no workspace on this machine registers {top}; add it with: factory register {top}");
        var id = Path.GetFileNameWithoutExtension(reg.Doc);
        return reg.Footprint switch
        {
            "full" => new Place(top, [new Store(top, null)], id),
            "specs" => new Place(reg.Workspace, [new Store(top, null)], id, Shared: true),
            _ => new Place(reg.Workspace, [new Store(Path.Combine(reg.Workspace, "targets", id), id)], id, Shared: true),
        };

        static Place Whole(string root) =>
            new(root, LinkCheck.Stores(root).Select(s => new Store(s, s == root ? null : Path.GetFileName(s))).ToList());
    }

    static Work Read(Place place, string? label)
    {
        var cmp = StringComparer.OrdinalIgnoreCase;
        // The repo's own name selects all of its work: its own board may not repeat the name on each task.
        if (cmp.Equals(label, place.Repo)) label = null;
        Board board;
        try { board = Board.Load(place.BoardDir); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException("next: reading backlog/ failed");
        }

        var tasks = board.Tasks
            .Where(t => !place.Shared || t.Labels.Contains(place.Repo!, cmp))
            .Where(t => label is null || t.Labels.Contains(label, cmp))
            .Select(t => new TaskItem(t, board.OpenDependencies(t))).ToList();
        // Blocked ones last: they cannot be resumed until what they wait on is done.
        var inProgress = tasks.Where(i => board.InProgress(i.Task))
            .OrderBy(i => i.WaitsOn.Count > 0).ThenBy(i => i.Task.PriorityRank).ThenByDescending(i => i.Task.Updated, StringComparer.Ordinal).ThenBy(i => i.Task, IdOrder.Instance)
            .ToList();
        var ready = tasks.Where(i => Board.Is(i.Task.Status, board.ToDo) && i.WaitsOn.Count == 0)
            .OrderBy(i => i.Task.PriorityRank).ThenBy(i => i.Task.Ordinal ?? int.MaxValue).ThenBy(i => i.Task, IdOrder.Instance)
            .ToList();
        var (finished, unsliced) = Changes(place.Stores, board, label);
        return new Work(board.Done, inProgress, ready, finished, unsliced, place.Repo is null ? Research(place.BoardDir) : 0);
    }

    static int Research(string root)
    {
        try { return Okf.ResearchStatus.Check(root, Okf.ResearchStatus.Today()).Count; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return 0; }
    }

    /// <summary>
    /// The active changes no open task points at: every slice done, or no slice
    /// yet. With a label, only the change it names, the changes with a slice that
    /// carries it, and those in the store of the repo it names.
    /// </summary>
    static (List<ChangeItem> Finished, List<ChangeItem> Unsliced) Changes(List<Store> stores, Board board, string? label)
    {
        var cmp = StringComparer.OrdinalIgnoreCase;
        List<ChangeItem> finished = [], unsliced = [];
        try
        {
            foreach (var (folder, repo) in stores)
            {
                foreach (var change in LinkCheck.ActiveChanges(folder))
                {
                    if (label is not null && !cmp.Equals(label, change) && !cmp.Equals(label, repo)
                        && !board.Tasks.Any(t => t.Labels.Contains(change, cmp) && t.Labels.Contains(label, cmp))) continue;
                    var slices = LinkCheck.SliceStatuses(change, board.Tasks.Select(t => (t.Status, t.Labels)));
                    if (slices.Count == 0) unsliced.Add(new ChangeItem(change, repo));
                    else if (LinkCheck.AllDone(slices, board.Done)) finished.Add(new ChangeItem(change, repo));
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException("next: reading openspec/changes/ failed");
        }
        return (finished, unsliced);
    }

    static void Print(Place place, Work work, string? label, int limit, Output output)
    {
        var scope = (place.Repo is null ? "" : $" in {place.Repo}") + (label is null ? "" : $" labelled {label}");
        if (place.Fallback)
        {
            output.Say($"Not in a repo, so this is the default workspace: {place.BoardDir}. Run the commands below there.");
            output.Say("");
        }

        if (work.InProgress.Count == 0) output.Say($"In progress{scope}: none");
        else
        {
            output.Say($"In progress{scope} ({work.InProgress.Count}): resume one of these first");
            foreach (var (t, waitsOn) in work.InProgress)
            {
                output.Say(Line(t));
                if (waitsOn.Count > 0) output.Say($"      waits on: {string.Join(", ", waitsOn)} (not {work.Done})");
                if (t.Note.Length > 0) output.Say($"      note: {Clip(t.Note, 400)}");
            }
        }
        output.Say("");
        if (work.Ready.Count == 0) output.Say($"Ready to start{scope}: none");
        else
        {
            var shown = work.Ready.Take(limit).ToList();
            output.Say($"Ready to start{scope}, by priority ({work.Ready.Count}{(shown.Count < work.Ready.Count ? $", first {shown.Count}" : "")})");
            foreach (var i in shown) output.Say(Line(i.Task));
        }
        output.Say("");
        Section($"Changes ready to archive{scope}, all slices {work.Done}", work.Finished.Select(Archive).ToList());
        Section($"Changes with no slices yet{scope}", work.Unsliced.Select(c => $"  {c.Name}{(c.Repo is null ? "" : $"  [{c.Repo}]")}").ToList());
        if (work.Research > 0)
        {
            output.Say($"Research notes: {work.Research} status warning(s); factory index lists them.");
            output.Say("");
        }
        // In a repo whose tasks are on the workspace's board, backlog finds them only from the workspace.
        output.Say($"Details{(place.Shared ? $", in {place.BoardDir}" : "")}: backlog task view <id>. Start one: backlog task edit <id> -s \"In Progress\".");

        void Section(string title, List<string> lines)
        {
            if (lines.Count == 0) return;
            output.Say($"{title} ({lines.Count})");
            foreach (var l in lines) output.Say(l);
            output.Say("");
        }
    }

    static string Archive(ChangeItem c)
    {
        var (repo, store) = c.Repo is null ? ("", "") : ($" --repo {c.Repo}", $" --store {c.Repo}");
        return $"  {c.Name}: factory tasks-md {c.Name}{repo}, openspec archive {c.Name}{store}, then factory relink {c.Name}{repo}";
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
