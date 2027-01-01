using Factory.Cli.Backlog;
using Factory.Cli.Okf;
using System.Text.RegularExpressions;

namespace Factory.Cli.Work;

/// <summary>What sort of thing an item is, and which tool owns it. An element is a groma map element; a notice is a knowledge doc listed on its own.</summary>
public enum ItemKind { Task, Decision, Change, Spec, Doc, Notice, Element, Reference }

/// <summary>
/// One item of a workspace. <see cref="Repo"/> names the repo whose store a change, spec
/// or groma element lives in, or whose own board a task or decision is on; null for the
/// workspace's own and for everything else. <see cref="Checkout"/> is that repo's checkout when
/// the item is in it (footprint specs or full); null when it is in the workspace, under targets/&lt;repo&gt;/ or not.
/// <see cref="Folder"/> is an archived change's folder under
/// openspec/changes/archive/ (`2026-12-16-name`), or the active change that adds a proposed spec; null for anything else.
/// <see cref="Reason"/> says why a notice is inactive; null for anything else.
/// </summary>
public sealed record WorkItem(ItemKind Kind, string Id, string Title, string Status, string? Repo = null, string? Folder = null, string? Reason = null,
    string? Checkout = null)
{
    public string KindName => Kind.ToString().ToLowerInvariant();

    /// <summary>The owning tool's command that shows this item, run from the workspace root.</summary>
    public string Open => Checkout is null || Kind == ItemKind.Reference || (Kind == ItemKind.Change && Status == WorkGraph.Archived && Folder is not null) ? Command
        : $"cd {Quoted(Checkout)} && {(this with { Checkout = null, Repo = null }).Command}";

    /// <summary>A folder as a shell takes it.</summary>
    internal static string Quoted(string folder) => folder.Contains(' ') ? $"\"{folder}\"" : folder;

    string Command => Kind switch
    {
        ItemKind.Task => $"{BoardIn}backlog task view {Id}",
        ItemKind.Decision => $"{BoardIn}backlog decision view {Id}",
        // openspec show finds no archived change, so point at its proposal, as a doc's path (conventions §5.2).
        ItemKind.Change when Status == WorkGraph.Archived && Folder is not null => $"{ArchiveDir}/proposal.md",
        ItemKind.Change when Status == WorkGraph.Archived => $"openspec list --archived{Store}",
        ItemKind.Change => $"openspec show {Id} --type change{Store}",
        // Not a living spec yet, so openspec show finds only its change.
        ItemKind.Spec when Status == WorkGraph.Proposed && Folder is not null => $"openspec show {Folder} --type change{Store}",
        ItemKind.Spec => $"openspec show {Id} --type spec{Store}",
        ItemKind.Doc or ItemKind.Notice => $"knowledge/{Id}.md",
        ItemKind.Element => Repo is null ? $"groma view {Id} --plain" : $"cd targets/{Repo} && groma view {Id} --plain",
        _ => Id,
    };

    string BoardIn => Repo is null ? "" : $"cd targets/{Repo} && ";

    string Store => Repo is null ? "" : $" --store {Repo}";

    /// <summary>An archived change's folder, relative to the workspace root; its full path when it is in a checkout.</summary>
    public string ArchiveDir => (Checkout is not null ? $"{Checkout.Replace('\\', '/')}/" : Repo is null ? "" : $"targets/{Repo}/") + $"openspec/changes/archive/{Folder}";

    /// <summary>The folder the owning tool's commands for this item run in, in workspace <paramref name="ws"/>.</summary>
    public string StoreIn(string ws) => Checkout ?? WorkLoader.StoreOf(ws, Repo);
}

/// <summary>
/// A neighbour of an item and how it relates, from the item's side. <see cref="Via"/> names
/// the change a spec's task came through; null for a link with no item in between.
/// </summary>
public sealed record Link(string Relation, WorkItem Item, string? Via = null);

/// <summary>
/// A Backlog.md task; <see cref="Updated"/> is its ISO 8601 updatedAt, for sorting.
/// <see cref="OnlyIn"/> names the place (<see cref="Place"/>) a task not on this
/// checkout's board was read from; null for a task on the board.
/// <see cref="Repo"/> is the repo whose own board it is on; null for the workspace's.
/// </summary>
public sealed record WorkTask(string Id, string Title, string Status, IReadOnlyList<string> Labels,
    string? Parent, IReadOnlyList<string> Dependencies, IReadOnlyList<string> References,
    string Priority = "", string Updated = "", IReadOnlyList<string>? Assignees = null, string? OnlyIn = null,
    string? Repo = null);

/// <summary>
/// Somewhere other than this checkout that holds work: another worktree, or a
/// local or fetched branch, of the board's repo or (by name only) of a target
/// repo. <see cref="Name"/> is short (a worktree's folder, a branch name);
/// <see cref="Detail"/> says what it is in full.
/// </summary>
public sealed record Place(string Name, string Detail);

