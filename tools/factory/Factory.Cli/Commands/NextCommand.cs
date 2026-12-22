using System.Globalization;
using Factory.Cli.Backlog;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory next [--label L] [--limit N] [--workspace DIR]`: what to work on.
/// Tasks in progress first (resume these), each with its latest note and what
/// still blocks it; then To Do tasks whose dependencies are all done, by
/// priority; then active changes with every slice done (to archive) and those
/// with no slices yet. For a fresh session and for `continue` (workflow.md §1).
/// Ends with a count of research status warnings, when there are any. A
/// workspace's list takes in the boards of its repos at footprint full, and the
/// changes in the checkouts of those at specs and full. In a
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

    /// <summary>A board that was read, and the folder backlog finds it from. <paramref name="Repo"/> names the repo whose own board it is (null: the workspace's).</summary>
    sealed record Source(string Folder, string? Repo, Board Board)
    {
        public string Name => Repo ?? "workspace";
    }

    /// <summary>A task to show, with what still blocks it on its own board.</summary>
    sealed record TaskItem(BacklogTask Task, List<string> WaitsOn, Source From);

    /// <summary>A change to show. <paramref name="RunIn"/>: the checkout that holds it, where its commands run (null: they run from here).</summary>
    sealed record ChangeItem(string Name, string? Repo, string? RunIn);

    /// <summary>
    /// What was read, in the order it is shown. <paramref name="Boards"/> starts with the board of the place itself.
    /// <paramref name="Skipped"/>: a line for each repo that could not be read.
    /// </summary>
    sealed record Work(List<Source> Boards, List<string> Skipped, List<TaskItem> InProgress, List<TaskItem> Ready, List<ChangeItem> Finished, List<ChangeItem> Unsliced, int Research);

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
        Source own;
        try { own = new Source(place.BoardDir, place.Shared ? null : place.Repo, Board.Load(place.BoardDir)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException("next: reading backlog/ failed");
        }
        List<Source> boards = [own];
        List<string> skipped = [];
        var tasks = Tasks(own, place.Shared ? place.Repo : null, label);
        // In the repo the label names, every change is that repo's.
        var (finished, unsliced) = Changes(place.Stores, own.Board, Board.Is(label ?? "", place.Repo ?? "") ? null : label);
        if (place.Repo is null)
        {
            foreach (var repo in FromRepos(place.BoardDir, own.Board, label))
            {
                if (repo.Skipped is not null) skipped.Add(repo.Skipped);
                if (repo.Board is not null) boards.Add(repo.Board);
                tasks.AddRange(repo.Tasks);
                finished.AddRange(repo.Finished);
                unsliced.AddRange(repo.Unsliced);
            }
        }

        // Blocked ones last: they cannot be resumed until what they wait on is done.
        var inProgress = tasks.Where(i => i.From.Board.InProgress(i.Task))
            .OrderBy(i => i.WaitsOn.Count > 0).ThenBy(i => i.Task.PriorityRank).ThenByDescending(i => i.Task.Updated, StringComparer.Ordinal).ThenBy(i => i.Task, IdOrder.Instance)
            .ToList();
        var ready = tasks.Where(i => Board.Is(i.Task.Status, i.From.Board.ToDo) && i.WaitsOn.Count == 0)
            .OrderBy(i => i.Task.PriorityRank).ThenBy(i => i.Task.Ordinal ?? int.MaxValue).ThenBy(i => i.Task, IdOrder.Instance)
            .ToList();
        return new Work(boards, skipped, inProgress, ready, finished, unsliced, place.Repo is null ? Research(place.BoardDir) : 0);
    }

    /// <summary>
    /// The tasks of one board that carry <paramref name="repo"/> and <paramref name="label"/> (null: any). The name of
    /// the repo whose work this is selects all of it: a repo's own board may not repeat the name on each task.
    /// </summary>
    static List<TaskItem> Tasks(Source from, string? repo, string? label)
    {
        var cmp = StringComparer.OrdinalIgnoreCase;
        if (label is not null && cmp.Equals(label, from.Repo)) label = null;
        return from.Board.Tasks
            .Where(t => repo is null || t.Labels.Contains(repo, cmp))
            .Where(t => label is null || t.Labels.Contains(label, cmp))
            .Select(t => new TaskItem(t, from.Board.OpenDependencies(t), from)).ToList();
    }

    /// <summary>What a registered repo adds to the workspace's list: its own board (at full), its changes, and why any of it is missing.</summary>
    sealed record RepoWork(Source? Board, List<TaskItem> Tasks, List<ChangeItem> Finished, List<ChangeItem> Unsliced, string? Skipped);

    /// <summary>
    /// The work each repo at specs or full holds itself, from the checkout recorded on this machine. At specs the
    /// slices of its changes are on the workspace's board, <paramref name="shared"/>; at full they are on its own.
    /// A repo that is the workspace itself is left out: its board and changes are the workspace's.
    /// </summary>
    static List<RepoWork> FromRepos(string ws, Board shared, string? label)
    {
        var repos = Repos.Registered(ws).Where(r => r.Footprint is "specs" or "full").ToList();
        if (repos.Count == 0) return [];
        var self = Repos.Origin(ws) is { } o && Paths.Real(o.Top) == Paths.Real(ws) ? Repos.NormalizeUrl(o.Url) : null;
        // Each takes git calls and reads of its files, so they run side by side.
        var reads = repos.Where(r => self is null || Repos.NormalizeUrl(r.Url) != self).Select(r => Task.Run(() => One(r))).ToArray();
        return reads.Select(t => t.GetAwaiter().GetResult()).OfType<RepoWork>().ToList();

        RepoWork? One(Repos.RepoDoc doc)
        {
            if (Repos.Checkout(ws, doc) is not { } top)
                return new RepoWork(null, [], [], [], $"Skipped {doc.Id}: this machine has no checkout of it recorded; run: factory map <path to its checkout>");
            if (top == ws) return null;
            Source? own = null;
            List<TaskItem> tasks = [];
            if (doc.Footprint == "full")
            {
                try
                {
                    own = new Source(top, doc.Id, Board.Load(top));
                    tasks = Tasks(own, null, label);
                }
                // ArgumentException: two of its tasks have the same ID.
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or FactoryException or ArgumentException)
                {
                    // Without its board, nothing says which of its changes are sliced or done.
                    return new RepoWork(null, [], [], [], $"Skipped {doc.Id}: its board could not be read ({Path.Combine(top, "backlog")})");
                }
            }
            try
            {
                var (finished, unsliced) = Changes([new Store(top, doc.Id)], own?.Board ?? shared, label, runIn: top);
                return new RepoWork(own, tasks, finished, unsliced, null);
            }
            catch (FactoryException)
            {
                return new RepoWork(own, tasks, [], [], $"Skipped the changes of {doc.Id}: they could not be read ({Path.Combine(top, "openspec", "changes")})");
            }
        }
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
    static (List<ChangeItem> Finished, List<ChangeItem> Unsliced) Changes(List<Store> stores, Board board, string? label, string? runIn = null)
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
                    if (slices.Count == 0) unsliced.Add(new ChangeItem(change, repo, runIn));
                    else if (LinkCheck.AllDone(slices, board.Done)) finished.Add(new ChangeItem(change, repo, runIn));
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
        var shown = work.Ready.Take(limit).ToList();
        // The folders to run backlog in, once a task listed is on a repo's own board.
        var listed = work.InProgress.Concat(shown).Select(i => i.From).ToHashSet();
        var folders = listed.Any(b => b.Repo is not null) ? work.Boards.Where(listed.Contains).ToList() : [];
        if (place.Fallback)
        {
            output.Say($"Not in a repo, so this is the default workspace: {place.BoardDir}. Run the commands below there"
                + (folders.Count > 0 || work.Finished.Any(c => c.RunIn is not null) ? ", unless another folder is given." : "."));
            output.Say("");
        }

        if (work.InProgress.Count == 0) output.Say($"In progress{scope}: none");
        else
        {
            output.Say($"In progress{scope} ({work.InProgress.Count}): resume one of these first");
            foreach (var i in work.InProgress)
            {
                output.Say(Line(i, mark: place.Repo is null));
                if (i.WaitsOn.Count > 0) output.Say($"      waits on: {string.Join(", ", i.WaitsOn)} (not {i.From.Board.Done})");
                if (i.Task.Note.Length > 0) output.Say($"      note: {Clip(i.Task.Note, 400)}");
            }
        }
        output.Say("");
        if (work.Ready.Count == 0) output.Say($"Ready to start{scope}: none");
        else
        {
            output.Say($"Ready to start{scope}, by priority ({work.Ready.Count}{(shown.Count < work.Ready.Count ? $", first {shown.Count}" : "")})");
            foreach (var i in shown) output.Say(Line(i, mark: place.Repo is null));
            if (work.Boards.Count > 1 && shown.Count < work.Ready.Count)
                output.Say("  Ready by repo: " + string.Join(", ", work.Boards
                    .Select(b => (b.Name, Count: work.Ready.Count(i => i.From == b))).Where(b => b.Count > 0).Select(b => $"{b.Name} {b.Count}")));
        }
        output.Say("");
        Section($"Changes ready to archive{scope}, all slices {work.Boards[0].Board.Done}", work.Finished.Select(Archive).ToList());
        Section($"Changes with no slices yet{scope}", work.Unsliced.Select(c => $"  {c.Name}{(c.Repo is null ? "" : $"  [{c.Repo}]")}").ToList());
        if (work.Research > 0)
        {
            output.Say($"Research notes: {work.Research} status warning(s); factory index lists them.");
            output.Say("");
        }
        foreach (var s in work.Skipped) output.Say(s);
        if (work.Skipped.Count > 0) output.Say("");
        // In a repo whose tasks are on the workspace's board, backlog finds them only from the workspace.
        output.Say($"Details{(place.Shared ? $", in {place.BoardDir}" : "")}: backlog task view <id>. Start one: backlog task edit <id> -s \"In Progress\"."
            + (folders.Count > 0 ? " Run them in the folder of the task's board:" : ""));
        foreach (var b in folders) output.Say($"  {b.Name}: {b.Folder}");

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
        // In its own checkout a repo's change needs no option: each command finds the repo's store from there.
        if (c.RunIn is not null)
            return $"  {c.Name}  [{c.Repo}]: in {c.RunIn}: factory tasks-md {c.Name}, openspec archive {c.Name}, then factory relink {c.Name}";
        var (repo, store) = c.Repo is null ? ("", "") : ($" --repo {c.Repo}", $" --store {c.Repo}");
        return $"  {c.Name}: factory tasks-md {c.Name}{repo}, openspec archive {c.Name}{store}, then factory relink {c.Name}{repo}";
    }

    static string Line(TaskItem item, bool mark)
    {
        var t = item.Task;
        // IDs can be the same on two boards, so one from a repo's own board has the repo's name beside it.
        var id = mark && item.From.Repo is { } repo ? $"{t.Id} ({repo})" : t.Id;
        var bits = new List<string>();
        if (t.Priority.Length > 0) bits.Add(t.Priority);
        if (t.Labels.Count > 0) bits.Add(string.Join(", ", t.Labels));
        if (t.AcTotal > 0) bits.Add($"AC {t.AcDone}/{t.AcTotal}");
        return $"  {id,-9} {t.Title}{(bits.Count > 0 ? $"  [{string.Join("; ", bits)}]" : "")}";
    }

    static string Clip(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";
}
