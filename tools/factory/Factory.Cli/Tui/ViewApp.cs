using System.Collections.ObjectModel;
using Factory.Cli.Work;
using Terminal.Gui.App;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace Factory.Cli.Tui;

/// <summary>
/// The Terminal.Gui screen of `factory view` (decision-11): a filter line, the
/// list of items on the left, and the selected item with its links on the
/// right. All state lives in <see cref="ViewModel"/>; this only draws it.
/// Terminal.Gui code stays in this folder so the view can move to its own
/// binary later (knowledge/research/unified-work-view.md §6).
/// </summary>
public sealed class ViewApp
{
    const string Keys = "Enter links/follow  Bksp back  Tab pane  / filter  s/S status  l/L label  c clear  o sort  O reverse  1-5 kind  0 all  r reload  q quit";

    readonly ViewModel model;
    readonly Func<WorkGraph> load;
    readonly string name;

    IApplication app = null!;
    Window win = null!;
    TextField filter = null!;
    Label kinds = null!, heading = null!, status = null!;
    ListView list = null!, links = null!;
    Markdown text = null!;
    FrameView left = null!, right = null!;
    bool drawing;
    // Bumped on every selection; a text read or draw for an older one is dropped.
    int textRequest;

    public ViewApp(ViewModel model, Func<WorkGraph> load, string name)
    {
        this.model = model;
        this.load = load;
        this.name = name;
    }

    public void Run()
    {
        using var application = Application.Create().Init();
        app = application;
        using var window = new Window { Title = $"factory view: {name}" };
        win = window;

        var filterLabel = new Label { X = 0, Y = 0, Text = "Filter:" };
        // Out of the Tab and arrow-key order: only `/` or a mouse click focuses the filter.
        filter = new TextField { X = Pos.Right(filterLabel) + 1, Y = 0, Width = Dim.Fill(), TabStop = TabBehavior.NoStop };
        kinds = new Label { X = 0, Y = 1, Width = Dim.Fill(), Height = 1 };
        left = new FrameView { X = 0, Y = 2, Width = Dim.Percent(45), Height = Dim.Fill(1) };
        list = new ListView { X = 0, Y = 0, Width = Dim.Fill(), Height = Dim.Fill() };
        left.Add(list);
        right = new FrameView { X = Pos.Right(left), Y = 2, Width = Dim.Fill(), Height = Dim.Fill(1), Title = "Links" };
        heading = new Label { X = 0, Y = 0, Width = Dim.Fill(), Height = Dim.Auto(DimAutoStyle.Text) };
        links = new ListView { X = 0, Y = Pos.Bottom(heading) + 1, Width = Dim.Fill(), Height = 1 };
        // Plain code blocks: no SyntaxHighlighter, so TextMate's native Onigwrap is never needed.
        text = new Markdown { X = 0, Y = Pos.Bottom(links) + 1, Width = Dim.Fill(), Height = Dim.Fill(), CanFocus = true, ShowCopyButtons = false };
        right.Add(heading, links, text);
        status = new Label { X = 0, Y = Pos.AnchorEnd(1), Width = Dim.Fill(), Height = 1, Text = Keys };
        win.Add(filterLabel, filter, kinds, left, right, status);

        filter.TextChanged += (_, _) =>
        {
            if (drawing) return;
            model.SetFilter(filter.Text);
            DrawList();
        };
        list.ValueChanged += (_, _) =>
        {
            if (drawing) return;
            model.Select(list.SelectedItem ?? -1);
            DrawDetail();
        };
        list.Accepting += (_, e) =>
        {
            e.Handled = true;
            if (model.Links.Count > 0) links.SetFocus();
            else text.SetFocus();
        };
        links.Accepting += (_, e) =>
        {
            e.Handled = true;
            Follow();
        };
        app.Keyboard.KeyDown += (_, key) => key.Handled = OnKey(key);

        DrawAll();
        list.SetFocus();
        app.Run(win);
    }