/// <summary>
/// A task's state in another <see cref="Place"/>: <see cref="Status"/> is its
/// status there when that differs from this board's, or "" when the place only
/// holds the task's ID in its name. <see cref="Repo"/> is the repo whose own board the task is on; null for the workspace's.
/// </summary>
public sealed record TaskElsewhere(string TaskId, Place Place, string Status, string? Repo = null);

/// <summary>A Backlog.md decision; <see cref="Repo"/> is the repo whose own board it is on, null for the workspace's.</summary>
public sealed record WorkDecision(string Id, string Title, string Status, string? Repo = null);

/// <summary>
/// One entry of a decision's Related list: <see cref="Name"/> as `factory links`
/// takes it (a link's text, or the entry's first word), and a link's target if any.
/// <see cref="NoChange"/> marks a `- no change: &lt;why&gt;` bullet, which names no item.
/// </summary>
public sealed record RelatedEntry(string Name, string? Target = null, bool NoChange = false);

/// <summary>
/// An OpenSpec change; an archived one has its date prefix removed from <see cref="Name"/>,
/// and <see cref="Folder"/> keeps its archive folder name (`2026-12-01-name`).
/// </summary>
public sealed record WorkChange(string Name, string Status, bool Archived, string? Repo, string? Folder = null);

/// <summary>An OpenSpec spec; <see cref="ProposedBy"/> is the active change that adds it while it is not a living spec yet, else null.</summary>
public sealed record WorkSpec(string Id, string? Repo, string? ProposedBy = null);

/// <summary>
/// A knowledge doc; <see cref="Id"/> is its OKF ID, the path under knowledge/ without .md.
/// <see cref="Notice"/> is what a doc in knowledge/notices/ says, with its effective status; null for any other.
/// <see cref="Keys"/> is its whole frontmatter, lists joined with commas, for showing.
/// <see cref="Retro"/> is a retrospective's findings and follow-ups; null for any other type.
/// <see cref="Sources"/> is the `resource` of each `sources:` entry, as written.
/// </summary>
public sealed record WorkDoc(string Id, string Type, string Title, string Status,
    IReadOnlyList<string> Tasks, string Change, IReadOnlyList<string> Repos, Notice? Notice = null,
    IReadOnlyDictionary<string, string>? Keys = null, Retrospective? Retro = null, IReadOnlyList<string>? Sources = null);

/// <summary>
/// A workspace's tasks, decisions, changes, specs and knowledge docs, and the
/// links between them that today's data holds (knowledge/research/unified-work-view.md §3):
/// change-name and repo labels, parents and dependencies, task references and
/// doc `tasks:`, doc `change:` and `repos:`, a notice's `until:`, an active change's spec deltas, an
/// archived change's specs/ folders, a decision's Related list, a doc's `sources:`, and a task's
/// `groma:` references (docs/conventions.md §5.1). Read-only: it never changes an item.
/// </summary>
public sealed partial class WorkGraph
{
    public const string Archived = "archived";
    public const string Proposed = "proposed";

    /// <summary>Relations in the order they are listed.</summary>
    public static readonly string[] Relations =
        ["parent", "subtask", "depends-on", "needed-by", "change", "spec", "task", "decision", "repo", "doc", "notice", "element", "cites", "cited-by", "reference"];

    public required IReadOnlyList<WorkTask> Tasks { get; init; }
    public required IReadOnlyList<WorkDecision> Decisions { get; init; }
    public required IReadOnlyList<WorkChange> Changes { get; init; }
    /// <summary>The living specs.</summary>
    public required IReadOnlyList<WorkSpec> Specs { get; init; }
    /// <summary>The specs active changes add that are not living yet; only the view lists them.</summary>
    public IReadOnlyList<WorkSpec> ProposedSpecs { get; init; } = [];
    public required IReadOnlyList<WorkDoc> Docs { get; init; }

    /// <summary>The board's task statuses in their configured order (`backlog config get statuses`).</summary>
    public IReadOnlyList<string> TaskStatuses { get; init; } = [];

    /// <summary>The checkouts items were read from, by repo: those at footprint specs and full (<see cref="WorkReader"/>).</summary>
    public IReadOnlyDictionary<string, string> Checkouts { get; init; } = new Dictionary<string, string>();

    /// <summary>The statuses of each repo that has a board of its own, in its order.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> RepoStatuses { get; init; } = new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>The repos whose own board is in the workspace, in targets/&lt;repo&gt;/ (footprints none and specs). The workspace's board can still hold older tasks of theirs.</summary>
    public IReadOnlySet<string> TargetBoards { get; init; } = new HashSet<string>();

    /// <summary>For a repo whose own board or specs are not, or not all, in this graph: why, and what to do.</summary>
    public IReadOnlyDictionary<string, string> Unread { get; init; } = new Dictionary<string, string>();

