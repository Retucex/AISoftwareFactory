using Factory.Cli.Work;
using Terminal.Gui.App;
using Terminal.Gui.Input;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace Factory.Cli.Tui;

/// <summary>
/// The Terminal.Gui screen of `factory view` (decision-11): a filter line, the
/// list of items on the left, and the selected item with its links on the
/// right, or the list alone with that detail in a popup (`v` switches). All
/// state of what is listed lives in <see cref="ViewModel"/>; this only draws it, and
/// runs the updates the model names through the owning tools' commands.
/// Terminal.Gui code stays in this folder so the view can move to its own
/// binary later (knowledge/research/unified-work-view.md §6).
/// </summary>
public sealed class ViewApp
{
    // `l` filters tasks only, so it shows where it works.
    (string Key, string Does)[] Keys => popup
        ? [("Enter", "follow"), ("Bksp", "back"), ("Tab", "links/text"), ("e", "update"), ("g", "groma map"), ("v", "two panes"), ("Esc", "close"), ("q", "quit")]
        :
    [
        ("Enter", listOnly ? "open" : "links/follow"), ("v", listOnly ? "two panes" : "list only"), ("Bksp", "back"), ("Tab", "pane"), ("/", "filter"), ("R", "repo"), ("[/]", "previous/next repo"), ("s", "status"), ("S", "any status"), .. QuickKeys,
        ("o/O", "sort/reverse"), ("c", "clear"), ("e", "update"), ("g", "groma map"), ("1-9", "list"), ("t/T", "next/previous list"), ("0", "all"), ("r", "reload"), ("q/Esc", "quit"),
    ];

    (string, string)[] QuickKeys => model.Kind switch { ItemKind.Task => [("l", "label"), ("L", "any label")], _ => [] };

    readonly ViewModel model;
    readonly Func<WorkGraph> load;
    readonly Func<ToolCall, (int Code, string Stdout, string Stderr)> exec;
    readonly string name;
    readonly IReadOnlyList<string> watched;
    readonly Func<WorkItem?, WorkItem?, GromaHandOff.Result>? handOff;
    // Where `g` asked to run groma's map; Run returns it once the view has stopped.
    HandOffRequest? leaving;

    /// <summary>A request from `g`: run groma's map in <see cref="Cwd"/>, then come back in the same mode with link <see cref="Link"/> selected.</summary>
    public sealed record HandOffRequest(string Cwd, int? Link, bool ListOnly, bool Popup);

    /// <summary>The link to select, and focus, when the view comes back from groma.</summary>
    public int? ResumeLink { get; init; }

    /// <summary>Start with the list alone, at full width.</summary>
    public bool ListOnly { get => listOnly; init => listOnly = value; }

    /// <summary>Start with the selected item's popup open (list-only mode), when the view comes back from groma.</summary>
    public bool ResumePopup { get; init; }

    /// <summary>Reads what the model was not given yet, off the UI thread, once the first screen and its item are drawn; null when it has all.</summary>
    public Func<WorkGraph>? Rest { get; init; }

    /// <summary>Makes the initialised application to run in; tests give one with no terminal.</summary>
    public Func<IApplication> Screen { get; init; } = () => Application.Create().Init();

    IApplication app = null!;
    Window win = null!;
    TextField filter = null!;
    SpanView kinds = null!, heading = null!, status = null!;
    ListView list = null!, links = null!;
    Markdown text = null!;
    FrameView left = null!, right = null!;
    // Where the top bar's status filter is among its spans.
    int statusAt;
    bool drawing;
    // The list's width its columns were sized to.
    int filledAt;
    // List-only mode: the detail pane is hidden, or drawn over the list while popup is true.
    bool listOnly, popup;
    // A dialog is open: keys go to it, not to OnKey. An update is running: no second one.
    bool modal, busy;
    // Bumped on every selection; a text read or draw for an older one is dropped.
    int textRequest;
    // The reference or element whose text the pane shows in place of the selected item's.
    WorkItem? peeked;
    // The quit confirmation, while it is open: OnKey answers it.
    Dialog? quitting;
    // A change on disk is being read (reloading), or came in while that, an update or a dialog was under way (pending).
    bool reloading, pending;
    // Bumped on every read shown; a read that began before the last one is older, and dropped.
    int shownReads;
    // What the status line last said of the chosen repo.
    string choiceNote = "";
    BoardWatch? watch;
    // After a reload that kept the same item, the text's scroll position to put back.
    int? keepAt;
    // How long the watched folders must be quiet before the view reads them again.
    static readonly TimeSpan Settle = TimeSpan.FromMilliseconds(300);
    readonly StatusLine said = new();
    // The longest the rest waits for the first item's text, as while the selection keeps moving.
    static readonly TimeSpan RestAfter = TimeSpan.FromSeconds(1);
    bool restRead;
    // How long a one-off note stays before the key legend comes back.
    static readonly TimeSpan NoteFor = TimeSpan.FromSeconds(4);

