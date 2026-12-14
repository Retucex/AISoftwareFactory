using Factory.Cli.Work;

namespace Factory.Cli.Tui;

/// <summary>
/// What `factory view` shows, without Terminal.Gui: the items of one kind that
/// pass the filter, the selected item, its links, and the jumps taken so far.
/// The screen code in <see cref="ViewApp"/> only draws this and passes keys on.
/// Read-only: it never changes an item.
/// </summary>
public sealed class ViewModel
{
    /// <summary>The kinds the list shows, in the order of their number keys (1 to 5).</summary>
    public static readonly ItemKind[] Kinds = [ItemKind.Task, ItemKind.Decision, ItemKind.Change, ItemKind.Spec, ItemKind.Doc];

    WorkGraph graph;
    readonly Func<WorkItem, string> content;
    readonly Dictionary<(ItemKind, string, string?), string> contents = [];
    readonly Stack<(ItemKind? Kind, string Filter, WorkItem Item)> history = new();

    /// <param name="content">An item's full text as Markdown (<see cref="ItemContent"/>); asked once per item, then kept.</param>
    public ViewModel(WorkGraph graph, Func<WorkItem, string>? content = null)
    {
        this.graph = graph;
        this.content = content ?? (_ => "");
        Refresh(null);
    }

    /// <summary>The kind listed; null lists every kind.</summary>
    public ItemKind? Kind { get; private set; } = ItemKind.Task;

    public string Filter { get; private set; } = "";
    public IReadOnlyList<WorkItem> Rows { get; private set; } = [];
    public WorkItem? Selected { get; private set; }
    public int SelectedIndex => Selected is null ? -1 : IndexOf(Selected);
    public IReadOnlyList<Link> Links => Selected is null ? [] : graph.Links(Selected);
    public bool CanGoBack => history.Count > 0;

    /// <summary>The selected item's full text as Markdown; a failed read is shown in its place.</summary>
    public string Content
    {
        get
        {
            if (Selected is not { } i) return "";
            var key = (i.Kind, i.Id, i.Repo);
            if (!contents.TryGetValue(key, out var text))
            {
                try { text = content(i); }
                catch (FactoryException e) { text = $"*Could not read it:* {e.Message}"; }
                contents[key] = text;
            }
            return text;
        }
    }

    public void SetKind(ItemKind? kind)
    {
        Kind = kind;
        Refresh(Selected);
    }

    public void SetFilter(string filter)
    {
        Filter = filter;
        Refresh(Selected);
    }

    public void Select(int index) => Selected = index >= 0 && index < Rows.Count ? Rows[index] : null;

    /// <summary>A fresh read of the workspace; the kind, filter and selection stay where they can.</summary>
    public void Reload(WorkGraph fresh)
    {
        graph = fresh;
        contents.Clear();
        Refresh(Selected);
    }

    /// <summary>
    /// Selects <paramref name="target"/>, switching to its kind and clearing
    /// the filter when they hide it. Returns why it cannot, or null.
    /// </summary>
    public string? Jump(WorkItem target)
    {
        if (target.Kind == ItemKind.Reference)
            return $"{target.Id} is a reference, not an item";
        var found = graph.All().FirstOrDefault(i => Same(i, target));
        if (found is null)
            return $"{target.KindName} {target.Id} is not in this workspace" + (target.Status.Length > 0 ? $" ({target.Status})" : "");
        if (Selected is not null) history.Push((Kind, Filter, Selected));
        Show(found);
        return null;
    }

    /// <summary>Returns to the item before the last jump; false when there is none.</summary>
    public bool Back()
    {
        if (history.Count == 0) return false;
        var (kind, filter, item) = history.Pop();
        Kind = kind;
        Filter = filter;
        Refresh(item);
        if (Selected is null || !Same(Selected, item)) Show(item);
        return true;
    }

    void Show(WorkItem item)
    {
        if (Kind is { } k && k != item.Kind) Kind = item.Kind;
        Refresh(item);
        if (IndexOf(item) < 0)
        {
            Filter = "";
            Refresh(item);
        }
    }

    void Refresh(WorkItem? keep)
    {
        var query = Query.Parse(Filter);
        Rows = graph.All().Where(i => (Kind is null || i.Kind == Kind) && query.Matches(i, LabelsOf(i))).ToList();
        var at = keep is null ? -1 : IndexOf(keep);
        Selected = at >= 0 ? Rows[at] : Rows.Count > 0 ? Rows[0] : null;
    }

    int IndexOf(WorkItem item)
    {
        for (var i = 0; i < Rows.Count; i++)
            if (Same(Rows[i], item)) return i;
        return -1;
    }

    static bool Same(WorkItem a, WorkItem b) =>
        a.Kind == b.Kind && a.Repo == b.Repo && string.Equals(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);

    IReadOnlyList<string> LabelsOf(WorkItem i) =>
        i.Kind == ItemKind.Task && graph.Tasks.FirstOrDefault(t => t.Id == i.Id) is { } t ? t.Labels : [];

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
        lines.Add("open: " + i.Open);
        return lines;
    }
}

/// <summary>
/// The list filter: words matched against an item's ID, title and status, plus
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
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < words.Length; i++)
        {
            var word = words[i];
            var not = word.StartsWith('-') && word.Length > 1;
            var w = not ? word[1..] : word;
            // `status: done` is read as `status:done`.
            if (w.EndsWith(':') && w[..^1].ToLowerInvariant() is "status" or "label" && i + 1 < words.Length)
                w += words[++i];
            var colon = w.IndexOf(':');
            var key = colon > 0 ? w[..colon].ToLowerInvariant() : "";
            if (key is "status" or "label" && colon < w.Length - 1)
                q.terms.Add((key, w[(colon + 1)..], not));
            else
                q.terms.Add(("", w, not));
        }
        return q;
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