    /// <summary>The statuses of the board of <paramref name="repo"/> (null: the workspace's), in its order.</summary>
    public IReadOnlyList<string> StatusesOf(string? repo) => repo is null ? TaskStatuses : RepoStatuses.GetValueOrDefault(repo) ?? [];

    /// <summary>Whether the board of <paramref name="board"/> (null: the workspace's) can have slices of the changes in <paramref name="store"/>.</summary>
    bool HasSlices(string? board, string? store) => board is not null ? Cmp.Equals(board, store)
        : store is null || !RepoStatuses.ContainsKey(store) || TargetBoards.Contains(store);

    /// <summary>The checkout that holds the board of <paramref name="repo"/>; null when it is in the workspace.</summary>
    string? BoardCheckoutOf(string? repo) => repo is null || TargetBoards.Contains(repo) ? null : CheckoutOf(repo);

    string? CheckoutOf(string? repo) => repo is null ? null : Checkouts.GetValueOrDefault(repo);

    /// <summary>Tasks' states in other worktrees and branches (decision-12); empty unless asked for.</summary>
    public IReadOnlyList<TaskElsewhere> Elsewhere { get; init; } = [];

    /// <summary>The file text of each task that is only elsewhere (<see cref="WorkTask.OnlyIn"/>), by its board's repo and its ID.</summary>
    public IReadOnlyDictionary<(string? Repo, string Id), string> ElsewhereText { get; init; } = new Dictionary<(string?, string), string>();

    /// <summary>The other places that hold task <paramref name="id"/> of the board of <paramref name="repo"/>, in the order they were read.</summary>
    public List<TaskElsewhere> ElsewhereOf(string id, string? repo = null) => Elsewhere.Where(e => e.Repo == repo && Cmp.Equals(e.TaskId, id)).ToList();

    /// <summary>The specs an active change has deltas for; asked only when needed, then kept.</summary>
    public required Func<WorkChange, IReadOnlyList<string>> DeltaSpecs { get; init; }

    /// <summary>The specs an archived change changed: its archive folder's specs/ names (a read-only exception, docs/conventions.md §5.2).</summary>
    public Func<WorkChange, IReadOnlyList<string>> ArchivedSpecs { get; init; } = _ => [];

    /// <summary>The entries of a decision's Related list; asked only when needed, then kept.</summary>
    public Func<WorkDecision, IReadOnlyList<RelatedEntry>> DecisionRelated { get; init; } = _ => [];

    /// <summary>
    /// Whether a groma element exists, given its store's repo (null for the
    /// workspace's own map) and id: "" when it does, else why not
    /// ("not found", "no map", "not checked").
    /// </summary>
    public Func<string?, string, string> ElementStatus { get; init; } = (_, _) => "not checked";

    /// <summary>Says which elements <see cref="ElementStatus"/> is about to be asked for, so they are found together.</summary>
    public Action<IEnumerable<(string? Repo, string Id)>> LookForElements { get; init; } = _ => { };

    readonly Dictionary<WorkChange, IReadOnlyList<string>> deltas = [];
    readonly Dictionary<WorkDecision, List<WorkItem>> related = [];
    readonly Dictionary<(string?, string), string> elements = [];
    readonly Dictionary<string, List<WorkItem>> cites = new(StringComparer.OrdinalIgnoreCase);

    static readonly StringComparer Cmp = StringComparer.OrdinalIgnoreCase;

    IReadOnlyList<string> SpecsOf(WorkChange c)
    {
        if (!deltas.TryGetValue(c, out var s)) deltas[c] = s = c.Archived ? ArchivedSpecs(c) : DeltaSpecs(c);
        return s;
    }

    /// <summary>The prefix a task reference names a groma element with: `groma:&lt;id&gt;` or `groma:&lt;repo&gt;/&lt;id&gt;`.</summary>
    public const string GromaPrefix = "groma:";

    /// <summary>The (repo, element id) a `groma:` reference names, or null.</summary>
    public static (string? Repo, string Id)? GromaRef(string reference)
    {
        var r = reference.Trim();
        if (!r.StartsWith(GromaPrefix, StringComparison.OrdinalIgnoreCase)) return null;
        r = r[GromaPrefix.Length..];
        var slash = r.IndexOf('/');
        var (repo, id) = slash < 0 ? (null, r) : (r[..slash], r[(slash + 1)..]);
        return id.Length == 0 || repo is { Length: 0 } || id.Contains('/') ? null : (repo, id);
    }

    WorkItem Element(string? repo, string id)
    {
        if (!elements.TryGetValue((repo, id), out var status)) elements[(repo, id)] = status = ElementStatus(repo, id);
        return new(ItemKind.Element, id, id, status, repo, Checkout: CheckoutOf(repo));
    }

