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
    const string Keys = "↑↓ move  Enter open/follow  Bksp back  Tab pane  / filter  1-5 kind  0 all  r reload  q quit";

    readonly ViewModel model;
    readonly Func<WorkGraph> load;
    readonly string name;

    IApplication app = null!;
    Window win = null!;
    TextField filter = null!;
    Label kinds = null!, heading = null!, status = null!;
    ListView list = null!, links = null!;
    FrameView left = null!, right = null!;
    bool drawing;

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
        filter = new TextField { X = Pos.Right(filterLabel) + 1, Y = 0, Width = Dim.Fill() };
        kinds = new Label { X = 0, Y = 1, Width = Dim.Fill(), Height = 1 };
        left = new FrameView { X = 0, Y = 2, Width = Dim.Percent(45), Height = Dim.Fill(1) };
        list = new ListView { X = 0, Y = 0, Width = Dim.Fill(), Height = Dim.Fill() };
        left.Add(list);
        right = new FrameView { X = Pos.Right(left), Y = 2, Width = Dim.Fill(), Height = Dim.Fill(1), Title = "Links" };
        heading = new Label { X = 0, Y = 0, Width = Dim.Fill(), Height = Dim.Auto(DimAutoStyle.Text) };
        links = new ListView { X = 0, Y = Pos.Bottom(heading) + 1, Width = Dim.Fill(), Height = Dim.Fill() };
        right.Add(heading, links);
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

    /// <summary>Global keys. The filter line keeps its typing keys; Enter or Esc leaves it.</summary>
    bool OnKey(Key key)
    {
        if (filter.HasFocus)
        {
            if (key == Key.Esc && filter.Text.Length > 0)
            {
                filter.Text = "";
                return true;
            }
            if (key == Key.Enter || key == Key.Esc)
            {
                list.SetFocus();
                return true;
            }
            return false;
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
                .Append(Tab("0 all", model.Kind is null)));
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
        right.Title = $"Links ({all.Count})";
    }

    static string Tab(string text, bool on) => on ? $"[{text}]" : $" {text} ";

    static string Plural(ItemKind k) => k.ToString().ToLowerInvariant() + "s";
}
