using System.Globalization;
using Factory.Cli.Backlog;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory next [--all] [--label L] [--limit N] [--workspace DIR]`: what to work on.
/// Tasks in progress first (resume these), each with its latest note and what
/// still blocks it; then To Do tasks whose dependencies are all done, by
/// priority; then active changes with every slice done (to archive) and those
/// with no slices yet. For a fresh session and for `continue` (workflow.md §1).
/// Ends with a count of research status warnings, when there are any. A
/// workspace's list takes in the board of each of its repos (<see cref="Repos.TargetBoard(string, Repos.RepoDoc)"/>, at full the one in its checkout), and the
/// changes in the checkouts of those at specs and full. In a
/// registered repo it covers that repo's work only and ends with the number of
/// tasks ready in the workspace's other repos and of its ready global tasks, which --all lists; outside any repo, the
/// workspace the folder resolves to (<see cref="Workspace.Outside"/>).
/// </summary>
public static class NextCommand
{
    public static int Run(string[] args, string cwd, Output output)
    {
        string? workspace = null, label = null;
        var all = false;
        var limit = 5;
        for (var i = 0; i < args.Length; i++)
        {
            string Value() => i + 1 < args.Length ? args[++i] : throw new FactoryException($"next: {args[i]} needs a value");
            switch (args[i])
            {
                case "--workspace": workspace = Value(); break;
                case "--all": all = true; break;
                case "--label": label = Value(); break;
                case "--limit":
                    var v = Value();
                    if (!int.TryParse(v, NumberStyles.None, CultureInfo.InvariantCulture, out limit) || limit < 1)
                        throw new FactoryException($"next: --limit must be a whole number of at least 1, not {v}");
                    break;
                default: throw new FactoryException($"next: unknown option {args[i]}");
            }
        }
        var place = Locate(workspace, all, cwd);
        Print(place, Read(place, label), label, limit, output);
        return 0;
    }

    /// <summary>A folder with an openspec/ of active changes; <paramref name="Repo"/> names the repo of a targets/ store.</summary>
    sealed record Store(string Folder, string? Repo);

    /// <summary>
    /// What next covers from where it runs. <paramref name="BoardDir"/> holds the board. <paramref name="Repo"/> is
    /// the one repo covered (null: the whole workspace), and <paramref name="Shared"/> says that the board is the
    /// workspace's, where that repo's tasks are those labelled with its name; its own board, if it has one there, is in
    /// <paramref name="Target"/>. <paramref name="Message"/>: which
    /// workspace this is, said when next runs outside it.
    /// </summary>
    sealed record Place(string Workspace, string BoardDir, List<Store> Stores, string? Repo = null, bool Shared = false, string? Message = null, string? Target = null);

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
    /// <paramref name="Skipped"/>: a line for each repo that could not be read. <paramref name="Elsewhere"/>: in a
    /// registered repo, the tasks ready in the rest of the workspace.
    /// </summary>
    sealed record Work(List<Source> Boards, List<string> Skipped, List<TaskItem> InProgress, List<TaskItem> Ready, List<ChangeItem> Finished, List<ChangeItem> Unsliced, int Research, OtherReady Elsewhere);

    /// <summary>How many tasks are ready outside the repo next covers: in the workspace's other repos, and global ones.</summary>
    readonly record struct OtherReady(int InRepos, int Global);

    /// <summary>
    /// --workspace or a factory.yml here or above gives the workspace; else a registered repo gives its own
    /// work, read from this checkout, or with --all its whole workspace; outside any repo it is the workspace the folder resolves to (decision-23).
    /// </summary>
    static Place Locate(string? given, bool all, string cwd)
    {
        if (!string.IsNullOrEmpty(given) || Toolkit.FindUp(cwd, Workspace.ConfigFile) is not null)
            return Whole(Workspace.Resolve("next", given, cwd));
        if (Repos.Here(cwd) is not { } here)
        {
            var found = Workspace.Locate("next", null, cwd);
            return Whole(found.Root) with { Message = found.Message };
        }
        if (Repos.Find(here) is not { } reg) throw new FactoryException(Repos.NotRegistered("next", here));
        if (all) return Whole(reg.Workspace) with { Message = $"The whole workspace: {reg.Workspace}." };
        var (top, id) = (here.Top, reg.Id);
        var target = Repos.TargetBoard(reg.Workspace, id, reg.Footprint);
        return reg.Footprint switch
        {
            "full" => new Place(reg.Workspace, top, [new Store(top, null)], id),
            "specs" => new Place(reg.Workspace, reg.Workspace, [new Store(top, null)], id, Shared: true, Target: target),
            _ => new Place(reg.Workspace, reg.Workspace, [new Store(Path.Combine(reg.Workspace, "targets", id), id)], id, Shared: true, Target: target),
        };

        static Place Whole(string root) =>
            new(root, root, LinkCheck.Stores(root).Select(s => new Store(s, s == root ? null : Path.GetFileName(s))).ToList());
    }

    static Work Read(Place place, string? label)
    {
        // The board of a repo at full is not the workspace's, so both are read side by side.
        var elsewhere = place is { Repo: not null, Shared: false } ? Task.Run(() => ReadyElsewhere(place, null, label)) : null;
        Source own;
        try { own = new Source(place.BoardDir, place.Shared ? null : place.Repo, Board.Load(place.BoardDir)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException("next: reading backlog/ failed");
        }
        List<Source> boards = [own];
        List<string> skipped = [];
        var tasks = Tasks(own, place.Shared ? place.Repo : null, label);
        // The boards in targets/: each registered repo's, or the one of the repo next runs in.
        var targets = new Dictionary<string, Board>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, folder) in place.Repo is not null ? (place.Target is null ? [] : [(place.Repo, place.Target)])
            : Repos.Registered(place.BoardDir).Select(r => (r.Id, Folder: Repos.TargetBoard(place.BoardDir, r)!)).Where(r => r.Folder is not null))
        {
            if (OwnBoard(folder, id, label) is not { } read)
            {
                skipped.Add(Unreadable(id, folder));
                continue;
            }
            targets[id] = read.Board.Board;
            boards.Add(read.Board);
            tasks.AddRange(read.Tasks);
        }
        List<Board> With(string? repo) => repo is not null && targets.TryGetValue(repo, out var b) ? [own.Board, b] : [own.Board];
        // In the repo the label names, every change is that repo's.
        var (finished, unsliced) = Changes(place.Stores, s => With(s.Repo ?? place.Repo), Board.Is(label ?? "", place.Repo ?? "") ? null : label);
        if (place.Repo is null)
        {
            foreach (var repo in FromRepos(place.BoardDir, With, label))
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
        var ready = tasks.Where(IsReady)
            .OrderBy(i => i.Task.PriorityRank).ThenBy(i => i.Task.Ordinal ?? int.MaxValue).ThenBy(i => i.Task, IdOrder.Instance)
            .ToList();
        return new Work(boards, skipped, inProgress, ready, finished, unsliced,
            place.Repo is null ? Research(place.BoardDir, own.Board) : 0,
            elsewhere?.GetAwaiter().GetResult() ?? (place.Shared ? ReadyElsewhere(place, own, label) : default));
    }

    static bool IsReady(TaskItem i) => Board.Is(i.Task.Status, i.From.Board.ToDo) && i.WaitsOn.Count == 0;

    /// <summary>
    /// How many ready tasks the workspace's registered repos other than <paramref name="place"/>'s have: on their own
    /// boards and on the workspace's, <paramref name="shared"/> (null: not read yet), labelled with their
    /// names; and how many of the workspace's are global. A board that cannot be read counts as none: this is an extra
    /// to the repo's own list, and --all names it.
    /// </summary>
    static OtherReady ReadyElsewhere(Place place, Source? shared, string? label)
    {
        var ws = place.Workspace;
        try
        {
            var others = Repos.Registered(ws).Where(r => r.Id != place.Repo).ToList();
            var full = others.Where(r => r.Footprint == "full").ToList();
            var self = full.Count > 0 ? Task.Run(() => Repos.SelfUrl(ws)) : null;
            var counts = full.Select(r => (Repo: r, Ready: Task.Run(() =>
                Repos.Checkout(ws, r) is { } top && top != ws ? OwnBoard(top, r.Id, label)?.Tasks.Count(IsReady) ?? 0 : 0))).ToArray();
            var selfUrl = self?.GetAwaiter().GetResult();
            // A workspace registered as a repo at full: its board is the workspace's, so all of that is its work.
            var isSelf = counts.ToLookup(c => selfUrl is not null && Repos.NormalizeUrl(c.Repo.Url) == selfUrl);
            var total = isSelf[false].Sum(c => c.Ready.GetAwaiter().GetResult())
                + others.Sum(r => Repos.TargetBoard(ws, r) is { } folder ? OwnBoard(folder, r.Id, label)?.Tasks.Count(IsReady) ?? 0 : 0);

            var owners = new ItemOwners([place.Repo!, .. others.Select(r => r.Id)]);
            var tasks = shared is null ? OwnBoard(ws, null, label)?.Tasks ?? [] : Tasks(shared, null, label);
            var global = 0;
            foreach (var i in tasks.Where(IsReady))
            {
                var owner = owners.OfTask(i.Task.Labels);
                // Listed already, as this repo's.
                if (place.Shared && owner.Repos.Contains(place.Repo!)) continue;
                if (isSelf[true].Any() || owner.Repos.Any(r => r != place.Repo)) total++;
                else if (owner.Global) global++;
            }
            return new OtherReady(total, global);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FactoryException or ArgumentException) { return default; }
    }

    /// <summary>The board in <paramref name="folder"/> and its tasks with <paramref name="label"/>; null when it cannot be read.</summary>
    static (Source Board, List<TaskItem> Tasks)? OwnBoard(string folder, string? repo, string? label)
    {
        try
        {
            var own = new Source(folder, repo, Board.Load(folder));
            return (own, Tasks(own, null, label));
        }
        // ArgumentException: two of its tasks have the same ID.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FactoryException or ArgumentException) { return null; }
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
    /// slices of its changes are on the boards <paramref name="inWorkspace"/> gives for it; at full they are on its own.
    /// A repo that is the workspace itself is left out: its board and changes are the workspace's.
    /// </summary>
    static List<RepoWork> FromRepos(string ws, Func<string?, List<Board>> inWorkspace, string? label)
    {
        var repos = Repos.Registered(ws).Where(r => r.Footprint is "specs" or "full").ToList();
        if (repos.Count == 0) return [];
        var self = Repos.SelfUrl(ws);
        // Each takes git calls and reads of its files, so they run side by side.
        var reads = repos.Where(r => self is null || Repos.NormalizeUrl(r.Url) != self).Select(r => Task.Run(() => One(r))).ToArray();
        return reads.Select(t => t.GetAwaiter().GetResult()).OfType<RepoWork>().ToList();

        RepoWork? One(Repos.RepoDoc doc)
        {
            if (Repos.Checkout(ws, doc) is not { } top)
                return new RepoWork(null, [], [], [], $"Skipped {doc.Id}: this machine has no checkout of it recorded; run: {Repos.HowToRecord(doc)}");
            if (top == ws) return null;
            Source? own = null;
            List<TaskItem> tasks = [];
            if (doc.Footprint == "full")
            {
                // Without its board, nothing says which of its changes are sliced or done.
                if (OwnBoard(top, doc.Id, label) is not { } read)
                    return new RepoWork(null, [], [], [], Unreadable(doc.Id, top));
                (own, tasks) = read;
            }
            try
            {
                var (finished, unsliced) = Changes([new Store(top, doc.Id)], _ => own is null ? inWorkspace(doc.Id) : [own.Board], label, runIn: top);
                return new RepoWork(own, tasks, finished, unsliced, null);
            }
            catch (FactoryException)
            {
                return new RepoWork(own, tasks, [], [], $"Skipped the changes of {doc.Id}: they could not be read ({Path.Combine(top, "openspec", "changes")})");
            }
        }
    }

    static string Unreadable(string repo, string folder) => $"Skipped {repo}: its board could not be read ({Path.Combine(folder, "backlog")})";

    static int Research(string root, Board board)
    {
        try { return Okf.ResearchStatus.Check(root, Okf.ResearchStatus.Today(), board).Count; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return 0; }
    }

    /// <summary>
    /// The active changes no open task points at: every slice done, or no slice
    /// yet, on any of the boards <paramref name="boardsOf"/> gives for its store. With a label, only the change it names, the changes with a slice that
    /// carries it, and those in the store of the repo it names.
    /// </summary>
    static (List<ChangeItem> Finished, List<ChangeItem> Unsliced) Changes(List<Store> stores, Func<Store, List<Board>> boardsOf, string? label, string? runIn = null)
    {
        var cmp = StringComparer.OrdinalIgnoreCase;
        List<ChangeItem> finished = [], unsliced = [];
        try
        {
            foreach (var store in stores)
            {
                var (folder, repo) = store;
                var boards = boardsOf(store);
                // Boards can name their last status differently, so each task says itself whether it is done.
                var tasks = boards.SelectMany(b => b.Tasks.Select(t => (Status: Board.Is(t.Status, b.Done) ? boards[0].Done : t.Status, t.Labels))).ToList();
                foreach (var change in LinkCheck.ActiveChanges(folder))
                {
                    if (label is not null && !cmp.Equals(label, change) && !cmp.Equals(label, repo)
                        && !tasks.Any(t => t.Labels.Contains(change, cmp) && t.Labels.Contains(label, cmp))) continue;
                    var slices = LinkCheck.SliceStatuses(change, tasks);
                    if (slices.Count == 0) unsliced.Add(new ChangeItem(change, repo, runIn));
                    else if (LinkCheck.AllDone(slices, boards[0].Done)) finished.Add(new ChangeItem(change, repo, runIn));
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
        // IDs can be the same on two boards; in a repo that matters only once both of its boards are listed.
        var mark = place.Repo is null || folders.Count > 1;
        if (place.Message is not null)
        {
            output.Say($"{place.Message} Run the commands below there"
                + (folders.Count > 0 || work.Finished.Any(c => c.RunIn is not null) ? ", unless another folder is given." : "."));
            output.Say("");
        }

        if (work.InProgress.Count == 0) output.Say($"In progress{scope}: none");
        else
        {
            output.Say($"In progress{scope} ({work.InProgress.Count}): resume one of these first");
            foreach (var i in work.InProgress)
            {
                output.Say(Line(i, mark));
                if (i.WaitsOn.Count > 0) output.Say($"      waits on: {string.Join(", ", i.WaitsOn)} (not {i.From.Board.Done})");
                if (i.Task.Note.Length > 0) output.Say($"      note: {Clip(i.Task.Note, 400)}");
            }
        }
        output.Say("");
        if (work.Ready.Count == 0) output.Say($"Ready to start{scope}: none");
        else
        {
            output.Say($"Ready to start{scope}, by priority ({work.Ready.Count}{(shown.Count < work.Ready.Count ? $", first {shown.Count}" : "")})");
            foreach (var i in shown) output.Say(Line(i, mark));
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
        // In a repo whose board is in the workspace, backlog finds its tasks only from there.
        output.Say($"Details{(place.Shared && folders.Count == 0 ? $", in {(listed.Count == 0 ? place.Target : null) ?? place.BoardDir}" : "")}: backlog task view <id>. Start one: backlog task edit <id> -s \"In Progress\"."
            + (folders.Count > 0 ? " Run them in the folder of the task's board:" : ""));
        foreach (var b in folders) output.Say($"  {b.Name}: {b.Folder}");
        if (Elsewhere(work, label) is { } line) output.Say(line);

        void Section(string title, List<string> lines)
        {
            if (lines.Count == 0) return;
            output.Say($"{title} ({lines.Count})");
            foreach (var l in lines) output.Say(l);
            output.Say("");
        }
    }

    /// <summary>The closing line: the work ready outside what was listed, and the command that lists it. Null when there is none.</summary>
    static string? Elsewhere(Work work, string? label)
    {
        var (inRepos, global) = work.Elsewhere;
        if (inRepos == 0 && global == 0) return null;
        var labelled = label is null ? "" : $"labelled {label} ";
        var globals = global == 1 ? "1 global task" : $"{global} global tasks";
        var count = inRepos == 0 ? $"{globals} {labelled}ready"
            : $"{(inRepos == 1 ? "1 task" : $"{inRepos} tasks")} {labelled}ready in other repos{(global == 0 ? "" : $", and {globals}")}";
        var filter = label is null ? "" : $" --label {(label.Contains(' ') ? $"\"{label}\"" : label)}";
        return $"{count}. To list the whole workspace: factory next --all{filter}";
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