    /// <summary>The element a `groma:` reference names on the board of <paramref name="board"/>: with no repo in it, one of that board's own map.</summary>
    static (string? Repo, string Id)? GromaRef(string reference, string? board) => GromaRef(reference) is { } g ? (g.Repo ?? board, g.Id) : null;

    /// <summary>The elements a task's references name.</summary>
    public static IEnumerable<(string? Repo, string Id)> ElementsOf(WorkTask t) => t.References.Select(r => GromaRef(r, t.Repo)).OfType<(string?, string)>();

    /// <summary>Whether a reference of task <paramref name="t"/> names the groma element <paramref name="e"/>.</summary>
    static bool Names(WorkTask t, WorkItem e) => ElementsOf(t).Any(g => Cmp.Equals(g.Repo, e.Repo) && Cmp.Equals(g.Id, e.Id));

    static bool Same(WorkItem a, WorkItem b) => a.Kind == b.Kind && Cmp.Equals(a.Id, b.Id) && Cmp.Equals(a.Repo, b.Repo);

    /// <summary>The items a decision's Related list names, each entry resolved as <see cref="Find"/> does, but an ID only on the decision's own board, or for a decision of the workspace as <see cref="Named"/>; an entry naming nothing is a reference.</summary>
    public List<WorkItem> Related(WorkDecision d)
    {
        if (related.TryGetValue(d, out var items)) return items;
        items = [];
        foreach (var entry in DecisionRelated(d).Where(e => !e.NoChange))
        {
            var found = GromaRef(entry.Name, d.Repo) is { Repo: { } map } g ? Find($"{GromaPrefix}{map}/{g.Id}")
                : Find(entry.Name).Where(i => i.Kind is not (ItemKind.Task or ItemKind.Decision) || i.Repo == d.Repo
                    || (d.Repo is null && i.Kind == ItemKind.Task && Named(i.Id) is { } t && t.Repo == i.Repo)).ToList();
            // On a repo's own board a change or spec is that repo's when it has one of that name.
            if (d.Repo is not null && found.Any(OfStore)) found.RemoveAll(i => i.Kind is ItemKind.Change or ItemKind.Spec && !OfStore(i));
            bool OfStore(WorkItem i) => i.Kind is ItemKind.Change or ItemKind.Spec && i.Repo == d.Repo;
            if (found.Count == 0 && entry.Target is { } target && DocId(target) is { } doc) found = Find("doc:" + doc);
            items.AddRange(found.Count > 0 ? found : [new(ItemKind.Reference, entry.Name, entry.Name, "")]);
        }
        return related[d] = items;
    }

    /// <summary>
    /// The items a doc cites: each `sources:` resource that is the path of a task,
    /// decision, change, spec or knowledge doc of the workspace (docs/conventions.md §5.1),
    /// relative to the doc or to the workspace root. URLs and other files are
    /// provenance only, and a doc does not cite itself.
    /// </summary>
    public List<WorkItem> Cites(WorkDoc doc)
    {
        if (cites.TryGetValue(doc.Id, out var items)) return items;
        var folder = "knowledge/" + doc.Id[..(doc.Id.LastIndexOf('/') + 1)];
        return cites[doc.Id] = (doc.Sources ?? [])
            .Select(s => AtPath(SourcePath(folder, s)) ?? AtPath(SourcePath("", s)))
            .OfType<WorkItem>().Where(i => !Same(i, Item(doc))).Distinct().ToList();
    }

    /// <summary>A source's resource as a workspace path, read from <paramref name="folder"/>; null for a URL or a path outside the workspace.</summary>
    static string? SourcePath(string folder, string resource)
    {
        if (resource.Contains("://", StringComparison.Ordinal) || resource.StartsWith('/')) return null;
        var parts = new List<string>();
        foreach (var seg in (folder + Uri.UnescapeDataString(resource.Split('#')[0])).Replace('\\', '/').Split('/'))
        {
            if (seg is "" or ".") continue;
            if (seg != "..") parts.Add(seg);
            else if (parts.Count == 0) return null;
            else parts.RemoveAt(parts.Count - 1);
        }
        return string.Join('/', parts);
    }

