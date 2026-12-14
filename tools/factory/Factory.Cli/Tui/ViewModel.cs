using System.Collections.Concurrent;
using Factory.Cli.Backlog;
using Factory.Cli.Work;

namespace Factory.Cli.Tui;

/// <summary>
/// What `factory view` shows, without Terminal.Gui: the items of one kind that
/// pass the filter, sorted, the selected item, its links, and the jumps taken
/// so far. Each kind keeps its own filter text, quick filters and sort.
/// The screen code in <see cref="ViewApp"/> only draws this and passes keys on.
/// Read-only: it never changes an item.
/// </summary>
public sealed class ViewModel
{
    /// <summary>The kinds the list shows, in the order of their number keys (1 to 5).</summary>
    public static readonly ItemKind[] Kinds = [ItemKind.Task, ItemKind.Decision, ItemKind.Change, ItemKind.Spec, ItemKind.Doc];

    static readonly string[] Priorities = ["high", "medium", "low"];

    WorkGraph graph;
    Dictionary<string, WorkTask> tasks = [];
    readonly Func<WorkItem, string> content;
    // Content is read off the UI thread; `generation` drops a read that a reload made stale.
    readonly ConcurrentDictionary<(ItemKind, string, string?), string> contents = new();
    int generation;
    readonly Stack<(State State, WorkItem Item)> history = new();
    // Each kind keeps its own filter, quick filters and sort; "all" is keyed as Reference.
    readonly Dictionary<ItemKind, State> states = [];

    /// <summary>What decides the rows: kind, filter text, quick filters and sort.</summary>
    readonly record struct State(ItemKind? Kind, string Filter, string? Status, string? Label, SortBy Sort, bool Reversed);

    /// <param name="content">An item's full text as Markdown (<see cref="ItemContent"/>); asked once per item, then kept.</param>
    public ViewModel(WorkGraph graph, Func<WorkItem, string>? content = null)
    {
        this.graph = graph;
        this.content = content ?? (_ => "");
        Index();
        Refresh(null);
    }

    /// <summary>The kind listed; null lists every kind.</summary>
    public ItemKind? Kind { get; private set; } = ItemKind.Task;

    public string Filter { get; private set; } = "";

    /// <summary>The quick status filter: exactly this status, or null for any.</summary>
    public string? StatusFilter { get; private set; }