    /// <param name="exec">Runs one owning tool's command and returns its exit code and output.</param>
    /// <param name="watched">The folders whose changes read the workspace again (<see cref="BoardWatch.Folders"/>).</param>
    public ViewApp(ViewModel model, Func<WorkGraph> load, Func<ToolCall, (int Code, string Stdout, string Stderr)> exec, string name,
        IReadOnlyList<string>? watched = null, Func<WorkItem?, WorkItem?, GromaHandOff.Result>? handOff = null)
    {
        this.handOff = handOff;
        this.watched = watched ?? [];
        this.model = model;
        this.load = load;
        this.exec = exec;
        this.name = name;
    }

    /// <summary>Runs the view until it quits (null) or `g` hands off to groma's map.</summary>
    public HandOffRequest? Run()
    {
        using var application = Screen();
        app = application;
        using var window = new Window { Title = $"factory view: {name}" };
        win = window;
        // Rosé Pine everywhere; subviews inherit the window's scheme.
        win.SetScheme(Palette.Scheme);

        var filterLabel = new Label { X = 0, Y = 0, Text = "Filter:" };
        // Out of the Tab and arrow-key order: only `/` or a mouse click focuses the filter.
        filter = new TextField { X = Pos.Right(filterLabel) + 1, Y = 0, Width = Dim.Fill(), TabStop = TabBehavior.NoStop };
        kinds = new SpanView { X = 0, Y = 1, Width = Dim.Fill(), Height = 1 };
        left = new FrameView { X = 0, Y = Pos.Bottom(kinds), Height = Dim.Fill(1) };
        list = new ListView { X = 0, Y = 0, Width = Dim.Fill(), Height = Dim.Fill() };
        left.Add(list);
        right = new FrameView { Title = "Links" };
        heading = new SpanView { X = 0, Y = 0, Width = Dim.Fill(), Height = 1 };
        links = new ListView { X = 0, Y = Pos.Bottom(heading) + 1, Width = Dim.Fill(), Height = 1 };
        // Plain code blocks: no SyntaxHighlighter, so TextMate's native Onigwrap is never needed.
        text = new Markdown { X = 0, Y = Pos.Bottom(links) + 1, Width = Dim.Fill(), Height = Dim.Fill(), CanFocus = true, ShowCopyButtons = false };
        right.Add(heading, links, text);
        status = new SpanView { X = 0, Y = Pos.AnchorEnd(1), Width = Dim.Fill(), Height = 1 };
        Say("");
        win.Add(filterLabel, filter, kinds, left, right, status);

        Arrange();

        win.ViewportChanged += (_, _) => FitBars();
        list.ViewportChanged += (_, _) => FitList();
        // The heading wraps, so its height follows the pane's width; the links' follows the pane's height.
        right.ViewportChanged += (_, _) =>
        {
            FitHeading();
            FitLinks();
        };
        // A mouse click behind the popup goes back to what it clicked.
        foreach (var behind in (View[])[list, filter])
            behind.HasFocusChanged += (_, _) => { if (popup && behind.HasFocus) ClosePopup(behind); };
        filter.TextChanged += (_, _) =>
        {
            if (drawing) return;
            model.SetFilter(filter.Text);
            // A typed `status:` takes over from the checked statuses, and the bar says so.
            if (kinds.Lines[0][statusAt] != StatusSpan())
            {
                kinds.Lines[0][statusAt] = StatusSpan();
                kinds.SetNeedsDraw();
                FitBars();
            }
            DrawList();
        };
        list.ValueChanged += (_, _) =>
        {
            if (drawing) return;
            model.Select(list.SelectedItem ?? -1);
            keepAt = null;
            DrawDetail();
        };
        list.Accepting += (_, e) =>
        {
            e.Handled = true;
            if (listOnly) OpenPopup();
            else FocusDetail();
        };
        links.Accepting += (_, e) =>
        {
            e.Handled = true;
            Follow();
        };
        app.Keyboard.KeyDown += (_, key) => key.Handled = OnKey(key);

        DrawAll();
        list.SetFocus();
        if (ResumePopup) OpenPopup();
        if (ResumeLink is int at && at < model.Links.Count)
        {
            links.SelectedItem = at;
            links.SetFocus();
        }
        SayChoice();
        using var watching = watch = new BoardWatch(watched, Settle, () => app.Invoke(Changed));
        // The first item's text comes first: reading the repos beside it would hold it up. With nothing to show it for, or the chosen repo waiting, at once.
        if (!right.Visible || model.Selected is null || model.ChoiceNote.Length > 0) app.Invoke(ReadRest);
        else app.AddTimeout(RestAfter, () => { ReadRest(); return false; });
        app.Run(win);
        return leaving;
    }