    /// <summary>
    /// The item whose file or folder <paramref name="path"/> is, or null. A task or
    /// decision is found by the ID its file name starts with, so a renamed title
    /// still resolves; any file in a change's or spec's folder means that change or spec.
    /// </summary>
    WorkItem? AtPath(string? path)
    {
        if (path is null) return null;
        if (BoardFile().Match(path) is { Success: true } b)
        {
            var (id, board) = (b.Groups["id"].Value, b.Groups["repo"] is { Success: true } at ? at.Value : null);
            return b.Groups["kind"].Value == "decisions"
                ? Decisions.FirstOrDefault(d => Cmp.Equals(d.Repo, board) && Cmp.Equals(d.Id, id)) is { } d ? Item(d) : null
                : TaskOn(board, id) is { } t ? Item(t) : null;
        }
        if (StoreFile().Match(path) is { Success: true } m)
        {
            var repo = m.Groups["repo"] is { Success: true } r ? r.Value : null;
            var name = m.Groups["name"].Value;
            if (m.Groups["kind"].Value == "specs")
                return Specs.FirstOrDefault(s => Cmp.Equals(s.Id, name) && Cmp.Equals(s.Repo, repo)) is { } s ? Item(s) : null;
            var changes = Changes.Where(c => Cmp.Equals(c.Repo, repo));
            // A change archived since the source was written is still the same change.
            return (m.Groups["kind"].Value == "changes"
                ? changes.Where(c => Cmp.Equals(c.Name, name)).OrderBy(c => c.Archived).FirstOrDefault()
                : changes.FirstOrDefault(c => c.Archived && Cmp.Equals(c.Folder, name))) is { } c ? Item(c) : null;
        }
        return path.StartsWith("knowledge/", StringComparison.Ordinal) && path.EndsWith(".md", StringComparison.Ordinal)
            && Docs.FirstOrDefault(x => Cmp.Equals(x.Id, path["knowledge/".Length..^3])) is { } doc ? Item(doc) : null;
    }

    [GeneratedRegex(@"^(?:targets/(?<repo>[^/]+)/)?backlog/(?<kind>tasks|completed|decisions)/(?<id>[A-Za-z]+-\d+(?:\.\d+)*)(?![\w.-])[^/]*\.md$")] private static partial Regex BoardFile();
    [GeneratedRegex(@"^(?:targets/(?<repo>[^/]+)/)?openspec/(?<kind>changes/archive|changes|specs)/(?<name>[^/]+)(?:/|$)")] private static partial Regex StoreFile();

    public WorkItem Item(WorkTask t) => new(ItemKind.Task, t.Id, t.Title, t.Status, t.Repo, Checkout: BoardCheckoutOf(t.Repo));
    public WorkItem Item(WorkDecision d) => new(ItemKind.Decision, d.Id, d.Title, d.Status, d.Repo, Checkout: BoardCheckoutOf(d.Repo));
    public WorkItem Item(WorkChange c) => new(ItemKind.Change, c.Name, c.Name, c.Archived ? Archived : c.Status, c.Repo, c.Archived ? c.Folder : null, Checkout: CheckoutOf(c.Repo));
    public WorkItem Item(WorkSpec s) => new(ItemKind.Spec, s.Id, s.Id, s.ProposedBy is null ? "" : Proposed, s.Repo, s.ProposedBy, Checkout: CheckoutOf(s.Repo));
    /// <summary>A notice's status is its effective one, whatever its file says.</summary>
    public WorkItem Item(WorkDoc d) => d.Notice is { } n
        ? new(ItemKind.Notice, d.Id, d.Title, n.Active ? "active" : "inactive", Reason: n.Reason)
        : new(ItemKind.Doc, d.Id, d.Title, d.Status);

    /// <summary>Every item, tasks first, in a stable order.</summary>
    public IEnumerable<WorkItem> All() =>
        Tasks.Select(Item).Concat(Decisions.Select(Item)).Concat(Changes.Select(Item)).Concat(Specs.Select(Item)).Concat(ProposedSpecs.Select(Item)).Concat(Docs.Select(Item));

    /// <summary>The registered repos, by name: those with a doc directly in knowledge/repos/.</summary>
    public IReadOnlyList<string> Repos => repos ??= Docs.Where(d => d.Id.StartsWith(RepoDocsFolder, StringComparison.Ordinal))
        .Select(d => d.Id[RepoDocsFolder.Length..]).Where(name => !name.Contains('/')).ToList();

    const string RepoDocsFolder = "repos/";
    List<string>? repos;
    Dictionary<(ItemKind, string, string?), ItemOwner>? owners;

    /// <summary>The repos <paramref name="item"/>, one of <see cref="All"/>, belongs to (spec item-ownership); worked out for every item when first asked.</summary>
    public ItemOwner OwnerOf(WorkItem item)
    {
        if (owners is null)
        {
            var rule = new ItemOwners(Repos);
            owners = [];
            void Add(WorkItem i, ItemOwner owner) => owners.TryAdd((i.Kind, i.Id, i.Repo), owner);
            foreach (var t in Tasks) Add(Item(t), rule.OfTask(t.Labels, t.Repo));
            foreach (var d in Decisions) Add(Item(d), rule.OfDecision(d.Title, d.Repo));
            foreach (var d in Docs) Add(Item(d), rule.OfDoc(d.Id, d.Repos));
        }
        return owners.TryGetValue((item.Kind, item.Id, item.Repo), out var known) ? known : ItemOwners.OfStore(item.Repo);
    }

