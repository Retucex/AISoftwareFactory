using Factory.Cli.Backlog;

namespace Factory.Cli.Work;

/// <summary>
/// Reads what the work view shows: the workspace, and what its repos at footprint specs and full keep in their
/// own checkouts (changes and specs, and at full tasks and decisions too). The workspace alone is quick to read, so
/// <see cref="First"/> gives it at once and <see cref="WithRepos"/> adds the repos after it; <see cref="All"/> reads both again.
/// A repo's checkout is the one the view runs in when that is the repo's, else the one this machine recorded.
/// `factory links` reads the workspace only (<see cref="WorkLoader"/>).
/// </summary>
/// <param name="here">The registered repo the view runs in and the top of that checkout, if any.</param>
/// <param name="find">Where a tool is; by default as every command finds it.</param>
/// <param name="recorded">The checkout this machine recorded for a repo; by default <see cref="Repos.Checkout"/>.</param>
public sealed class WorkReader(string ws, (string Repo, string Top)? here = null, Func<string, string?>? find = null, Func<Repos.RepoDoc, string?>? recorded = null)
{
    /// <summary>What one repo keeps itself, as read from <see cref="Top"/>; null when no checkout is known. <see cref="Missing"/> says why some of it is not here.</summary>
    sealed record RepoWork(Repos.RepoDoc Doc, string? Top, string? Missing)
    {
        public List<WorkTask> Tasks { get; init; } = [];
        public List<WorkDecision> Decisions { get; init; } = [];
        public List<string> Statuses { get; init; } = [];
        public Dictionary<string, string> DecisionTexts { get; init; } = [];
        public List<TaskElsewhere> Elsewhere { get; init; } = [];
        public Dictionary<string, string> ElsewhereTexts { get; init; } = [];
        public List<WorkChange> Changes { get; init; } = [];
        public List<WorkSpec> Specs { get; init; } = [];
        public List<WorkSpec> ProposedSpecs { get; init; } = [];
    }

    /// <summary>One read of every repo; the graph asks <see cref="Reads"/> and <see cref="Map"/> for the rest as it needs it.</summary>
    sealed record ReposRead(List<RepoWork> Repos, ToolReads Reads, MapElements Map);

    readonly Func<string, string?> find = find ?? LinkCheck.Find;
    readonly Func<Repos.RepoDoc, string?> recorded = recorded ?? (doc => Repos.Checkout(ws, doc));
    volatile WorkGraph? own;
    volatile ReposRead? last;

    /// <summary>Told the folders a read of the repos is about to read, for the view to watch.</summary>
    public Action<IReadOnlyList<string>>? Reading { get; set; }

    /// <summary>Whether some repo keeps its own board or specs, so that <see cref="First"/> is not all.</summary>
    public bool HasRepos => Registered().Count > 0;

    /// <summary>The workspace, read now, with the repos as last read; one not read yet says so (<see cref="WorkGraph.Unread"/>).</summary>
    public WorkGraph First()
    {
        var read = own = Own();
        return Join(read, last ?? new([.. Registered().Select(d => new RepoWork(d, null, $"Reading the {Kept(d)} of {d.Id}..."))], new(), new(_ => ws, new(), find)));
    }

    /// <summary>The workspace as last read, with the repos read now.</summary>
    public WorkGraph WithRepos()
    {
        var read = own ?? Own();
        return Join(read, last = ReadRepos());
    }

    /// <summary>The workspace and the repos, both read now.</summary>
    public WorkGraph All()
    {
        var repos = Task.Run(ReadRepos);
        var read = own = Own();
        return Join(read, last = repos.GetAwaiter().GetResult());
    }

    /// <summary>The checkout <paramref name="repo"/> was read from; null when it keeps nothing itself or is not read.</summary>
    public string? Checkout(string? repo) => last?.Repos.FirstOrDefault(r => r.Doc.Id == repo)?.Top;

    WorkGraph Own() => WorkLoader.Load(ws, "view", statuses: true, elsewhere: true, find: find);

    List<Repos.RepoDoc> Registered() => Repos.Registered(ws).Where(r => r.Footprint is "specs" or "full").ToList();

    static string Kept(Repos.RepoDoc doc) => doc.Footprint == "full" ? "board and specs" : "specs";