    /// <summary>The quick label filter (tasks only): this label, or null for any.</summary>
    public string? LabelFilter { get; private set; }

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
        try { text = content(i); }
        catch (FactoryException e) { text = $"*Could not read it:* {e.Message}"; }
        if (gen == Volatile.Read(ref generation)) contents[Key(i)] = text;
        return text;
    }

    static (ItemKind, string, string?) Key(WorkItem i) => (i.Kind, i.Id, i.Repo);

    /// <summary>Lists another kind, with the filters and sort it had when last listed.</summary>
    public void SetKind(ItemKind? kind)
    {
        states[Kind ?? ItemKind.Reference] = Now;
        Kind = kind;
        (_, Filter, StatusFilter, LabelFilter, Sort, Reversed) =
            states.GetValueOrDefault(kind ?? ItemKind.Reference, new State(kind, "", null, null, SortBy.Board, false));
        Refresh(Selected);
    }

    public void SetFilter(string filter)
    {
        Filter = filter;
        Refresh(Selected);
    }

    /// <summary>Clears the filter text and both quick filters.</summary>
    public void ClearFilters()
    {
        Filter = "";
        StatusFilter = LabelFilter = null;
        Refresh(Selected);
    }

    /// <summary>The statuses of the listed kind: the board's order for tasks, then the rest by name.</summary>
    public List<string> StatusChoices()
    {
        var present = graph.All().Where(i => Kind is null || i.Kind == Kind).Select(i => i.Status)
            .Where(st => st.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var order = Kind is null or ItemKind.Task ? graph.TaskStatuses : [];
        return order.Where(present.Contains).Concat(present.Where(st => !order.Contains(st)).Order(StringComparer.OrdinalIgnoreCase)).ToList();
    }

    /// <summary>The labels on tasks, by name; other kinds have none.</summary>
    public List<string> LabelChoices() => Kind is ItemKind.Task
        ? graph.Tasks.SelectMany(t => t.Labels).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList()
        : [];

    /// <summary>Steps the quick status filter through <see cref="StatusChoices"/> and back to any.</summary>
    public void CycleStatus(int step = 1)
    {
        StatusFilter = Cycle(StatusChoices(), StatusFilter, step);
        Refresh(Selected);
    }

    /// <summary>Steps the quick label filter through <see cref="LabelChoices"/> and back to any.</summary>
    public void CycleLabel(int step = 1)
    {
        LabelFilter = Cycle(LabelChoices(), LabelFilter, step);
        Refresh(Selected);
    }

    static string? Cycle(List<string> choices, string? now, int step)
    {
        if (choices.Count == 0) return null;
        // Position 0 is "any"; 1..n are the choices.
        var at = now is null ? 0 : choices.IndexOf(now) + 1;
        var next = ((at + step) % (choices.Count + 1) + choices.Count + 1) % (choices.Count + 1);
        return next == 0 ? null : choices[next - 1];
    }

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

    /// <summary>A fresh read of the workspace; the kind, filters, sort and selection stay where they can.</summary>
    public void Reload(WorkGraph fresh)
    {
        graph = fresh;
        Interlocked.Increment(ref generation);
        contents.Clear();
        Index();
        Refresh(Selected);
    }

    /// <summary>
    /// Selects <paramref name="target"/>, switching to its kind and clearing
    /// the filters when they hide it. Returns why it cannot, or null.
    /// </summary>
    public string? Jump(WorkItem target)
    {
        if (target.Kind == ItemKind.Reference)
            return $"{target.Id} is a reference, not an item";
        var found = graph.All().FirstOrDefault(i => Same(i, target));
        if (found is null)
            return $"{target.KindName} {target.Id} is not in this workspace" + (target.Status.Length > 0 ? $" ({target.Status})" : "");
        if (Selected is not null) history.Push((Now, Selected));
        Show(found);
        return null;
    }

    /// <summary>Returns to the item before the last jump; false when there is none.</summary>
    public bool Back()
    {
        if (history.Count == 0) return false;
        var (state, item) = history.Pop();
        (Kind, Filter, StatusFilter, LabelFilter, Sort, Reversed) = state;
        Refresh(item);
        if (Selected is null || !Same(Selected, item)) Show(item);
        return true;
    }

    State Now => new(Kind, Filter, StatusFilter, LabelFilter, Sort, Reversed);

    void Show(WorkItem item)
    {
        if (Kind is { } k && k != item.Kind) SetKind(item.Kind);
        Refresh(item);
        if (IndexOf(item) < 0) ClearFilters();
        Refresh(item);
    }

    void Index() => tasks = graph.Tasks.GroupBy(t => t.Id, StringComparer.OrdinalIgnoreCase)
        .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

    void Refresh(WorkItem? keep)
    {
        var query = Query.Parse(Filter);
        var rows = graph.All().Where(i => (Kind is null || i.Kind == Kind)
            && (StatusFilter is null || string.Equals(i.Status, StatusFilter, StringComparison.OrdinalIgnoreCase))
            && (LabelFilter is null || LabelsOf(i).Contains(LabelFilter, StringComparer.OrdinalIgnoreCase))
            && query.Matches(i, LabelsOf(i)));
        Rows = Sorted(rows.ToList());
        var at = keep is null ? -1 : IndexOf(keep);
        Selected = at >= 0 ? Rows[at] : Rows.Count > 0 ? Rows[0] : null;
    }

    List<WorkItem> Sorted(List<WorkItem> rows)
    {
        var statuses = StatusChoices();
        var ids = Comparer<string>.Create(IdOrder.Compare);
        // OrderBy is stable, so equal keys keep the board's order.
        IEnumerable<WorkItem> sorted = Sort switch
        {
            SortBy.Id => rows.OrderBy(i => i.Id, ids),
            SortBy.Status => rows.OrderBy(i => statuses.IndexOf(i.Status) is var n && n < 0 ? int.MaxValue : n),
            SortBy.Title => rows.OrderBy(i => i.Title, StringComparer.OrdinalIgnoreCase),
            SortBy.Priority => rows.OrderBy(i => Array.IndexOf(Priorities, TaskOf(i)?.Priority.ToLowerInvariant()) is var n && n < 0 ? int.MaxValue : n),
            // Newest first; a task with no date goes last.
            SortBy.Updated => rows.OrderByDescending(i => TaskOf(i)?.Updated ?? "", StringComparer.Ordinal),
            _ => rows,
        };
        var list = sorted.ToList();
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

    WorkTask? TaskOf(WorkItem i) => i.Kind == ItemKind.Task ? tasks.GetValueOrDefault(i.Id) : null;

    IReadOnlyList<string> LabelsOf(WorkItem i) => TaskOf(i)?.Labels ?? [];

    /// <summary>The quick filters and sort, for the screen's filter line.</summary>
    public string Describe()
    {
        var parts = new List<string> { $"status: {StatusFilter ?? "any"}" };
        if (Kind is ItemKind.Task) parts.Add($"label: {LabelFilter ?? "any"}");
        parts.Add($"sort: {Sort.ToString().ToLowerInvariant()}{(Reversed ? " (reversed)" : "")}");
        return string.Join("   ", parts);
    }

    // ---------------------------------------------------------------- text

    /// <summary>One list row: the ID padded to <paramref name="idWidth"/>, the status and the title.</summary>
    public string RowText(WorkItem i, int idWidth)
    {
        var id = (Kind is null ? $"{i.KindName} {i.Id}" : i.Id) + (i.Repo is null ? "" : $" ({i.Repo})");
        var title = i.Title != i.Id ? i.Title : "";
        var status = i.Status.Length > 0 ? $"[{i.Status}] " : "";
        return $"{id.PadRight(idWidth)}  {status}{title}".TrimEnd();
    }

    /// <summary>The width of the widest row ID, for <see cref="RowText"/>; a few long doc IDs do not widen it past 24.</summary>
    public int IdWidth() =>
        Math.Min(24, Rows.Select(i => (Kind is null ? i.KindName.Length + 1 : 0) + i.Id.Length + (i.Repo is null ? 0 : i.Repo.Length + 3))
            .DefaultIfEmpty(0).Max());

    public static string LinkText(Link l)
    {
        var i = l.Item;
        var rel = l.Relation.Replace('-', ' ').PadRight(10);
        if (i.Kind == ItemKind.Reference) return $"{rel}  {i.Id}";
        var title = i.Title.Length > 0 && i.Title != i.Id ? $": {i.Title}" : "";
        var status = i.Status.Length > 0 ? $" [{i.Status}]" : "";
        var repo = i.Repo is null ? "" : $" ({i.Repo})";
        return $"{rel}  {i.KindName} {i.Id}{repo}{title}{status}";
    }

    /// <summary>The detail pane's heading lines for the selected item.</summary>
    public List<string> Heading()
    {
        if (Selected is not { } i) return [Rows.Count == 0 ? "Nothing matches." : ""];
        var lines = new List<string>
        {
            $"{i.KindName} {i.Id}" + (i.Repo is null ? "" : $" (repo {i.Repo})") + (i.Status.Length > 0 ? $"  [{i.Status}]" : ""),
        };
        if (i.Title != i.Id && i.Title.Length > 0) lines.Add(i.Title);
        if (LabelsOf(i) is { Count: > 0 } labels) lines.Add("labels: " + string.Join(", ", labels));
        if (TaskOf(i) is { Priority.Length: > 0 } t) lines.Add("priority: " + t.Priority);
        lines.Add("open: " + i.Open);
        return lines;
    }
}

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