    /// <summary>
    /// The items <paramref name="query"/> names: a task or decision ID, a change
    /// name, a spec id, or a doc's ID or path (`research/x`, `knowledge/research/x.md`),
    /// or a repo name for its repos/ doc, or a notice's name. A `kind:` prefix (task, decision, change,
    /// spec, doc, notice) narrows it; <paramref name="repo"/> narrows changes and specs to
    /// one store, and IDs to one board ("." for the workspace's own).
    /// </summary>
    public List<WorkItem> Find(string query, string? repo = null)
    {
        var q = query.Trim();
        if (GromaRef(q) is { } g)
        {
            var e = Element(g.Repo, g.Id);
            return e.Status.Length == 0 || Tasks.Any(t => Names(t, e)) ? [e] : [];
        }
        ItemKind? kind = null;
        var colon = q.IndexOf(':');
        if (colon > 0 && Enum.TryParse<ItemKind>(q[..colon], ignoreCase: true, out var k) && k is not (ItemKind.Reference or ItemKind.Element))
        {
            kind = k;
            q = q[(colon + 1)..];
        }
        bool In(string? r) => repo is null || (repo == "." ? r is null : Cmp.Equals(r, repo));
        // The workspace's own board is searched whatever the repo, unless that repo's board has the ID.
        bool InBoard(string? r) => In(r) || (repo != "." && r is null
            && !Tasks.Any(t => In(t.Repo) && Cmp.Equals(t.Id, q)) && !Decisions.Any(d => In(d.Repo) && Cmp.Equals(d.Id, q)));
        var docId = DocId(q);

        var found = new List<WorkItem>();
        if (kind is null or ItemKind.Task) found.AddRange(Tasks.Where(t => Cmp.Equals(t.Id, q) && InBoard(t.Repo)).Select(Item));
        if (kind is null or ItemKind.Decision) found.AddRange(Decisions.Where(d => Cmp.Equals(d.Id, q) && InBoard(d.Repo)).Select(Item));
        if (kind is null or ItemKind.Change) found.AddRange(Changes.Where(c => Cmp.Equals(c.Name, q) && In(c.Repo)).Select(Item));
        if (kind is null or ItemKind.Spec) found.AddRange(Specs.Where(s => Cmp.Equals(s.Id, q) && In(s.Repo)).Select(Item));
        if (kind is null or ItemKind.Doc or ItemKind.Notice)
        {
            var docs = Docs.Where(d => Cmp.Equals(d.Id, docId ?? q)).ToList();
            // A bare repo name means its repos/ doc, unless something else has that name.
            if (docs.Count == 0 && (found.Count == 0 || kind == ItemKind.Doc))
                docs = Docs.Where(d => d.Type == "repo" && Cmp.Equals(d.Id, "repos/" + q)).ToList();
            // So does a bare notice id, as `factory notices list` shows it.
            if (docs.Count == 0 && (found.Count == 0 || kind == ItemKind.Notice))
                docs = Docs.Where(d => d.Notice is not null && Cmp.Equals(d.Id, "notices/" + q)).ToList();
            if (kind == ItemKind.Notice) docs.RemoveAll(d => d.Notice is null);
            found.AddRange(docs.Select(Item));
        }
        // A change that is both active and archived is listed once, as active.
        return found.Where(i => !(i.Kind == ItemKind.Change && i.Status == Archived
                && found.Any(o => o.Kind == ItemKind.Change && o.Status != Archived && Cmp.Equals(o.Id, i.Id) && o.Repo == i.Repo)))
            .ToList();
    }

    /// <summary>The doc ID a path or reference names (`knowledge/a/b.md`, `a/b.md`, `./knowledge/a/b`), or null.</summary>
    public static string? DocId(string path)
    {
        var p = path.Replace('\\', '/').Trim();
        if (p.Contains("://", StringComparison.Ordinal)) return null;
        while (p.StartsWith("./", StringComparison.Ordinal)) p = p[2..];
        var inKnowledge = p.StartsWith("knowledge/", StringComparison.Ordinal);
        if (inKnowledge) p = p["knowledge/".Length..];
        if (p.EndsWith(".md", StringComparison.Ordinal)) p = p[..^3];
        else if (!inKnowledge && p.Contains('.')) return null;
        return p.Length > 0 && p.Contains('/') ? p : null;
    }