    string Tool(string name) => find(name) ?? throw new FactoryException(LinkCheck.Missing(name));

    ReposRead ReadRepos()
    {
        var reads = new ToolReads();
        var docs = Registered();
        var self = docs.Count == 0 ? null : Repos.SelfUrl(ws);
        // Each takes git calls and tools, so they run side by side.
        var found = docs.Where(d => self is null || Repos.NormalizeUrl(d.Url) != self)
            .Select(d => Task.Run(() => (Doc: d, Top: here is { } h && h.Repo == d.Id ? h.Top : recorded(d)))).ToArray()
            .Select(t => t.GetAwaiter().GetResult())
            // The workspace itself, registered as a repo: its board and specs are read as the workspace's.
            .Where(r => r.Top is null || Paths.Real(r.Top) != Paths.Real(ws)).ToList();
        var there = found.Where(r => r.Top is not null).ToDictionary(r => r.Doc.Id, r => r.Top!, StringComparer.OrdinalIgnoreCase);
        var map = new MapElements(repo => repo is not null && there.TryGetValue(repo, out var top) ? top : WorkLoader.StoreOf(ws, repo), reads, find);
        var all = found.Select(r => Task.Run(() => r.Top is { } top ? Read(r.Doc, top, reads)
            : new RepoWork(r.Doc, null, $"No checkout of {r.Doc.Id} is recorded on this machine, so its {Kept(r.Doc)} are not shown; run: {Repos.HowToRecord(r.Doc)}"))).ToArray();
        return new([.. all.Select(t => t.GetAwaiter().GetResult())], reads, map);
    }

    RepoWork Read(Repos.RepoDoc doc, string top, ToolReads reads)
    {
        var full = doc.Footprint == "full";
        // Watched before it is read, so no edit falls between the two.
        Reading?.Invoke([.. BoardWatch.RepoFolders(top, full), .. full ? Elsewhere.WatchFolders(top) : []]);
        List<string> missing = [];
        var work = new RepoWork(doc, top, null);
        var hasSpecs = Directory.Exists(Path.Combine(top, "openspec"));
        if (hasSpecs && find("openspec") is { } o)
        {
            reads.Start(o, top, "list", "--all", "--json");
            reads.Start(o, top, "list", "--specs", "--json");
        }
        if (full) Try("board", () =>
        {
            if (!File.Exists(Path.Combine(top, "backlog", "config.yml"))) throw new FactoryException($"there is none in {top}");
            var backlog = Tool("backlog");
            reads.Start(backlog, top, "decision", "list", "--json");
            reads.Start(backlog, top, "config", "get", "statuses");
            var tasks = WorkLoader.ParseTasks(reads.Call(backlog, top, "task", "list", "--json"));
            var other = Elsewhere.Load(top, tasks);
            var decisions = WorkLoader.ParseDecisions(reads.Call(backlog, top, "decision", "list", "--json"));
            var texts = WorkLoader.DecisionTexts(top);
            foreach (var d in decisions.Where(d => !texts.ContainsKey(d.Id))) reads.Start(backlog, top, "decision", "view", d.Id, "--json");
            work = work with
            {
                Tasks = [.. tasks.Concat(other.Only).Select(t => t with { Repo = doc.Id })],
                Decisions = [.. decisions.Select(d => d with { Repo = doc.Id })],
                Statuses = LinkCheck.SplitList(reads.Call(backlog, top, "config", "get", "statuses")),
                DecisionTexts = texts,
                Elsewhere = [.. other.States.Select(e => e with { Repo = doc.Id })],
                ElsewhereTexts = other.Texts,
            };
        });
        if (hasSpecs) Try("specs", () =>
        {
            var openspec = Tool("openspec");
            var changes = WorkLoader.ParseChanges(reads.Call(openspec, top, "list", "--all", "--json"), doc.Id);
            var specs = WorkLoader.ParseSpecs(reads.Call(openspec, top, "list", "--specs", "--json"), doc.Id);
            work = work with { Changes = changes, Specs = specs, ProposedSpecs = WorkLoader.ProposedSpecs(top, changes, specs) };
        });
        return missing.Count == 0 ? work : work with { Missing = string.Join(" ", missing) };

        // One repo that cannot be read leaves the others, and its other half, as they are.
        void Try(string what, Action read)
        {
            try { read(); }
            catch (Exception e) when (e is FactoryException or IOException or UnauthorizedAccessException)
            {
                missing.Add($"The {what} of {doc.Id} could not be read: {e.Message.ReplaceLineEndings(" ")}");
            }
        }
    }