    /// <summary>Watches more folders, found while the workspace's repos are read; from any thread.</summary>
    public void Watch(IReadOnlyList<string> folders) => watch?.Add(folders);

    /// <summary>`g`: stop the view so groma's own map can have the terminal, or say why it cannot.</summary>
    void HandOff()
    {
        if (handOff is null || busy) return;
        int? at = links.HasFocus && links.SelectedItem is int i && i < model.Links.Count ? i : null;
        var result = handOff(model.Selected, at is int a ? model.Links[a].Item : peeked);
        if (result.Cwd is null)
        {
            Say(result.Message ?? "");
            return;
        }
        leaving = new(result.Cwd, at, listOnly, popup);
        app.RequestStop(win);
    }

    /// <summary>Global keys. The filter line keeps its typing keys; Enter keeps the filter, Esc clears it, both return to the list.</summary>
    bool OnKey(Key key)
    {
        if (quitting is { } ask)
        {
            if (key == Key.Enter || key == Key.Esc || key == Key.Y || key == Key.Y.WithShift) ask.Data = true;
            app.RequestStop(ask);
            return true;
        }
        if (modal) return false;
        // Any key clears a message that lasts until one; the key's own handling may show another.
        if (said.KeyPressed()) DrawStatus();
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
        // Tab moves between the list and the links; the text joins only when it scrolls.
        if (key == Key.Tab || key == Key.Tab.WithShift)
        {
            var panes = new List<View>();
            if (!popup) panes.Add(list);
            if (right.Visible && model.Links.Count > 0) panes.Add(links);
            if (right.Visible && (panes.Count == 0 || text.LineCount > text.Viewport.Height)) panes.Add(text);
            var at = Math.Max(0, panes.FindIndex(p => p.HasFocus));
            panes[(at + (key.IsShift ? panes.Count - 1 : 1)) % panes.Count].SetFocus();
            return true;
        }
        if (key == Key.Esc)
        {
            if (popup) ClosePopup(list);
            else ConfirmQuit();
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
            if (peeked is not null)
            {
                ShowText();
                links.SetFocus();
                return true;
            }
            Note(model.Back() ? "" : "No earlier item.");
            DrawAll();
            SayChoice(again: false);
            if (popup) FocusDetail();
            return true;
        }
        if (key.IsCtrl || key.IsAlt) return false;
        // A key that changes the list shows it.
        if (popup && key.AsRune.Value is '/' or 'R' or '[' or ']' or 's' or 'S' or 'l' or 'L' or 't' or 'T' or 'c' or 'o' or 'O' or >= '0' and <= '9') ClosePopup(list);
        switch (key.AsRune.Value)
        {
            case 'q':
                app.RequestStop(win);
                return true;
            case '/':
                filter.SetFocus();
                return true;
            case 'v':
                listOnly = !listOnly;
                popup = false;
                Arrange();
                DrawAll();
                list.SetFocus();
                return true;
            case 'e':
                Update();
                return true;
            case 'g':
                HandOff();
                return true;
            case 'r':
                pending = false;
                Reread(load());
                Note("Reloaded.");
                DrawAll();
                SayChoice(again: false);
                return true;
            case 'R':
                PickRepo();
                return true;
            case '[' or ']':
                model.CycleChoice(key.AsRune.Value == ']' ? 1 : -1);
                DrawAll();
                SayChoice();
                return true;
            case 's':
                PickStatuses();
                return true;
            case 'S':
                model.ToggleAllStatuses();
                DrawAll();
                return true;
            case 'l':
                PickLabels();
                return true;
            case 'L':
                if (model.Kind != ItemKind.Task) Note("Only tasks have labels.");
                model.FilterLabels([]);
                DrawAll();
                return true;
            case 't' or 'T':
                model.CycleList(key.AsRune.Value == 't' ? 1 : -1);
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
                model.SetList(null);
                DrawAll();
                return true;
            case >= '1' and <= '9':
                model.SetList(ViewModel.Numbered[key.AsRune.Value - '1']);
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
        // A reference or groma element is not listed: its text shows in place of the item's.
        if (all[at].Item.Kind is ItemKind.Reference or ItemKind.Element)
        {
            Peek(all[at].Item);
            return;
        }
        var why = model.Jump(all[at].Item);
        if (why is not null)
        {
            Say(why);
            return;
        }
        Say("");
        DrawAll();
        SayChoice(again: false);
        if (popup) FocusDetail();
        else list.SetFocus();
    }

    /// <summary>Places the panes for the mode: side by side, or the list at full width with the detail hidden or over it.</summary>
    void Arrange()
    {
        left.Width = listOnly ? Dim.Fill() : Dim.Percent(45);
        right.X = listOnly ? Pos.Center() : Pos.Right(left);
        right.Y = Pos.Bottom(kinds) + (listOnly ? 1 : 0);
        right.Width = listOnly ? Dim.Percent(90) : Dim.Fill();
        right.Visible = !listOnly || popup;
        FitBars();
    }

    void OpenPopup()
    {
        if (model.Selected is null) return;
        popup = true;
        Arrange();
        DrawStatus();
        DrawDetail();
        FocusDetail();
    }

    void ClosePopup(View focus)
    {
        popup = false;
        focus.SetFocus();
        Arrange();
        DrawStatus();
        DrawDetail();
    }

    /// <summary>Moves to the selected item's links, or to its text when it has none.</summary>
    void FocusDetail()
    {
        if (model.Links.Count > 0) links.SetFocus();
        else text.SetFocus();
    }

    /// <summary>Shows a fresh read of the workspace; returns whether the selected item is still the same. The popup closes when it is not.</summary>
    bool Reread(WorkGraph fresh)
    {
        var before = model.Selected;
        shownReads++;
        model.Reload(fresh);
        var same = before is not null && model.Selected is { } now && now.Kind == before.Kind && now.Repo == before.Repo
            && string.Equals(now.Id, before.Id, StringComparison.OrdinalIgnoreCase);
        if (popup && !same) ClosePopup(list);
        return same;
    }

    /// <summary>Shows a link's text in the text pane until Backspace or another selection.</summary>
    void Peek(WorkItem item, bool quietly = false)
    {
        var request = ++textRequest;
        peeked = item;
        right.Title = $"{item.KindName} {item.Id}";
        if (model.CachedContent(item) is { } cached) SetText(cached);
        else
        {
            if (keepAt is null) SetText("");
            Task.Run(() =>
            {
                var read = model.ContentOf(item);
                app.Invoke(() => { if (request == textRequest) SetText(read); });
            });
        }
        if (quietly) return;
        text.SetFocus();
        Note($"Showing {item.Id}; Bksp returns to {model.Selected?.Id}.");
    }

    /// <summary>Asks before quitting: Enter, Esc or y quits, any other key stays.</summary>
    void ConfirmQuit()
    {
        using var dialog = new Dialog { Title = "Quit", Width = 34, Height = 5 };
        dialog.SetScheme(Palette.Scheme);
        dialog.Add(new Label { X = Pos.Center(), Y = 0, Text = "Quit factory view?" },
            new Label { X = Pos.Center(), Y = 1, Text = "Enter, Esc or y: quit" });
        quitting = dialog;
        try { app.Run(dialog); }
        finally { quitting = null; }
        if (dialog.Data is true) app.RequestStop(win);
        else if (pending) Changed();
    }

    /// <summary>
    /// Offers the updates for the selected item, or for the groma element
    /// selected in the links, asks for what the update needs, and runs it.
    /// </summary>
    void Update()
    {
        if (busy)
        {
            Note("An update is still running.");
            return;
        }
        var at = links.SelectedItem ?? -1;
        var target = links.HasFocus && at >= 0 && at < model.Links.Count && model.Links[at].Item.Kind == ItemKind.Element
            ? model.Links[at].Item
            : model.Selected;
        if (target is null) return;
        var updates = model.UpdatesFor(target);
        if (updates.Count == 0)
        {
            Say($"The view has no updates for {(target.Kind == ItemKind.Change ? "an archived change" : $"a {target.KindName}")}; open it with {target.Open}");
            return;
        }
        if (Pick($"Update {target.KindName} {target.Id}", updates.Select(u => u.Name).ToList()) is not { } n) return;
        var u = updates[n];
        if (u.Shown is { } shown)
        {
            Modal(() => MessageBox.Query(app, u.Name, shown, "OK"));
            return;
        }
        if (u.Ask == Ask.Choice && u.Choices.Count == 0)
        {
            Note($"{u.Name}: nothing to choose from.");
            return;
        }
        var answer = u.Ask switch
        {
            Ask.Choice => Pick($"{u.Name}: {target.Id}", u.Choices) is { } c ? u.Choices[c] : null,
            Ask.Text => Prompt($"{u.Name}: {target.Id}", u.Initial),
            Ask.Confirm => Modal(() => MessageBox.Query(app, u.Name, u.Question, "Cancel", "Archive")) == 1 ? "" : null,
            _ => "",
        };
        if (answer is null) return;
        if (Updates.Check(u, answer) is { } why)
        {
            Say(why);
            return;
        }
        Execute(u, u.Steps(answer));
    }

    /// <summary>Runs the steps off the UI thread, then reloads the list if they wrote; a failure is shown and reloads nothing.</summary>
    void Execute(Update u, IReadOnlyList<Step> steps)
    {
        busy = true;
        Show($"Running {steps[0].Do.Text}", StatusLine.Lasts.Replaced);
        Task.Run(() =>
        {
            var outcome = Updates.Run(steps, exec);
            WorkGraph? fresh = null;
            string? reloadError = null;
            if (outcome.Ok && u.Writes)
            {
                try { fresh = load(); }
                catch (FactoryException e) { reloadError = e.Message; }
            }
            app.Invoke(() =>
            {
                busy = false;
                // The update's own writes are read below; a change from elsewhere meanwhile is in that read too.
                if (fresh is not null) pending = false;
                if (!outcome.Ok)
                {
                    Say($"{u.Name} failed.");
                    Modal(() => MessageBox.ErrorQuery(app, $"{u.Name} failed", outcome.Message, "OK"));
                    return;
                }
                if (fresh is not null)
                {
                    Reread(fresh);
                    DrawAll();
                    SayChoice(again: false);
                }
                var last = outcome.Message.Split('\n')[^1];
                if (reloadError is not null) Say($"Done, but reloading failed: {reloadError}");
                else Note(last.Length > 0 ? $"Done: {last}" : "Done.");
                if (pending) Changed();
            });
        });
    }

    /// <summary>The repo popup: All, Global and each registered repo, with its open tasks.</summary>
    void PickRepo()
    {
        var choices = model.Choices();
        var width = choices.Max(c => c.Name.Length);
        if (Pick("Show the items of", choices.Select(c => $"{c.Name.PadRight(width)}  {model.OpenTasks(c)} open").ToList(), choices.IndexOf(model.Choice)) is not { } n) return;
        model.Choose(choices[n]);
        DrawAll();
        SayChoice();
    }

    /// <summary>
    /// Says why the chosen repo's own board or specs are not shown, until the next key; nothing when they are.
    /// With <paramref name="again"/> false only when that changed, as after a read.
    /// </summary>
    void SayChoice(bool again = true)
    {
        var note = model.ChoiceNote;
        if (note == choiceNote && !again) return;
        if (note.Length > 0 || (choiceNote.Length > 0 && said.Message == choiceNote)) Say(note);
        choiceNote = note;
    }

    /// <summary>A list to pick from, starting on <paramref name="at"/>; returns the index picked, or null on Esc or Cancel.</summary>
    int? Pick(string title, IReadOnlyList<string> choices, int at = 0)
    {
        using var dialog = new Dialog { Title = title };
        dialog.SetScheme(Palette.Scheme);
        var width = Math.Clamp(Math.Max(title.Length, choices.Max(c => c.Length)) + 2, 24, 70);
        var pick = new ListView
        {
            Width = width, Height = Math.Min(choices.Count, 12),
            Source = new SpanListSource(choices.Select(c => new List<Span> { new(c, Tone.Text) }).ToList()),
        };
        int? chosen = null;
        pick.Accepting += (_, e) =>
        {
            e.Handled = true;
            chosen = pick.SelectedItem;
            app.RequestStop(dialog);
        };
        dialog.Add(pick);
        dialog.AddButton(new Button { Text = "Cancel" });
        dialog.AddButton(new Button { Text = "OK", IsDefault = true });
        pick.SelectedItem = at;
        pick.SetFocus();
        Modal(() => app.Run(dialog));
        if (chosen is null && dialog.Result == 1) chosen = pick.SelectedItem;
        return chosen is >= 0 && chosen < choices.Count ? chosen : null;
    }

    /// <summary>The status popup: a checkbox per status of the list.</summary>
    void PickStatuses()
    {
        var boxes = model.StatusBoxes();
        if (boxes.Count == 0)
        {
            Note("Nothing listed here has a status.");
            return;
        }
        if (Check("Statuses to show", boxes.Select(b => (new Span(ViewModel.StatusName(b.Status), ViewModel.StatusTone(b.Status)), b.Shown)).ToList()) is not { } shown) return;
        model.HideStatuses(boxes.Where((_, i) => !shown[i]).Select(b => b.Status));
        DrawAll();
    }

    /// <summary>The label popup: a checkbox per label of the tasks; none checked is any label.</summary>
    void PickLabels()
    {
        var boxes = model.Kind is ItemKind.Task ? model.LabelBoxes() : [];
        if (boxes.Count == 0)
        {
            Note(model.Kind is ItemKind.Task ? "No task here has a label." : "Only tasks have labels.");
            return;
        }
        if (Check("Labels to show (none: any)", boxes.Select(b => (new Span(b.Label, Tone.Label), b.Chosen)).ToList(), clears: true) is not { } chosen) return;
        model.FilterLabels(boxes.Where((_, i) => chosen[i]).Select(b => b.Label));
        DrawAll();
    }

    /// <summary>
    /// A list of checkboxes. Space or a click checks, and with <paramref name="clears"/> `c` unchecks all; returns what
    /// is checked on Enter or OK, or null on Esc or Cancel.
    /// </summary>
    bool[]? Check(string title, IReadOnlyList<(Span Name, bool On)> boxes, bool clears = false)
    {
        var on = boxes.Select(b => b.On).ToArray();
        var hint = clears ? "Space: check   c: clear   Enter: apply" : "Space: check   Enter: apply";
        using var dialog = new Dialog { Title = title };
        dialog.SetScheme(Palette.Scheme);
        List<Span> Row(int i) => [new(on[i] ? "[x] " : "[ ] ", Tone.Key), boxes[i].Name];
        var rows = boxes.Select((_, i) => Row(i)).ToList();
        var pick = new ListView
        {
            Width = Math.Clamp(boxes.Max(b => b.Name.Text.Length) + 6, hint.Length, 70), Height = Math.Min(boxes.Count, 12),
            Source = new SpanListSource(rows),
            // Typing would search the rows, which all start with a box, and take `c` before KeyDown sees it.
            KeystrokeNavigator = null,
        };
        var apply = false;
        void Set(int i, bool value)
        {
            on[i] = value;
            rows[i] = Row(i);
            pick.SetNeedsDraw();
        }
        void Toggle(int i)
        {
            if (i < 0 || i >= rows.Count) return;
            Set(i, !on[i]);
            pick.SelectedItem = i;
        }
        pick.KeyDown += (_, key) =>
        {
            if (key == Key.Space) Toggle(pick.SelectedItem ?? -1);
            else if (clears && key.AsRune.Value == 'c') for (var i = 0; i < on.Length; i++) Set(i, false);
            else return;
            key.Handled = true;
        };
        // The list's own click only selects a row, and its double click would apply; here each click checks.
        pick.MouseEvent += (_, mouse) =>
        {
            if (!mouse.Flags.HasFlag(MouseFlags.LeftButtonClicked) && !mouse.Flags.HasFlag(MouseFlags.LeftButtonDoubleClicked)) return;
            mouse.Handled = true;
            if (mouse.Position is { } at) Toggle(at.Y + pick.Viewport.Y);
        };
        pick.Accepting += (_, e) =>
        {
            e.Handled = true;
            apply = true;
            app.RequestStop(dialog);
        };
        dialog.Add(pick, new Label { Y = Pos.Bottom(pick) + 1, Text = hint });
        dialog.AddButton(new Button { Text = "Cancel" });
        dialog.AddButton(new Button { Text = "OK", IsDefault = true });
        pick.SelectedItem = 0;
        pick.SetFocus();
        Modal(() => app.Run(dialog));
        return apply || dialog.Result == 1 ? on : null;
    }

    /// <summary>A line of text to enter; returns it, or null on Esc or Cancel.</summary>
    string? Prompt(string title, string initial)
    {
        using var dialog = new Dialog { Title = title };
        dialog.SetScheme(Palette.Scheme);
        var field = new TextField { Width = Math.Clamp(title.Length + 10, 40, 70), Text = initial };
        string? entered = null;
        field.Accepting += (_, e) =>
        {
            e.Handled = true;
            entered = field.Text;
            app.RequestStop(dialog);
        };
        dialog.Add(field);
        dialog.AddButton(new Button { Text = "Cancel" });
        dialog.AddButton(new Button { Text = "OK", IsDefault = true });
        field.SetFocus();
        Modal(() => app.Run(dialog));
        return entered ?? (dialog.Result == 1 ? field.Text : null);
    }

    void Modal(Action show) => Modal(() => { show(); return 0; });

    T Modal<T>(Func<T> show)
    {
        modal = true;
        try { return show(); }
        finally
        {
            modal = false;
            if (pending) Changed();
        }
    }

    /// <summary>
    /// Something the view reads changed on disk (another session, an editor, a
    /// checkout): read the workspace again off the UI thread, keeping the
    /// selection, the link and the text's scroll where they can stay. Waits
    /// while an update runs or a dialog is open.
    /// </summary>
    void Changed() => Read(load);

    /// <summary>Reads <see cref="Rest"/>, the first time it is asked.</summary>
    void ReadRest()
    {
        if (Rest is null || restRead) return;
        restRead = true;
        Read(Rest);
    }

    /// <summary>Reads off the UI thread and shows the result, as <see cref="Changed"/> says.</summary>
    void Read(Func<WorkGraph> read)
    {
        if (busy || modal || quitting is not null || reloading)
        {
            pending = true;
            return;
        }
        pending = false;
        reloading = true;
        var before = shownReads;
        Task.Run(() =>
        {
            WorkGraph? fresh = null;
            string? error = null;
            try { fresh = read(); }
            catch (FactoryException e) { error = e.Message; }
            app.Invoke(() =>
            {
                reloading = false;
                // An update started meanwhile reads the workspace itself when it ends, and a dialog keeps what is behind it.
                if (busy || modal || quitting is not null)
                {
                    pending = true;
                    return;
                }
                // Since `r` or an update read it again, this read is the older one.
                if (before == shownReads)
                {
                    if (fresh is null) Note($"Reading the change failed: {error}");
                    else Reload(fresh);
                }
                if (pending) Changed();
            });
        });
    }

    void Reload(WorkGraph fresh)
    {
        var (link, scroll, peek) = (links.SelectedItem, text.Viewport.Y, peeked);
        var same = Reread(fresh);
        keepAt = same && right.Visible ? scroll : null;
        DrawAll();
        SayChoice(again: false);
        if (!same || !right.Visible) return;
        if (link is { } l && l < model.Links.Count) links.SelectedItem = l;
        if (peek is not null)
        {
            keepAt = scroll;
            Peek(peek, quietly: true);
        }
    }

    /// <summary>Shows a message the user must read until the next key press, or the key legend when it is empty.</summary>
    void Say(string message) => Show(message, StatusLine.Lasts.Key);

    /// <summary>Shows a one-off note until the next key press or <see cref="NoteFor"/>, then the key legend.</summary>
    void Note(string message)
    {
        var number = Show(message, StatusLine.Lasts.KeyOrTimeout);
        if (message.Length == 0) return;
        app.AddTimeout(NoteFor, () =>
        {
            if (said.TimedOut(number)) DrawStatus();
            return false;
        });
    }

    int Show(string message, StatusLine.Lasts lasts)
    {
        var number = said.Show(message, lasts);
        DrawStatus();
        return number;
    }

    void DrawStatus()
    {
        status.Lines = said.Message.Length > 0 ? [[new(said.Message, Tone.Text)]] : [Legend()];
        FitBars();
    }

    List<Span> Legend() => Keys.SelectMany(k => new Span[] { new(SpanView.Whole(k.Key), Tone.Key), new(SpanView.Whole($" {k.Does}") + "   ", Tone.Muted) }).ToList();

    Span StatusSpan() => model.StatusSummary() is var s && s == "any" ? new("any   ", Tone.Subtle) : new(s + "   ", Tone.Doing);

    void DrawAll()
    {
        drawing = true;
        try
        {
            if (filter.Text != model.Filter) filter.Text = model.Filter;
            var bar = new List<Span>
            {
                new(SpanView.Whole("repo "), Tone.Muted),
                new(SpanView.Whole(model.Choice.Name) + "   ", model.Choice == RepoChoice.All ? Tone.Subtle : Tone.Label),
                new(SpanView.Whole("│  "), Tone.Muted),
            };
            foreach (var l in model.Lists().Select(l => (ItemList?)l).Append(null))
            {
                var on = model.List == l;
                // A list without a number is reached with `t`.
                var n = l is { } some ? Array.IndexOf(ViewModel.Numbered, some) + 1 : 0;
                if (l is null || n > 0) bar.Add(new(SpanView.Whole($"{n} "), on ? Tone.Key : Tone.Muted));
                bar.Add(new((l?.Title ?? "all") + "   ", on ? Tone.Title : Tone.Subtle));
            }
            bar.Add(new(SpanView.Whole("│  "), Tone.Muted));
            bar.Add(new(SpanView.Whole("status "), Tone.Muted));
            statusAt = bar.Count;
            bar.Add(StatusSpan());
            if (model.Kind is ItemKind.Task)
            {
                bar.Add(new(SpanView.Whole("label "), Tone.Muted));
                bar.Add(model.LabelSummary() is var s && s == "any" ? new("any   ", Tone.Subtle) : new(s + "   ", Tone.Label));
            }
            bar.Add(new(SpanView.Whole("sort "), Tone.Muted));
            bar.Add(new(model.Sort.ToString().ToLowerInvariant() + (model.Reversed ? " (reversed)" : ""),
                model.Sort == SortBy.Board && !model.Reversed ? Tone.Subtle : Tone.Doing));
            kinds.Lines = [bar];
        }
        finally { drawing = false; }
        // The legend depends on the list shown.
        DrawStatus();
        DrawList();
    }

    /// <summary>The rows, in columns sized to the list; before the first layout it has no width, and the resize that follows fills it again.</summary>
    void FillList()
    {
        filledAt = list.Viewport.Width;
        var columns = filledAt > 0 ? model.RowColumns(filledAt) : model.RowColumns();
        list.Source = new SpanListSource(model.Rows.Select(i => model.RowSpans(i, columns)).ToList());
    }

    /// <summary>Sizes the columns again when the list's width changed, leaving the selection and the scroll position as they were.</summary>
    void FitList()
    {
        // Scrolling changes the viewport too.
        if (drawing || list.Viewport.Width == filledAt) return;
        drawing = true;
        try
        {
            var y = list.Viewport.Y;
            FillList();
            if (model.SelectedIndex >= 0) list.SelectedItem = model.SelectedIndex;
            list.Viewport = list.Viewport with { Y = y };
        }
        finally { drawing = false; }
    }

    void DrawList()
    {
        drawing = true;
        try
        {
            FillList();
            left.Title = $"{model.List?.Title ?? "all"} ({model.Rows.Count})";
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
        if (!right.Visible)
        {
            // Nothing to draw, and no item's text to read, until the popup opens.
            textRequest++;
            peeked = null;
            return;
        }
        heading.Lines = model.HeadingSpans();
        FitHeading();
        var all = model.Links;
        links.Source = new SpanListSource(all.Count == 0 && model.Selected is not null
            ? [[new("No linked items.", Tone.Muted)]]
            : all.Select(ViewModel.LinkSpans).ToList());
        FitLinks();
        // A fresh source selects nothing; start on the first link so focus lands on a row and Enter follows it.
        links.SelectedItem = all.Count > 0 ? 0 : null;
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
        if (peeked is not null)
        {
            peeked = null;
            right.Title = $"Links ({model.Links.Count})";
        }
        var item = model.Selected;
        if (item is null)
        {
            SetText("");
            return;
        }
        // After a reload that kept the item, the old text stays until the new one is read: no blank flash.
        if (model.CachedContent(item) is null && keepAt is null) SetText("");
        app.AddTimeout(TimeSpan.FromMilliseconds(120), () =>
        {
            if (request != textRequest) return false;
            if (model.CachedContent(item) is { } cached) Shown(cached);
            else Task.Run(() =>
            {
                var read = model.ContentOf(item);
                app.Invoke(() => { if (request == textRequest) Shown(read); });
            });
            return false;
        });
    }

    /// <summary>The selected item's text is there; whatever was left for after it can start.</summary>
    void Shown(string markdown)
    {
        SetText(markdown);
        ReadRest();
    }

    void SetText(string markdown)
    {
        text.Text = markdown;
        var y = Math.Clamp(keepAt ?? 0, 0, Math.Max(0, text.LineCount - text.Viewport.Height));
        keepAt = null;
        text.Viewport = text.Viewport with { Y = y };
    }

    /// <summary>The top bar and the key legend wrap when the terminal is too narrow for them; the panes take what is left between.</summary>
    void FitBars()
    {
        var width = win.Viewport.Width;
        if (width <= 0) return;
        kinds.Height = Math.Max(1, kinds.RowsAt(width));
        // A short message keeps the legend's height, so the panes do not jump when it comes and goes.
        var below = Math.Max(status.RowsAt(width), SpanView.Wrap(Legend(), width).Count);
        status.Height = below;
        status.Y = Pos.AnchorEnd(below);
        left.Height = Dim.Fill(below);
        right.Height = Dim.Fill(below + (listOnly ? 1 : 0));
    }

    void FitHeading()
    {
        var width = right.Viewport.Width;
        heading.Height = width > 0 ? Math.Max(1, heading.RowsAt(width)) : heading.Lines.Count;
    }

    /// <summary>Links take up to a third of the pane; the item's text gets the rest.</summary>
    void FitLinks() => links.Height = Math.Clamp(model.Links.Count, 1, Math.Max(3, right.Viewport.Height / 3));
}