    /// <summary>Global keys. The filter line keeps its typing keys; Enter keeps the filter, Esc clears it, both return to the list.</summary>
    bool OnKey(Key key)
    {
        if (filter.HasFocus)
        {
            if (key == Key.Esc) filter.Text = "";
            if (key == Key.Enter || key == Key.Esc)
            {
                list.SetFocus();
                return true;
            }
            return false;
        }
        if (key == Key.Tab || key == Key.Tab.WithShift)
        {
            View[] panes = [list, links, text];
            var at = Array.FindIndex(panes, p => p.HasFocus);
            panes[(Math.Max(at, 0) + (key.IsShift ? 2 : 1)) % 3].SetFocus();
            return true;
        }
        if (text.HasFocus && Scroll(key)) return true;
        // At either end of a list, an arrow key would move focus to the next view; keep it in the list.
        foreach (var l in (ListView[])[list, links])
        {
            if (!l.HasFocus) continue;
            var last = (l.Source?.Count ?? 0) - 1;
            if ((key == Key.CursorUp && (l.SelectedItem ?? 0) <= 0) || (key == Key.CursorDown && (l.SelectedItem ?? 0) >= last))
                return true;
        }
        if (key == Key.Backspace)
        {
            Say(model.Back() ? "" : "No earlier item.");
            DrawAll();
            return true;
        }
        if (key.IsCtrl || key.IsAlt) return false;
        switch (key.AsRune.Value)
        {
            case 'q':
                app.RequestStop(win);
                return true;
            case '/':
                filter.SetFocus();
                return true;
            case 'r':
                model.Reload(load());
                Say("Reloaded.");
                DrawAll();
                return true;
            case 's' or 'S':
                model.CycleStatus(key.AsRune.Value == 's' ? 1 : -1);
                DrawAll();
                return true;
            case 'l' or 'L':
                if (model.LabelChoices().Count == 0) Say("Only tasks have labels.");
                model.CycleLabel(key.AsRune.Value == 'l' ? 1 : -1);
                DrawAll();
                return true;
            case 'c':
                model.ClearFilters();
                DrawAll();
                return true;
            case 'o':
                model.CycleSort();
                DrawAll();
                return true;
            case 'O':
                model.ReverseSort();
                DrawAll();
                return true;
            case '0':
                model.SetKind(null);
                DrawAll();
                return true;
            case >= '1' and <= '5':
                model.SetKind(ViewModel.Kinds[key.AsRune.Value - '1']);
                DrawAll();
                return true;
        }
        return false;
    }

    /// <summary>The Markdown view binds no scroll keys, so the text pane scrolls here.</summary>
    bool Scroll(Key key)
    {
        var page = Math.Max(1, text.Viewport.Height - 1);
        var max = Math.Max(0, text.LineCount - text.Viewport.Height);
        int? by = key == Key.CursorDown ? 1 : key == Key.CursorUp ? -1
            : key == Key.PageDown || key == Key.Space ? page : key == Key.PageUp ? -page
            : key == Key.Home ? -text.Viewport.Y : key == Key.End ? max - text.Viewport.Y : null;
        if (by is not { } n) return false;
        text.ScrollVertical(Math.Clamp(text.Viewport.Y + n, 0, max) - text.Viewport.Y);
        return true;
    }

    void Follow()
    {
        var at = links.SelectedItem ?? -1;
        var all = model.Links;
        if (at < 0 || at >= all.Count) return;
        var why = model.Jump(all[at].Item);
        if (why is not null)
        {
            Say(why);
            return;
        }
        Say("");
        DrawAll();
        list.SetFocus();
    }

    void Say(string message) => status.Text = message.Length > 0 ? message : Keys;

    void DrawAll()
    {
        drawing = true;
        try
        {
            if (filter.Text != model.Filter) filter.Text = model.Filter;
            kinds.Text = string.Join("  ", ViewModel.Kinds.Select((k, i) => Tab($"{i + 1} {Plural(k)}", model.Kind == k))
                .Append(Tab("0 all", model.Kind is null))) + "  │  " + model.Describe();
        }
        finally { drawing = false; }
        DrawList();
    }

    void DrawList()
    {
        drawing = true;
        try
        {
            var width = model.IdWidth();
            list.SetSource(new ObservableCollection<string>(model.Rows.Select(i => model.RowText(i, width))));
            left.Title = $"{(model.Kind is { } k ? Plural(k) : "all")} ({model.Rows.Count})";
            if (model.SelectedIndex >= 0)
            {
                list.SelectedItem = model.SelectedIndex;
                list.EnsureSelectedItemVisible();
            }
        }
        finally { drawing = false; }
        DrawDetail();
    }

    void DrawDetail()
    {
        var lines = model.Heading();
        heading.Text = string.Join("\n", lines);
        var all = model.Links;
        links.SetSource(new ObservableCollection<string>(all.Count == 0 && model.Selected is not null
            ? ["No linked items."]
            : all.Select(ViewModel.LinkText)));
        // Links take up to a third of the pane; the item's text gets the rest.
        links.Height = Math.Clamp(all.Count, 1, Math.Max(3, right.Viewport.Height / 3));
        right.Title = $"Links ({all.Count})";
        ShowText();
    }

    /// <summary>
    /// Shows the selected item's text once the selection has rested a moment,
    /// reading it off the UI thread, so holding an arrow key does not wait on
    /// a `backlog` or `openspec` call (or a long render) for every row passed.
    /// </summary>
    void ShowText()
    {
        var request = ++textRequest;
        var item = model.Selected;
        if (item is null)
        {
            SetText("");
            return;
        }
        if (model.CachedContent(item) is null) SetText("");
        app.AddTimeout(TimeSpan.FromMilliseconds(120), () =>
        {
            if (request != textRequest) return false;
            if (model.CachedContent(item) is { } cached) SetText(cached);
            else Task.Run(() =>
            {
                var read = model.ContentOf(item);
                app.Invoke(() => { if (request == textRequest) SetText(read); });
            });
            return false;
        });
    }

    void SetText(string markdown)
    {
        text.Text = markdown;
        text.Viewport = text.Viewport with { Y = 0 };
    }

    static string Tab(string text, bool on) => on ? $"[{text}]" : $" {text} ";

    static string Plural(ItemKind k) => k.ToString().ToLowerInvariant() + "s";
}