    /// <summary>The workspace with its repos: what a repo's checkout holds is marked with the repo, and asked of that checkout.</summary>
    WorkGraph Join(WorkGraph own, ReposRead read)
    {
        var there = read.Repos.Where(r => r.Top is not null).ToDictionary(r => r.Doc.Id, StringComparer.OrdinalIgnoreCase);
        RepoWork? In(string? repo) => repo is null ? null : there.GetValueOrDefault(repo);
        var graph = new WorkGraph
        {
            Tasks = [.. own.Tasks, .. read.Repos.SelectMany(r => r.Tasks)],
            Decisions = [.. own.Decisions, .. read.Repos.SelectMany(r => r.Decisions)],
            // A targets/ folder left from another footprint does not count beside the checkout.
            Changes = [.. own.Changes.Where(c => In(c.Repo) is null), .. read.Repos.SelectMany(r => r.Changes)],
            Specs = [.. own.Specs.Where(s => In(s.Repo) is null), .. read.Repos.SelectMany(r => r.Specs)],
            ProposedSpecs = [.. own.ProposedSpecs.Where(s => In(s.Repo) is null), .. read.Repos.SelectMany(r => r.ProposedSpecs)],
            Docs = own.Docs,
            TaskStatuses = own.TaskStatuses,
            TargetBoards = own.TargetBoards,
            Checkouts = there.ToDictionary(r => r.Key, r => r.Value.Top!, StringComparer.OrdinalIgnoreCase),
            RepoStatuses = there.Where(r => r.Value.Doc.Footprint == "full")
                .Select(r => KeyValuePair.Create(r.Key, (IReadOnlyList<string>)r.Value.Statuses)).Concat(own.RepoStatuses).ToDictionary(StringComparer.OrdinalIgnoreCase),
            Unread = read.Repos.Where(r => r.Missing is not null).ToDictionary(r => r.Doc.Id, r => r.Missing!, StringComparer.OrdinalIgnoreCase),
            Elsewhere = [.. own.Elsewhere, .. read.Repos.SelectMany(r => r.Elsewhere)],
            ElsewhereText = own.ElsewhereText.Concat(read.Repos.SelectMany(r => r.ElsewhereTexts.Select(t => KeyValuePair.Create(((string?)r.Doc.Id, t.Key), t.Value))))
                .ToDictionary(),
            DeltaSpecs = c => In(c.Repo) is not { } r ? own.DeltaSpecs(c)
                : WorkLoader.ParseDeltaSpecs(read.Reads.Call(Tool("openspec"), r.Top!, "show", c.Name, "--type", "change", "--json", "--deltas-only")),
            ArchivedSpecs = c => In(c.Repo) is not { } r ? own.ArchivedSpecs(c) : WorkLoader.ArchivedSpecs(r.Top!, c.Folder ?? c.Name),
            DecisionRelated = d => In(d.Repo) is not { } r || own.TargetBoards.Contains(d.Repo!) ? own.DecisionRelated(d)
                : WorkLoader.ParseRelated(r.DecisionTexts.TryGetValue(d.Id, out var text) ? text
                    : WorkLoader.ParseDecisionContent(read.Reads.Call(Tool("backlog"), r.Top!, "decision", "view", d.Id, "--json"))),
            ElementStatus = (repo, id) => In(repo) is null ? own.ElementStatus(repo, id) : read.Map.Status(repo, id),
            LookForElements = wanted =>
            {
                var maps = wanted.ToLookup(e => In(e.Repo) is null);
                own.LookForElements(maps[true]);
                read.Map.Look(maps[false]);
            },
        };
        // The view asks for a task's elements as it is selected; have the answers by then.
        read.Map.Look(graph.Tasks.SelectMany(WorkGraph.ElementsOf).Where(e => In(e.Repo) is not null));
        return graph;
    }
}
