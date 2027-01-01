using System.Collections.Concurrent;
using Factory.Cli.Backlog;
using Factory.Cli.Okf;
using Factory.Cli.Work;

namespace Factory.Cli.Tui;

/// <summary>
/// What `factory view` shows, without Terminal.Gui: the items of one list (a
/// kind, or one type of doc) that pass the filter, sorted, the selected item,
/// its links, and the jumps taken so far. Each list keeps its own filter text,
/// statuses shown, label and sort; only the task list starts with a status hidden.
/// The choice of All, Global or one repo (<see cref="Choice"/>) holds for every list.
/// The screen code in <see cref="ViewApp"/> only draws this and passes keys on.
/// It never changes an item: <see cref="UpdatesFor"/> names the owning tools'
/// commands, and the screen runs them.
/// </summary>
public sealed class ViewModel
{
    /// <summary>The lists with a number key (1 to 9), in that order. Fixed, so a number means the same in every workspace.</summary>
    public static readonly ItemList[] Numbered =
    [
        new(ItemKind.Task), new(ItemKind.Decision), new(ItemKind.Change), new(ItemKind.Spec),
        new(ItemKind.Doc, "idea"), new(ItemKind.Doc, "question"), new(ItemKind.Doc, "research"), new(ItemKind.Doc, "retrospective"),
        new(ItemKind.Notice),
    ];

    static readonly string[] Priorities = ["high", "medium", "low"];

    WorkGraph graph;
    Dictionary<(string? Repo, string Id), WorkTask> tasks = [];
    Dictionary<string, WorkDoc> docs = [];
    readonly Func<DateOnly> today;
    readonly Func<WorkItem, string> content;
    // Content is read off the UI thread; `generation` drops a read that a reload made stale.
    readonly ConcurrentDictionary<(ItemKind, string, string?), string> contents = new();
    int generation;
    readonly Stack<(RepoChoice Choice, State State, WorkItem Item)> history = new();
    // Each list keeps its own filter, quick filters and sort; "all" is keyed as Reference.
    readonly Dictionary<ItemList, State> states = [];

    /// <summary>What decides the rows: the list, filter text, hidden statuses, labels and sort.</summary>
    readonly record struct State(ItemList? List, string Filter, IReadOnlySet<string> Hidden, IReadOnlySet<string> Labels, SortBy Sort, bool Reversed);

    /// <param name="content">An item's full text as Markdown (<see cref="ItemContent"/>); asked once per item, then kept.</param>
    /// <param name="today">The date research goes stale against; the real one by default.</param>
    /// <param name="choice">The repo to open on; All by default.</param>
    public ViewModel(WorkGraph graph, Func<WorkItem, string>? content = null, Func<DateOnly>? today = null, RepoChoice choice = default)
    {
        Choice = choice;
        this.today = today ?? ResearchStatus.Today;
        this.graph = graph;
        this.content = content ?? (_ => "");
        Index();
        hidden = HiddenAtStart(List);
        Refresh(null);
    }

    /// <summary>Whose items the lists show.</summary>
    public RepoChoice Choice { get; private set; }

    /// <summary>All, Global, then each registered repo, in the order `[` and `]` step through.</summary>
    public List<RepoChoice> Choices() => [RepoChoice.All, RepoChoice.Global, .. graph.Repos.Select(RepoChoice.Of)];

    /// <summary>How many tasks <paramref name="choice"/> shows that are not done.</summary>
    public int OpenTasks(RepoChoice choice)
    {
        return graph.Tasks.Count(t => !t.Status.Equals(DoneOn(t.Repo), StringComparison.OrdinalIgnoreCase) && Shows(choice, graph.Item(t)));
    }

    /// <summary>What to say of the chosen repo when its own board or specs are not all shown: why, and what to do; "" when they are.</summary>
    public string ChoiceNote => Choice.Repo is { } repo ? graph.Unread.GetValueOrDefault(repo, "") : "";

    /// <summary>The done status of the board of <paramref name="repo"/> (null: the workspace's): its last.</summary>
    string DoneOn(string? repo) => graph.StatusesOf(repo) is { Count: > 0 } s ? s[^1] : "Done";