    /// <summary>The neighbours of <paramref name="item"/>, grouped by relation in <see cref="Relations"/> order.</summary>
    public List<Link> Links(WorkItem item)
    {
        var links = item.Kind switch
        {
            ItemKind.Task => TaskLinks(item),
            ItemKind.Change => ChangeLinks(item),
            ItemKind.Spec => SpecLinks(item),
            ItemKind.Doc or ItemKind.Notice => DocLinks(item.Id),
            ItemKind.Decision => DecisionLinks(item),
            ItemKind.Element => ElementLinks(item),
            _ => [],
        };
        if (item.Kind != ItemKind.Reference)
            links.AddRange(Decisions.Where(d => !Same(Item(d), item) && Related(d).Any(r => Same(r, item)))
                .Select(d => new Link("decision", Item(d))));
        links.AddRange(Docs.Where(d => Cites(d).Any(c => Same(c, item))).Select(d => new Link("cited-by", Item(d))));
        return links.Distinct()
            .OrderBy(l => Array.IndexOf(Relations, l.Relation))
            .ThenBy(l => l.Item.Kind)
            .ThenBy(l => l.Item.Id, Comparer<string>.Create(CompareIds))
            .ThenBy(l => l.Item.Repo ?? "", StringComparer.Ordinal)
            .ThenBy(l => l.Via ?? "", StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Numbered IDs (TASK-2 before TASK-10) by number, plain names (specs, elements) by name.</summary>
    static int CompareIds(string a, string b) =>
        Numbered(a) && Numbered(b) ? IdOrder.Compare(a, b) : Cmp.Compare(a, b);

    static bool Numbered(string id) => id.LastIndexOf('-') is > 0 and var d && d < id.Length - 1 && id[(d + 1)..].All(c => char.IsAsciiDigit(c) || c == '.');

    /// <summary>The links of a task: an ID on it is one of its own board's, and so is a change whose slice it is.</summary>
    List<Link> TaskLinks(WorkItem item)
    {
        var t = Tasks.First(x => x.Repo == item.Repo && Cmp.Equals(x.Id, item.Id));
        var links = new List<Link>();
        if (t.Parent is { Length: > 0 } parent) links.Add(new("parent", TaskOrMissing(parent, t.Repo)));
        links.AddRange(Tasks.Where(x => x.Repo == t.Repo && Cmp.Equals(x.Parent, t.Id)).Select(x => new Link("subtask", Item(x))));
        links.AddRange(t.Dependencies.Select(d => new Link("depends-on", TaskOrMissing(d, t.Repo))));
        links.AddRange(Tasks.Where(x => x.Repo == t.Repo && x.Dependencies.Contains(t.Id, Cmp)).Select(x => new Link("needed-by", Item(x))));
        foreach (var label in t.Labels)
        {
            links.AddRange(Changes.Where(c => Cmp.Equals(c.Name, label) && HasSlices(t.Repo, c.Repo)).Select(c => new Link("change", Item(c))));
            // A repo's own board has only its own tasks, whatever their labels.
            if (t.Repo is null) links.AddRange(RepoDocs(label).Select(d => new Link("repo", Item(d))));
        }
        if (t.Repo is not null) links.AddRange(RepoDocs(t.Repo).Select(d => new Link("repo", Item(d))));
        LookForElements(ElementsOf(t).Where(e => !elements.ContainsKey(e)));
        foreach (var r in t.References)
        {
            if (GromaRef(r, t.Repo) is { } g)
            {
                links.Add(new("element", Element(g.Repo, g.Id)));
                continue;
            }
            var doc = DocId(r) is { } did ? Docs.FirstOrDefault(d => Cmp.Equals(d.Id, did)) : null;
            links.Add(doc is null ? new("reference", new(ItemKind.Reference, r, r, "", t.Repo, Checkout: CheckoutOf(t.Repo))) : new("doc", Item(doc)));
        }
        if (Named(t.Id) != t) return links;
        links.AddRange(Docs.Where(d => d.Tasks.Contains(t.Id, Cmp)).Select(d => new Link("doc", Item(d))));
        links.AddRange(EndedBy(t.Id));
        return links;
    }

    List<Link> ChangeLinks(WorkItem item)
    {
        var links = new List<Link>();
        links.AddRange(SlicesOf(item.Id, item.Repo).Select(t => new Link("task", Item(t))));
        var change = Changes.FirstOrDefault(c => Cmp.Equals(c.Name, item.Id) && c.Repo == item.Repo && !c.Archived)
            ?? Changes.First(c => Cmp.Equals(c.Name, item.Id) && c.Repo == item.Repo);
        foreach (var spec in SpecsOf(change))
        {
            var known = Specs.FirstOrDefault(s => Cmp.Equals(s.Id, spec) && s.Repo == item.Repo);
            // A spec an active change adds is not a living spec until the change is archived;
            // one an archived change named may since have been removed.
            links.Add(new("spec", known is not null ? Item(known)
                : change.Archived ? new(ItemKind.Spec, spec, spec, "not found", item.Repo, Checkout: item.Checkout)
                : Item(new WorkSpec(spec, item.Repo, change.Name))));
        }
        links.AddRange(Docs.Where(d => Cmp.Equals(d.Change, item.Id)).Select(d => new Link("doc", Item(d))));
        links.AddRange(EndedBy(Notices.ChangePrefix + item.Id));
        if (item.Repo is not null) links.AddRange(RepoDocs(item.Repo).Select(d => new Link("repo", Item(d))));
        return links;
    }

    /// <summary>The tasks labelled with a change, on a board that has slices of its store.</summary>
    IEnumerable<WorkTask> SlicesOf(string change, string? store) => Tasks.Where(t => HasSlices(t.Repo, store) && t.Labels.Contains(change, Cmp));

    List<Link> DecisionLinks(WorkItem item) =>
        Related(Decisions.First(d => d.Repo == item.Repo && Cmp.Equals(d.Id, item.Id))).Select(i => new Link(i.Kind switch
        {
            ItemKind.Doc when i.Id.StartsWith("repos/", StringComparison.Ordinal) => "repo",
            ItemKind.Reference => "reference",
            var k => k.ToString().ToLowerInvariant(),
        }, i)).ToList();

    List<Link> ElementLinks(WorkItem item) =>
        Tasks.Where(t => Names(t, item))
            .Select(t => new Link("task", Item(t)))
            .Concat(item.Repo is null ? [] : RepoDocs(item.Repo).Select(d => new Link("repo", Item(d))))
            .ToList();

    List<Link> SpecLinks(WorkItem item)
    {
        var changes = Changes.Where(c => c.Repo == item.Repo && SpecsOf(c).Contains(item.Id, Cmp)).ToList();
        var links = changes.Select(c => new Link("change", Item(c))).ToList();
        links.AddRange(changes.SelectMany(c => SlicesOf(c.Name, c.Repo).Select(t => new Link("task", Item(t), c.Name))));
        if (item.Repo is not null) links.AddRange(RepoDocs(item.Repo).Select(d => new Link("repo", Item(d))));
        return links;
    }

    List<Link> DocLinks(string id)
    {
        var doc = Docs.First(d => Cmp.Equals(d.Id, id));
        var links = new List<Link>();
        links.AddRange(doc.Tasks.Select(t => new Link("task", NamedOrMissing(t))));
        links.AddRange(Tasks.Where(t => t.References.Any(r => DocId(r) is { } did && Cmp.Equals(did, doc.Id)))
            .Select(t => new Link("task", Item(t))));
        if (doc.Change.Length > 0) links.AddRange(ChangeOrMissing(doc.Change));
        if (doc.Notice is { Until.Length: > 0 } n)
            links.AddRange(Notices.ChangeName(n.Until) is { } change ? ChangeOrMissing(change) : [new("task", NamedOrMissing(n.Until))]);
        links.AddRange(doc.Repos.SelectMany(RepoDocs).Select(d => new Link("repo", Item(d))));
        links.AddRange(Cites(doc).Select(i => new Link("cites", i)));

        if (doc.Type == "repo" && doc.Id.StartsWith("repos/", StringComparison.Ordinal))
        {
            var name = doc.Id["repos/".Length..];
            links.AddRange(Tasks.Where(t => t.Repo is null ? t.Labels.Contains(name, Cmp) : Cmp.Equals(t.Repo, name)).Select(t => new Link("task", Item(t))));
            links.AddRange(Changes.Where(c => Cmp.Equals(c.Repo, name)).Select(c => new Link("change", Item(c))));
            links.AddRange(Specs.Where(s => Cmp.Equals(s.Repo, name)).Select(s => new Link("spec", Item(s))));
        }
        return links;
    }

    /// <summary>The notices whose `until:` is <paramref name="until"/>, a task ID or `change:&lt;name&gt;`.</summary>
    IEnumerable<Link> EndedBy(string until) =>
        Docs.Where(d => Cmp.Equals(d.Notice?.Until, until)).Select(d => new Link("notice", Item(d)));

    IEnumerable<Link> ChangeOrMissing(string name)
    {
        var changes = Changes.Where(c => Cmp.Equals(c.Name, name)).ToList();
        return changes.Count > 0
            ? changes.Select(c => new Link("change", Item(c)))
            : [new("change", new(ItemKind.Change, name, name, "not found"))];
    }

    IEnumerable<WorkDoc> RepoDocs(string name) =>
        Docs.Where(d => d.Type == "repo" && Cmp.Equals(d.Id, "repos/" + name));

    WorkTask? TaskOn(string? board, string id) => Tasks.FirstOrDefault(t => t.Repo == board && Cmp.Equals(t.Id, id));

    /// <summary>
    /// The task an ID in one of the workspace's docs or decisions means: the one on its own board, else the one on
    /// the boards in targets/, whose prefixes differ (spec task-ids). Null when none, or more than one, has it.
    /// </summary>
    WorkTask? Named(string id) => TaskOn(null, id)
        ?? (Tasks.Where(t => t.Repo is not null && TargetBoards.Contains(t.Repo) && Cmp.Equals(t.Id, id)).Take(2).ToList() is [var one] ? one : null);

    WorkItem NamedOrMissing(string id) => Named(id) is { } t ? Item(t) : TaskOrMissing(id);

    WorkItem TaskOrMissing(string id, string? board = null) =>
        TaskOn(board, id) is { } t ? Item(t) : new(ItemKind.Task, id, "", "not on the board", board);
}