    /// <summary>Every board's task statuses: the workspace's in its order, then what the repos' own boards add.</summary>
    List<string> BoardStatuses() => graph.TaskStatuses.Concat(graph.RepoStatuses.Values.SelectMany(s => s)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>Shows the items of <paramref name="choice"/>; the list, its filters and sort stay, and so does the selected item when it is still listed.</summary>
    public void Choose(RepoChoice choice)
    {
        Choice = choice;
        Refresh(Selected);
    }

    /// <summary>Steps through <see cref="Choices"/>, around at the ends.</summary>
    public void CycleChoice(int step = 1)
    {
        var choices = Choices();
        Choose(choices[(choices.IndexOf(Choice) + step + choices.Count) % choices.Count]);
    }

    /// <summary>Whether <paramref name="choice"/> shows an item: with a repo chosen its own, and the notices for every repo.</summary>
    bool Shows(RepoChoice choice, WorkItem i)
    {
        if (choice == RepoChoice.All) return true;
        var owner = graph.OwnerOf(i);
        return choice.Repo is not { } repo ? owner.Global
            : owner.Repos.Contains(repo, StringComparer.OrdinalIgnoreCase) || (i.Kind == ItemKind.Notice && owner.Global);
    }

    /// <summary>The choice that shows an item the current one hides: its repo, Global, or All for one no other choice shows.</summary>
    RepoChoice ChoiceFor(WorkItem i) =>
        RegisteredRepo(i) is { } repo ? RepoChoice.Of(repo) : graph.OwnerOf(i).Global ? RepoChoice.Global : RepoChoice.All;

    /// <summary>The registered repo an item belongs to, the chosen one when it is among several; null for none.</summary>
    string? RegisteredRepo(WorkItem i)
    {
        var repos = graph.Repos.Where(r => graph.OwnerOf(i).Repos.Contains(r, StringComparer.OrdinalIgnoreCase)).ToList();
        return Choice.Repo is { } chosen && repos.Contains(chosen) ? chosen : repos.FirstOrDefault();
    }

    /// <summary>The repo whose groma map `g` opens for <paramref name="item"/>: the item's own, else the chosen one; null for the workspace's map.</summary>
    public string? RepoForMap(WorkItem? item) => (item is null ? null : RegisteredRepo(item)) ?? Choice.Repo;

    /// <summary>The list shown; null lists everything.</summary>
    public ItemList? List { get; private set; } = new(ItemKind.Task);

    /// <summary>The kind listed; null lists every kind.</summary>
    public ItemKind? Kind => List?.Kind;

    public string Filter { get; private set; } = "";

    // The statuses unchecked in the status popup ("" is no status). Kept as what is hidden, so a status new to the list shows.
    // Never changed in place: states and history share it.
    IReadOnlySet<string> hidden;

    /// <summary>True when the filter text names the statuses to show (`status:done`); it then decides alone, whatever is checked.</summary>
    public bool StatusTyped => Query.Parse(Filter).NamesStatus;

    // The labels checked in the label popup (tasks only); none is any label. Never changed in place, as with hidden.
    IReadOnlySet<string> labels = Names([]);

    public SortBy Sort { get; private set; } = SortBy.Board;
    public bool Reversed { get; private set; }

    public IReadOnlyList<WorkItem> Rows { get; private set; } = [];
    public WorkItem? Selected { get; private set; }
    public int SelectedIndex => Selected is null ? -1 : IndexOf(Selected);
    public IReadOnlyList<Link> Links => Selected is null ? [] : graph.Links(Selected);
    public bool CanGoBack => history.Count > 0;

    /// <summary>The selected item's full text as Markdown; a failed read is shown in its place.</summary>
    public string Content => Selected is { } i ? ContentOf(i) : "";

    /// <summary>The item's text if it has been read, else null; never reads.</summary>
    public string? CachedContent(WorkItem i) => contents.TryGetValue(Key(i), out var t) ? t : null;

    /// <summary>Reads the item's text, or returns it if read before. Safe to call off the UI thread.</summary>
    public string ContentOf(WorkItem i)
    {
        if (contents.TryGetValue(Key(i), out var text)) return text;
        var gen = Volatile.Read(ref generation);
        try { text = TaskOf(i) is { OnlyIn: { } place } && graph.ElsewhereText.TryGetValue((i.Repo, i.Id), out var raw)
                ? $"*Not on this board: read from {place}.*\n\n" + ItemContent.DocMarkdown(raw)
                : content(i); }
        catch (FactoryException e) { text = $"*Could not read it:* {e.Message}"; }
        if (gen == Volatile.Read(ref generation)) contents[Key(i)] = text;
        return text;
    }

    static (ItemKind, string, string?) Key(WorkItem i) => (i.Kind, i.Id, i.Repo);

    /// <summary>
    /// The lists the top bar shows: every numbered one, with or without items,
    /// then each other doc type with docs, in the registry's order, then types
    /// it does not know. The list shown stays, even when empty.
    /// </summary>
    public List<ItemList> Lists()
    {
        var present = graph.Docs.Select(graph.Item).Where(i => Shows(Choice, i)).Select(ListOf).ToHashSet();
        if (List is { } now) present.Add(now);
        return Numbered
            .Concat(present.Where(l => !Numbered.Contains(l))
                .OrderBy(l => Array.IndexOf(Registry.Types, l.DocType) is var n && n < 0 ? int.MaxValue : n)
                .ThenBy(l => l.DocType, StringComparer.Ordinal))
            .ToList();
    }

    /// <summary>Shows another list (null: everything), with the filters and sort it had when last shown.</summary>
    public void SetList(ItemList? next)
    {
        states[List ?? All] = Now;
        (List, Filter, hidden, labels, Sort, Reversed) = states.TryGetValue(next ?? All, out var kept)
            ? kept
            : new State(next, "", HiddenAtStart(next), Names([]), SortBy.Board, false);
        Refresh(Selected);
    }

    static readonly ItemList All = new(ItemKind.Reference);

    /// <summary>Steps through <see cref="Lists"/>, around at the ends; from everything, to the first or last.</summary>
    public void CycleList(int step = 1)
    {
        var lists = Lists();
        var at = List is { } now ? lists.IndexOf(now) + step : step > 0 ? 0 : -1;
        SetList(lists[(at + lists.Count) % lists.Count]);
    }

    /// <summary>The list an item is in.</summary>
    ItemList ListOf(WorkItem i) => new(i.Kind, DocOf(i)?.Type ?? "");

    public void SetFilter(string filter)
    {
        Filter = filter;
        Refresh(Selected);
    }

    /// <summary>Puts the list back as it starts: no filter text or label, its first statuses, and the board's order.</summary>
    public void ClearFilters()
    {
        Filter = "";
        hidden = HiddenAtStart(List);
        labels = Names([]);
        Sort = SortBy.Board;
        Reversed = false;
        Refresh(Selected);
    }

    /// <summary>The statuses of the list shown: the board's order for tasks, then the rest by name.</summary>
    public List<string> StatusChoices()
    {
        var present = graph.All().Where(i => InList(i)).Select(i => i.Status)
            .Where(st => st.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var order = Kind is null or ItemKind.Task ? BoardStatuses() : [];
        return order.Where(present.Contains).Concat(present.Where(st => !order.Contains(st)).Order(StringComparer.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>The labels on the tasks of the choice, by name; other kinds have none.</summary>
    public List<string> LabelChoices() => Kind is ItemKind.Task
        ? graph.Tasks.Where(t => Shows(Choice, graph.Item(t))).SelectMany(t => t.Labels).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList()
        : [];

    /// <summary>The task list starts without done tasks (each board's last status); every other list starts whole.</summary>
    HashSet<string> HiddenAtStart(ItemList? list) =>
        Names(list?.Kind is ItemKind.Task ? graph.RepoStatuses.Keys.Select(DoneOn).Prepend(DoneOn(null)) : []);

    static HashSet<string> Names(IEnumerable<string> names) => new(names, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The status popup's checkboxes, and whether each status is shown: for
    /// tasks every status of the board, in its order, then the others listed.
    /// "" stands for the items with no status, when others have one.
    /// </summary>
    public List<(string Status, bool Shown)> StatusBoxes()
    {
        var names = (Kind is ItemKind.Task ? BoardStatuses() : []).Concat(StatusChoices()).Concat(hidden.Where(s => s.Length > 0))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (names.Count > 0 && graph.All().Any(i => InList(i) && i.Status.Length == 0)) names.Add("");
        return names.Select(s => (s, !hidden.Contains(s))).ToList();
    }

    /// <summary>Hides the items with these statuses, and shows every other.</summary>
    public void HideStatuses(IEnumerable<string> statuses)
    {
        hidden = Names(statuses);
        Refresh(Selected);
    }

    /// <summary>Shows every status, or when all are shown hides those the list starts without.</summary>
    public void ToggleAllStatuses() => HideStatuses(hidden.Count > 0 ? [] : HiddenAtStart(List));

    /// <summary>The status filter in a few words: `any`, `not Done`, the statuses shown, `none`, or `as typed`.</summary>
    public string StatusSummary()
    {
        if (StatusTyped) return "as typed";
        if (hidden.Count == 0) return "any";
        var boxes = StatusBoxes();
        var shown = boxes.Where(b => b.Shown).Select(b => StatusName(b.Status)).ToList();
        var not = boxes.Where(b => !b.Shown).Select(b => StatusName(b.Status)).ToList();
        return shown.Count == 0 ? "none" : shown.Count < not.Count ? string.Join(", ", shown) : "not " + string.Join(", ", not);
    }

    /// <summary>What the view calls a status; items with none are under `no status`.</summary>
    public static string StatusName(string status) => status.Length > 0 ? status : "no status";

    /// <summary>The label popup's checkboxes, and whether each label is filtered on; one chosen for another repo stays, so it can be unchecked.</summary>
    public List<(string Label, bool Chosen)> LabelBoxes() => LabelChoices().Concat(labels)
        .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase)
        .Select(l => (l, labels.Contains(l))).ToList();

    /// <summary>Shows only the items with at least one of these labels; with none, labels hide nothing.</summary>
    public void FilterLabels(IEnumerable<string> chosen)
    {
        labels = Names(chosen);
        Refresh(Selected);
    }

    /// <summary>The labels filtered on, by name, or `any`.</summary>
    public string LabelSummary() => labels.Count == 0 ? "any" : string.Join(", ", labels.Order(StringComparer.OrdinalIgnoreCase));

    /// <summary>The sorts the listed kind offers; priority and updated are tasks only.</summary>
    public List<SortBy> SortChoices() => Kind is ItemKind.Task
        ? [SortBy.Board, SortBy.Id, SortBy.Status, SortBy.Title, SortBy.Priority, SortBy.Updated]
        : [SortBy.Board, SortBy.Id, SortBy.Status, SortBy.Title];

    public void CycleSort()
    {
        var choices = SortChoices();
        Sort = choices[(choices.IndexOf(Sort) + 1) % choices.Count];
        Refresh(Selected);
    }

    public void ReverseSort()
    {
        Reversed = !Reversed;
        Refresh(Selected);
    }

    public void Select(int index) => Selected = index >= 0 && index < Rows.Count ? Rows[index] : null;

    /// <summary>
    /// A fresh read of the workspace; the choice of repo, list, filters, sort and selection stay
    /// where they can. When the selected item is no longer listed (a task just
    /// set to Done), the one now in its place is selected.
    /// </summary>
    public void Reload(WorkGraph fresh)
    {
        var tasks = new ItemList(ItemKind.Task);
        var start = HiddenAtStart(tasks);
        graph = fresh;
        // A board read since may have another done status; a list still as it starts hides that too.
        if (List == tasks && start.SetEquals(hidden)) hidden = HiddenAtStart(tasks);
        if (states.TryGetValue(tasks, out var kept) && start.SetEquals(kept.Hidden)) states[tasks] = kept with { Hidden = HiddenAtStart(tasks) };
        Interlocked.Increment(ref generation);
        contents.Clear();
        Index();
        var (was, at) = (Selected, SelectedIndex);
        Refresh(was);
        if (was is not null && IndexOf(was) < 0 && Rows.Count > 0) Select(Math.Min(at, Rows.Count - 1));
    }

    /// <summary>
    /// Selects <paramref name="target"/>, switching to its list, and choosing its
    /// repo and clearing the filters when they hide it. Returns why it cannot, or null.
    /// </summary>
    public string? Jump(WorkItem target)
    {
        if (target.Kind == ItemKind.Reference)
            return $"{target.Id} is a reference, not an item";
        if (target.Kind == ItemKind.Element)
            return $"{target.Id} is a groma element, not listed here: {target.Open}";
        var found = graph.All().FirstOrDefault(i => Same(i, target));
        if (found is null)
            return $"{target.KindName} {target.Id} is not in this workspace" + (target.Status.Length > 0 ? $" ({target.Status})" : "");
        if (Selected is not null) history.Push((Choice, Now, Selected));
        Show(found);
        return null;
    }

    /// <summary>Returns to the item before the last jump; false when there is none.</summary>
    public bool Back()
    {
        if (history.Count == 0) return false;
        var (choice, state, item) = history.Pop();
        Choice = Choices().Contains(choice) ? choice : RepoChoice.All;
        (List, Filter, hidden, labels, Sort, Reversed) = state;
        Refresh(item);
        if (Selected is null || !Same(Selected, item)) Show(item);
        return true;
    }

    /// <summary>
    /// The updates the view offers for <paramref name="item"/>: a task's, an
    /// active change's, a notice's, or a groma element's (from the links); none for others,
    /// nor for a task that is only in another worktree or branch (its board is not this one).
    /// </summary>
    public List<Update> UpdatesFor(WorkItem item)
    {
        switch (item.Kind)
        {
            case ItemKind.Task when TaskOf(item) is { OnlyIn: not null }:
                return [];
            case ItemKind.Task when TaskOf(item) is { } t:
                var dependents = graph.Links(item).Where(l => l.Relation == "needed-by" && !Finished(l.Item.Status)).Select(l => l.Item.Id).ToList();
                return Updates.ForTask(t, graph.StatusesOf(t.Repo) is { Count: > 0 } statuses ? statuses : StatusChoices(), dependents, item.Checkout);
            case ItemKind.Change:
                return Updates.ForChange(item);
            case ItemKind.Notice:
                return Updates.ForNotice(item);
            case ItemKind.Element:
                return Updates.ForElement(item);
            default:
                return [];
        }
    }

    State Now => new(List, Filter, hidden, labels, Sort, Reversed);

    void Show(WorkItem item)
    {
        // An item that is gone since (Back) says nothing about whose it was.
        if (!Shows(Choice, item) && graph.All().Any(i => Same(i, item))) Choice = ChoiceFor(item);
        if (List is { } l && l != ListOf(item)) SetList(ListOf(item));
        Refresh(item);
        // Filters that hide the target go, its status first; the sort stays.
        if (IndexOf(item) < 0 && hidden.Contains(item.Status))
        {
            hidden = Names(hidden.Where(s => !string.Equals(s, item.Status, StringComparison.OrdinalIgnoreCase)));
            Refresh(item);
        }
        if (IndexOf(item) < 0) (Filter, labels) = ("", Names([]));
        Refresh(item);
    }

    void Index()
    {
        // Two boards can both have a TASK-1.
        tasks = graph.Tasks.GroupBy(t => TaskKey(t.Repo, t.Id)).ToDictionary(g => g.Key, g => g.First());
        docs = graph.Docs.ToDictionary(d => d.Id, StringComparer.Ordinal);
        // The chosen repo may have lost its registration.
        if (Choice != RepoChoice.All && !Choices().Contains(Choice)) Choice = RepoChoice.All;
    }

    void Refresh(WorkItem? keep)
    {
        var query = Query.Parse(Filter);
        var rows = graph.All().Where(i => InList(i)
            && (query.NamesStatus || !hidden.Contains(i.Status))
            && (labels.Count == 0 || LabelsOf(i).Any(labels.Contains))
            && query.Matches(i, LabelsOf(i)));
        Rows = Sorted(rows.ToList());
        var at = keep is null ? -1 : IndexOf(keep);
        Selected = at >= 0 ? Rows[at] : Rows.Count > 0 ? Rows[0] : null;
    }

    List<WorkItem> Sorted(List<WorkItem> rows)
    {
        var statuses = StatusChoices();
        var ids = Comparer<string>.Create(IdOrder.Compare);
        // The board's order and ID sort alone; every other sort breaks ties by ID, which stays ascending when reversed.
        Func<WorkItem, int>? rank = Sort switch
        {
            SortBy.Status => i => statuses.IndexOf(i.Status) is var n && n < 0 ? int.MaxValue : n,
            SortBy.Priority => i => Array.IndexOf(Priorities, TaskOf(i)?.Priority.ToLowerInvariant()) is var n && n < 0 ? int.MaxValue : n,
            _ => null,
        };
        IOrderedEnumerable<WorkItem>? sorted = Sort switch
        {
            SortBy.Status or SortBy.Priority => Reversed ? rows.OrderByDescending(rank!) : rows.OrderBy(rank!),
            SortBy.Title => Reversed ? rows.OrderByDescending(i => i.Title, StringComparer.OrdinalIgnoreCase) : rows.OrderBy(i => i.Title, StringComparer.OrdinalIgnoreCase),
            // Newest first; a task with no date goes last.
            SortBy.Updated => Reversed ? rows.OrderBy(i => TaskOf(i)?.Updated ?? "", StringComparer.Ordinal) : rows.OrderByDescending(i => TaskOf(i)?.Updated ?? "", StringComparer.Ordinal),
            _ => null,
        };
        if (sorted is not null) return sorted.ThenBy(i => i.Id, ids).ToList();
        var list = Sort == SortBy.Id ? rows.OrderBy(i => i.Id, ids).ToList() : rows.ToList();
        if (Reversed) list.Reverse();
        return list;
    }

    int IndexOf(WorkItem item)
    {
        for (var i = 0; i < Rows.Count; i++)
            if (Same(Rows[i], item)) return i;
        return -1;
    }

    static bool Same(WorkItem a, WorkItem b) =>
        a.Kind == b.Kind && a.Repo == b.Repo && string.Equals(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);

    Notice? NoticeOf(WorkItem i) => i.Kind == ItemKind.Notice ? graph.Docs.FirstOrDefault(d => d.Id == i.Id)?.Notice : null;

    /// <summary>Why a notice is inactive, or what ends an active one; "" when nothing does, and for other items.</summary>
    string NoticeNote(WorkItem i) => NoticeOf(i) switch
    {
        { Reason: { } reason } => reason,
        { WaitsOn: not "none" } n => $"until {n.WaitsOn}",
        _ => "",
    };

    WorkTask? TaskOf(WorkItem i) => i.Kind == ItemKind.Task ? tasks.GetValueOrDefault(TaskKey(i.Repo, i.Id)) : null;

    static (string?, string) TaskKey(string? repo, string id) => (repo, id.ToUpperInvariant());

    WorkDoc? DocOf(WorkItem i) => i.Kind == ItemKind.Doc ? docs.GetValueOrDefault(i.Id) : null;

    /// <summary>Whether the list shown holds the item, before its filters: of its kind and type, and of the choice.</summary>
    bool InList(WorkItem i) => (List is null || ListOf(i) == List) && Shows(Choice, i);

    /// <summary>What an item is called: a doc by its type, any other by its kind.</summary>
    string NameOf(WorkItem i) => ListOf(i).Name;

    /// <summary>An item's ID as the list shows it; in a doc type's own list its folder says nothing, so it goes.</summary>
    string ShownId(WorkItem i) => (Kind is ItemKind.Doc or ItemKind.Notice ? i.Id[(i.Id.LastIndexOf('/') + 1)..] : i.Id) + (i.Repo is null ? "" : $" ({i.Repo})");

    IReadOnlyList<string> LabelsOf(WorkItem i) => TaskOf(i)?.Labels ?? [];

    // ---------------------------------------------------------------- text

    /// <summary>One list row: ID, status and (for tasks) priority or (in a doc type's list) its own facts in columns, then the title.</summary>
    public List<Span> RowSpans(WorkItem i, Columns c)
    {
        var spans = new List<Span>();
        if (Kind is null) spans.Add(new(NameOf(i).PadRight(c.Name) + "  ", Tone.Kind));
        spans.Add(new(Fit(ShownId(i), c.Id) + "  ", Tone.Id));
        if (c.Status > 0) spans.Add(new(i.Status.PadRight(c.Status) + "  ", StatusTone(i.Status)));
        if (c.Badges > 0) spans.AddRange(FitSpans(BadgeSpans(i), c.Badges));
        if (c.Priority > 0)
        {
            var p = TaskOf(i)?.Priority ?? "";
            spans.Add(new((p.Length > 0 ? p : "-").PadRight(c.Priority) + "  ", PriorityTone(p)));
        }
        foreach (var (key, width) in c.Facts ?? [])
            spans.AddRange(FitSpans(DocOf(i) is { } d ? DocView.Cell(d, key, today()) : [], width));
        if (i.Title != i.Id) spans.Add(new(i.Title, Finished(i.Status) ? Tone.Muted : Tone.Text));
        return spans;
    }

    /// <summary>
    /// The badges after a task's status: its state in each other worktree or
    /// branch that differs from here (`wa: Done`), or just the place's name when
    /// the name holds the task's ID. A task only elsewhere starts with `only`.
    /// A notice has one: why it is inactive, or what ends it.
    /// </summary>
    public List<Span> BadgeSpans(WorkItem i)
    {
        if (NoticeNote(i) is { Length: > 0 } note) return [new(note, Tone.Subtle)];
        if (i.Kind != ItemKind.Task) return [];
        var spans = new List<Span>();
        if (TaskOf(i) is { OnlyIn: not null }) spans.Add(new("only ", Tone.Medium));
        var first = true;
        foreach (var e in graph.ElsewhereOf(i.Id, i.Repo))
        {
            if (!first) spans.Add(new("  ", Tone.Text));
            first = false;
            spans.Add(new(e.Place.Name, Tone.Label));
            if (e.Status.Length > 0) spans.Add(new($": {e.Status}", StatusTone(e.Status)));
        }
        return spans;
    }

    static int Length(IEnumerable<Span> spans) => spans.Sum(s => s.Text.Length);

    /// <summary>Spans cut or padded to <paramref name="width"/>, as <see cref="Fit"/> does for text, then two spaces.</summary>
    static List<Span> FitSpans(List<Span> spans, int width)
    {
        var fitted = new List<Span>();
        var left = Length(spans) <= width ? width : width - 1;
        foreach (var s in spans)
        {
            if (left <= 0) break;
            fitted.Add(s.Text.Length <= left ? s : s with { Text = s.Text[..left] });
            left -= Math.Min(left, s.Text.Length);
        }
        var used = Length(fitted);
        if (Length(spans) > width) fitted.Add(new("…", Tone.Muted));
        else if (used < width) fitted.Add(new(new string(' ', width - used), Tone.Text));
        fitted.Add(new("  ", Tone.Text));
        return fitted;
    }

    /// <summary>Pads <paramref name="text"/> to <paramref name="width"/>, or cuts it to fit with an ellipsis; the detail pane keeps the whole text.</summary>
    static string Fit(string text, int width) =>
        text.Length <= width ? text.PadRight(width) : width <= 1 ? text[..width] : text[..(width - 1)] + "…";

    /// <summary>One list row as plain text.</summary>
    public string RowText(WorkItem i, Columns c) => string.Concat(RowSpans(i, c).Select(s => s.Text)).TrimEnd();

    /// <summary>
    /// Column widths for the rows shown. <see cref="Facts"/> are the listed doc
    /// type's columns that hold a value.
    /// </summary>
    public readonly record struct Columns(int Id, int Status, int Priority, int Badges = 0, IReadOnlyList<(string Key, int Width)>? Facts = null, int Name = 0);

    /// <summary>Room for an ID: a prefix of 7, the hyphen and 16 digits. A task's ID never takes more, and no ID or name is cut below it.</summary>
    const int IdWidth = 24;

    /// <summary>No other column is cut below this, however narrow the list.</summary>
    const int Narrowest = 8;

    /// <summary>
    /// Columns as wide as their longest value while the rows fit in <paramref name="width"/>.
    /// When they do not, the widest give way, the title among them; kind, status, priority and the first <see cref="IdWidth"/> of an ID or name never do.
    /// </summary>
    public Columns RowColumns(int width = int.MaxValue)
    {
        int Longest(Func<WorkItem, int> length) => Rows.Select(length).DefaultIfEmpty(0).Max();
        var name = Kind is null ? Longest(i => NameOf(i).Length) : 0;
        var status = Longest(i => i.Status.Length);
        var priority = Rows.Any(i => i.Kind == ItemKind.Task) ? "medium".Length : 0;
        var id = Longest(i => i.Kind is ItemKind.Task ? Math.Min(IdWidth, ShownId(i).Length) : ShownId(i).Length);
        var badges = Longest(i => Length(BadgeSpans(i)));
        var facts = FactColumns();
        var title = Longest(i => i.Title != i.Id ? i.Title.Length : 0);

        // Two spaces follow every column but the title.
        int[] whole = [name, status, priority], others = [badges, .. facts.Select(f => f.Width), title];
        var room = width - whole.Sum() - 2 * (whole.Concat(others[..^1]).Count(w => w > 0) + 1);
        var most = Widest([id, .. others], room);
        if (Math.Min(IdWidth, id) is var least && most < least)
        {
            id = least;
            most = Widest(others, room - id);
        }
        else id = Math.Min(most, id);
        return new(id, status, priority, Math.Min(most, badges),
            facts.Select(f => (f.Key, Math.Min(most, f.Width))).ToList(), name);
    }

    /// <summary>The width to cut columns to so that together they fit in <paramref name="room"/>: those below an even share stay whole and leave the rest to the wider ones.</summary>
    static int Widest(int[] widths, int room)
    {
        Array.Sort(widths);
        for (var i = 0; i < widths.Length; i++)
        {
            var share = room / (widths.Length - i);
            if (widths[i] > share) return Math.Max(Narrowest, share);
            room -= widths[i];
        }
        return int.MaxValue;
    }

    List<(string Key, int Width)> FactColumns() => List is not { Kind: ItemKind.Doc } l ? [] : DocView.ColumnsOf(l.DocType)
        .Select(key => (Key: key, Width: Rows.Select(i => DocOf(i) is { } d ? Length(DocView.Cell(d, key, today())) : 0).DefaultIfEmpty(0).Max()))
        .Where(c => c.Width > 0).ToList();

    public static List<Span> LinkSpans(Link l)
    {
        var i = l.Item;
        var spans = new List<Span> { new(l.Relation.Replace('-', ' ').PadRight(12), Tone.Relation) };
        if (i.Kind == ItemKind.Reference) return [.. spans, new(i.Id, Tone.Subtle)];
        spans.Add(new($"{i.KindName} ", Tone.Kind));
        spans.Add(new(i.Id, Tone.Id));
        if (i.Repo is not null) spans.Add(new($" ({i.Repo})", Tone.Subtle));
        if (i.Status.Length > 0) spans.Add(new($"  {i.Status}", StatusTone(i.Status)));
        if (i.Reason is not null) spans.Add(new($" ({i.Reason})", Tone.Subtle));
        if (l.Via is not null) spans.Add(new($"  via {l.Via}", Tone.Subtle));
        if (i.Title.Length > 0 && i.Title != i.Id) spans.Add(new($"  {i.Title}", Finished(i.Status) ? Tone.Muted : Tone.Text));
        return spans;
    }

    public static string LinkText(Link l) => string.Concat(LinkSpans(l).Select(s => s.Text));

    /// <summary>The detail pane's heading, one list of spans per line.</summary>
    public List<List<Span>> HeadingSpans()
    {
        if (Selected is not { } i) return [[new(Rows.Count == 0 ? "Nothing matches." : "", Tone.Muted)]];
        var first = new List<Span> { new($"{NameOf(i)} ", Tone.Kind), new(i.Id, Tone.Id) };
        if (i.Repo is not null) first.Add(new($" (repo {i.Repo})", Tone.Subtle));
        if (i.Status.Length > 0) first.Add(new($"  {i.Status}", StatusTone(i.Status)));
        if (NoticeNote(i) is { Length: > 0 } note) first.Add(new($"  {note}", Tone.Subtle));
        if (TaskOf(i) is { Priority.Length: > 0 } t) first.Add(new($"  {t.Priority}", PriorityTone(t.Priority)));
        var lines = new List<List<Span>> { first };
        if (i.Title != i.Id && i.Title.Length > 0) lines.Add([new(i.Title, Tone.Title)]);
        if (NoticeOf(i) is { Repos.Count: > 0 } n) lines.Add([new("repos ", Tone.Muted), new(string.Join(", ", n.Repos), Tone.Label)]);
        if (DocOf(i) is { } doc) lines.AddRange(DocView.Heading(doc, today()));
        if (LabelsOf(i) is { Count: > 0 } labels) lines.Add([new("labels ", Tone.Muted), new(string.Join(", ", labels), Tone.Label)]);
        if (TaskOf(i) is { OnlyIn: { } only }) lines.Add([new($"not on this board; read from {only}", Tone.Medium)]);
        if (i.Kind == ItemKind.Task)
            foreach (var e in graph.ElsewhereOf(i.Id, i.Repo))
            {
                var line = new List<Span> { new("in ", Tone.Muted), new(e.Place.Detail, Tone.Subtle) };
                line.Add(e.Status.Length > 0 ? new($"  {e.Status}", StatusTone(e.Status)) : new("  (named after it)", Tone.Muted));
                lines.Add(line);
            }
        // A task only elsewhere is not on this board, so `backlog task view` cannot show it.
        if (TaskOf(i) is not { OnlyIn: not null }) lines.Add([new("open ", Tone.Muted), new(i.Open, Tone.Subtle)]);
        return lines;
    }

    public List<string> Heading() => HeadingSpans().Select(l => string.Concat(l.Select(s => s.Text))).ToList();

    /// <summary>The colour role of a status, across Backlog.md, OpenSpec and OKF words.</summary>
    public static Tone StatusTone(string status) => Squash(status) switch
    {
        "todo" or "draft" or "proposed" or "open" or "new" or "notasks" => Tone.Todo,
        "inprogress" or "active" or "review" or "inreview" => Tone.Doing,
        "done" or "complete" or "accepted" or "stable" or "promoted" => Tone.Done,
        "notontheboard" or "notfound" or "rejected" => Tone.Problem,
        "archived" or "superseded" or "deprecated" or "inactive" => Tone.Muted,
        _ => Tone.Subtle,
    };

    public static Tone PriorityTone(string priority) => priority.ToLowerInvariant() switch
    {
        "high" => Tone.High,
        "medium" => Tone.Medium,
        "low" => Tone.Low,
        _ => Tone.Muted,
    };

    static bool Finished(string status) => StatusTone(status) is Tone.Done or Tone.Muted;

    static string Squash(string s) => new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
}

/// <summary>Whose items the view shows: all, the global ones, or one registered repo's (<see cref="Repo"/>).</summary>
public readonly record struct RepoChoice
{
    public static readonly RepoChoice All;
    public static readonly RepoChoice Global = new() { IsGlobal = true };
    public static RepoChoice Of(string repo) => new() { Repo = repo };

    public string? Repo { get; private init; }
    public bool IsGlobal { get; private init; }

    /// <summary>What the view calls it.</summary>
    public string Name => Repo ?? (IsGlobal ? "Global" : "All");
}

/// <summary>One list of the view: a kind, or for knowledge docs one type ("" for a doc without one).</summary>
public readonly record struct ItemList(ItemKind Kind, string DocType = "")
{
    /// <summary>What one of its items is called.</summary>
    public string Name => DocType.Length > 0 ? DocType : Kind.ToString().ToLowerInvariant();

    /// <summary>What the list is called.</summary>
    public string Title => Registry.Headings.TryGetValue(Name, out var heading) ? heading.ToLowerInvariant() : Name + "s";
}

/// <summary>A run of text and its colour role; the screen maps roles to a palette.</summary>
public readonly record struct Span(string Text, Tone Tone);

/// <summary>Colour roles. Palette-free, so the model stays testable without Terminal.Gui.</summary>
public enum Tone { Text, Title, Muted, Subtle, Kind, Id, Relation, Label, Todo, Doing, Done, Problem, High, Medium, Low, Key }

/// <summary>How the list is ordered. Board keeps the owning tool's order.</summary>
public enum SortBy { Board, Id, Status, Title, Priority, Updated }

/// <summary>
/// The list filter: words or "quoted phrases" matched against an item's ID, title and status, plus
/// `status:X` (spaces and case ignored, so `status:todo` matches "To Do") and
/// `label:X`. A leading `-` excludes. Every word must match; `status:` or
/// `label:` terms given more than once match any of their values.
/// </summary>
public sealed class Query
{
    readonly List<(string Key, string Value, bool Not)> terms = [];

    /// <summary>True when a `status:X` term (not an excluded one) says which statuses to show.</summary>
    public bool NamesStatus => terms.Any(t => t.Key == "status" && !t.Not);

    public static Query Parse(string text)
    {
        var q = new Query();
        var words = Words(text);
        for (var i = 0; i < words.Count; i++)
        {
            var word = words[i];
            var not = word.StartsWith('-') && word.Length > 1;
            var w = not ? word[1..] : word;
            // `status: done` is read as `status:done`.
            if (w.EndsWith(':') && w[..^1].ToLowerInvariant() is "status" or "label" && i + 1 < words.Count)
                w += words[++i];
            var colon = w.IndexOf(':');
            var key = colon > 0 ? w[..colon].ToLowerInvariant() : "";
            if (key is "status" or "label" && colon < w.Length - 1)
                q.terms.Add((key, w[(colon + 1)..], not));
            else if (w.Length > 0)
                q.terms.Add(("", w, not));
        }
        return q;
    }

    /// <summary>Splits on spaces, keeping a "quoted phrase" (also after `status:` or `-`) as one word, without its quotes.</summary>
    static List<string> Words(string text)
    {
        var words = new List<string>();
        var word = new System.Text.StringBuilder();
        var quoted = false;
        foreach (var c in text)
        {
            if (c == '"') quoted = !quoted;
            else if (c == ' ' && !quoted)
            {
                if (word.Length > 0) words.Add(word.ToString());
                word.Clear();
            }
            else word.Append(c);
        }
        if (word.Length > 0) words.Add(word.ToString());
        return words;
    }

    public bool Matches(WorkItem item, IReadOnlyList<string> labels)
    {
        // Plain words each form their own group, so they all must match.
        foreach (var group in terms.GroupBy(t => (t.Key, t.Not, Word: t.Key == "" ? t.Value : "")))
        {
            var any = group.Any(t => Hit(t.Key, t.Value, item, labels));
            if (group.Key.Not ? any : !any) return false;
        }
        return true;
    }

    static bool Hit(string key, string value, WorkItem item, IReadOnlyList<string> labels) => key switch
    {
        "status" => Squash(item.Status).Contains(Squash(value), StringComparison.Ordinal),
        "label" => labels.Contains(value, StringComparer.OrdinalIgnoreCase),
        _ => item.Id.Contains(value, StringComparison.OrdinalIgnoreCase)
            || item.Title.Contains(value, StringComparison.OrdinalIgnoreCase)
            || item.Status.Contains(value, StringComparison.OrdinalIgnoreCase),
    };

    static string Squash(string s) =>
        new(s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
}
