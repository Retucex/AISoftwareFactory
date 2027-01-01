using Factory.Cli.Tui;
using Factory.Cli.Work;
using Terminal.Gui.App;
using Terminal.Gui.Input;

namespace Factory.Tests;

// The screen of `factory view`, run without a terminal: keys in, screen text out.
public class ViewAppTests
{
    static WorkTask T(string id, params string[] deps) => new(id, $"Task {id}", "To Do", [], null, deps, []);

    static WorkGraph Graph(params WorkTask[] tasks) => new()
    {
        Tasks = tasks, TaskStatuses = ["To Do", "Done"], Decisions = [], Changes = [],
        Specs = [new("imu", null)], Docs = [], DeltaSpecs = _ => [],
    };

    static ViewModel Model() => new(Graph(T("T-1", "T-2"), T("T-2"), T("T-3")), i => $"Text of {i.Id}.");

    /// <summary>One key to press, after <paramref name="Do"/>, once the screen shows <paramref name="Shows"/> and not <paramref name="Hides"/>.</summary>
    internal sealed record Step(string Shows, string Hides, Key Press, Action? Do = null);

    /// <summary>Runs the view through the steps; a screen that never comes fails with the last one seen. Returns what Run does.</summary>
    internal static ViewApp.HandOffRequest? Play(Func<Func<IApplication>, ViewApp> make, params Step[] steps) => PlayAt(120, make, steps);

    internal static ViewApp.HandOffRequest? PlayAt(int width, Func<Func<IApplication>, ViewApp> make, params Step[] steps)
    {
        var at = 0;
        var last = "";
        var deadline = DateTime.UtcNow.AddSeconds(20);
        IApplication Screen()
        {
            var app = Application.Create().Init("ansi");
            app.Driver!.SetScreenSize(width, 30);
            // Each tick books the next before it presses a key: a key that opens a dialog returns only once the dialog closes.
            void Tick() => app.AddTimeout(TimeSpan.FromMilliseconds(20), () =>
            {
                Tick();
                last = app.Driver!.ToString() ?? "";
                if (at < steps.Length && last.Contains(steps[at].Shows) && (steps[at].Hides == "" || !last.Contains(steps[at].Hides)))
                {
                    steps[at].Do?.Invoke();
                    app.Keyboard.RaiseKeyDownEvent(steps[at++].Press);
                }
                else if (DateTime.UtcNow > deadline) app.RequestStop();
                return false;
            });
            Tick();
            return app;
        }
        var result = make(Screen).Run();
        Assert.True(at == steps.Length, at < steps.Length ? $"step {at}: wanted \"{steps[at].Shows}\" without \"{steps[at].Hides}\", got:\n{last}" : "");
        return result;
    }

    static ViewApp View(ViewModel m, Func<IApplication> screen, bool listOnly = false, Func<WorkGraph>? load = null,
        Func<WorkItem?, WorkItem?, GromaHandOff.Result>? handOff = null, bool popup = false) =>
        new(m, load ?? (() => Graph()), _ => (0, "", ""), "ws", handOff: handOff) { Screen = screen, ListOnly = listOnly, ResumePopup = popup };

    const string Popup = "Esc close";

    [Fact]
    public void Two_panes_by_default_and_enter_moves_to_the_links()
    {
        var m = Model();
        Play(s => View(m, s),
            new("Text of T-1.", Popup, Key.Enter), // the detail is beside the list; now on its links
            new("Text of T-1.", Popup, Key.Enter), // follows depends-on T-2
            new("Text of T-2.", Popup, Key.Q));
        Assert.Equal("T-2", m.Selected!.Id);
    }

    [Fact]
    public void The_top_bar_shows_a_numbered_list_with_no_docs() =>
        Play(s => View(Model(), s), new Step("6 questions", "", Key.Q));

    [Fact]
    public void V_switches_modes_and_keeps_the_selection()
    {
        var m = Model();
        Play(s => View(m, s),
            new("Text of T-1.", "", Key.CursorDown),
            new("Text of T-2.", "", Key.V),
            new("Enter open", "Links (", Key.V),
            new("Text of T-2.", "Enter open", Key.Q));
        Assert.Equal("T-2", m.Selected!.Id);
    }

    [Fact]
    public void Enter_opens_a_popup_and_esc_closes_it_on_the_same_item()
    {
        var m = Model();
        Play(s => View(m, s, listOnly: true),
            new("Enter open", "Links (", Key.Enter),
            new("Text of T-1.", "Enter open", Key.Esc),
            new("Enter open", "Links (", Key.Q));
        Assert.Equal("T-1", m.Selected!.Id);
    }

    [Fact]
    public void Links_are_followed_in_the_popup_and_backspace_returns()
    {
        var m = Model();
        Play(s => View(m, s, listOnly: true),
            new("Enter open", "", Key.Enter),
            new("Text of T-1.", "", Key.Enter),
            new("Text of T-2.", "Enter open", Key.Backspace),
            new("Text of T-1.", "Enter open", Key.Enter),
            new("Text of T-2.", "Enter open", Key.Esc),
            new("Enter open", "Links (", Key.Q));
        Assert.Equal("T-2", m.Selected!.Id);
    }

    [Fact]
    public void A_key_that_changes_the_list_closes_the_popup()
    {
        Play(s => View(Model(), s, listOnly: true),
            new("Enter open", "", Key.Enter),
            new(Popup, "", Key.D4),
            new("specs (1)", Popup, Key.Enter),
            new(Popup, "", new Key('o')),
            new("sort id", Popup, Key.Q));
    }

    static ViewModel WithDone() =>
        new(Graph(T("T-1", "T-2"), T("T-2") with { Status = "Done" }, T("T-3")), i => $"Text of {i.Id}.");

    [Fact]
    public void S_opens_a_checkbox_per_status_and_enter_applies_them()
    {
        var m = WithDone();
        Play(s => View(m, s),
            new("tasks (2)", "", new Key('s')),
            new("[ ] Done", "[ ] To Do", Key.Space), // To Do off
            new("[ ] To Do", "", Key.CursorDown),
            new("[ ] Done", "", Key.Space), // Done on
            new("[x] Done", "", Key.Enter),
            new("tasks (1)", "[x]", Key.Q));
        Assert.Equal("T-2", m.Selected!.Id);
    }

    static ViewModel WithRepos() => new(new WorkGraph
    {
        Tasks = [T("T-1", "T-2") with { Labels = ["api"] }, T("T-2") with { Labels = ["shop"] }, T("T-3")],
        TaskStatuses = ["To Do", "Done"], Decisions = [], Changes = [], Specs = [], DeltaSpecs = _ => [],
        Docs = [new("repos/api", "repo", "api", "active", [], "", []), new("repos/shop", "repo", "shop", "active", [], "", [])],
    }, i => $"Text of {i.Id}.");

    [Fact]
    public void R_opens_the_repos_with_their_open_tasks_enter_applies_and_esc_does_not()
    {
        var m = WithRepos();
        Play(s => View(m, s),
            new("repo All", "", new Key('O')),
            new("(reversed)", "", new Key('R')),
            new("shop    1 open", "", Key.CursorDown),
            new("All     3 open", "", Key.CursorDown),
            new("Global  0 open", "", Key.CursorDown),
            new("api     1 open", "", Key.Enter),
            new("repo shop", "1 open", new Key('R')), // starts on shop
            new("shop    1 open", "", Key.CursorUp),
            new("api     1 open", "", Key.Esc),
            new("repo shop", "1 open", Key.Q));
        Assert.Equal((RepoChoice.Of("shop"), "T-2", true), (m.Choice, m.Selected!.Id, m.Reversed));
    }

    [Fact]
    public void The_repo_popup_shows_the_chosen_repo_of_many()
    {
        var m = new ViewModel(new WorkGraph
        {
            Tasks = [], Decisions = [], Changes = [], Specs = [], DeltaSpecs = _ => [],
            Docs = [.. Enumerable.Range(10, 20).Select(n => new WorkDoc($"repos/r{n}", "repo", $"r{n}", "active", [], "", []))],
        }, choice: RepoChoice.Of("r29"));
        Play(s => View(m, s), new("repo r29", "", new Key('R')), new("r29     0 open", "r10     0 open", Key.Esc), new("repo r29", "0 open", Key.Q));
    }

    [Fact]
    public void Brackets_step_through_the_repos_and_close_the_popup()
    {
        var m = WithRepos();
        Play(s => View(m, s, listOnly: true),
            new("repo All", "", new Key(']')),
            new("repo Global", "", new Key('[')),
            new("repo All", "", new Key('[')),
            new("repo shop", Popup, Key.Enter),
            new("Text of T-2.", "", new Key('[')),
            new("repo api", Popup, Key.Q));
        Assert.Equal("T-1", m.Selected!.Id);
    }

    [Fact]
    public void A_changes_link_to_a_proposed_spec_opens_it_and_backspace_returns()
    {
        var m = new ViewModel(new WorkGraph
        {
            Tasks = [], Decisions = [], Docs = [], Changes = [new("stream-deck", "no-tasks", false, null)],
            Specs = [new("view", null)], ProposedSpecs = [new("deck-audio", null, "stream-deck")], DeltaSpecs = _ => ["deck-audio", "view"],
        }, i => $"Text of {i.Id}.");
        m.SetList(new(ItemKind.Spec));
        // The living spec the change modifies is there once, with no status.
        Assert.Equal(["deck-audio  proposed", "view"], m.Rows.Select(i => m.RowText(i, m.RowColumns())).Order());
        m.SetList(new(ItemKind.Change));
        Play(s => View(m, s, listOnly: true),
            new("Enter open", "", Key.Enter),
            new("Text of stream-deck.", "", Key.Enter),
            new("Text of deck-audio.", "not in this workspace", Key.Backspace),
            new("Text of stream-deck.", "", Key.Enter),
            new("Text of deck-audio.", "", Key.Q));
        Assert.Equal("deck-audio", m.Selected!.Id);
    }

    [Fact]
    public void Following_a_link_to_another_repo_names_it_and_backspace_returns()
    {
        var m = WithRepos();
        m.Choose(RepoChoice.Of("api"));
        Play(s => View(m, s),
            new("Text of T-1.", "", Key.Enter),
            new("depends on", "", Key.Enter),
            new("repo shop", "", Key.Backspace),
            new("repo api", "", Key.Q));
    }

    [Fact]
    public void The_help_lists_the_keys_for_the_repo() =>
        Play(s => View(Model(), s), new("R repo", "", Key.F1), new("[/] previous/next repo", "", Key.Q));

    [Fact]
    public void Esc_leaves_the_statuses_and_the_selection_as_they_were()
    {
        var m = WithDone();
        Play(s => View(m, s),
            new("status not Done", "", Key.CursorDown),
            new("Text of T-3.", "", new Key('s')),
            new("[x] To Do", "", Key.Space),
            new("[ ] To Do", "", Key.Esc),
            new("tasks (2)", "[ ]", new Key('s')),
            new("[x] To Do", "", Key.Enter),
            new("status not Done", "[x]", Key.Q));
        Assert.Equal("T-3", m.Selected!.Id);
    }

    [Fact]
    public void L_opens_a_checkbox_per_label_and_enter_applies_them()
    {
        var m = WithRepos();
        Play(s => View(m, s),
            new("label any", "", new Key('l')),
            new("[ ] shop", "[x]", Key.Space),
            new("[x] api", "", Key.CursorDown),
            new("[ ] shop", "", Key.Space),
            new("[x] shop", "", Key.Enter),
            new("label api, shop", "[x]", new Key('l')),
            new("[x] shop", "[ ]", new Key('c')), // clears both
            new("[ ] shop", "[x]", Key.Enter),
            new("tasks (3)", "[ ]", Key.Q));
        Assert.Equal("any", m.LabelSummary());
    }

    [Fact]
    public void Esc_leaves_the_labels_and_the_selection_as_they_were()
    {
        var m = WithRepos();
        Play(s => View(m, s),
            new("label any", "", Key.CursorDown),
            new("Text of T-2.", "", new Key('l')),
            new("[ ] api", "", Key.Space),
            new("[x] api", "", Key.Esc),
            new("label any", "[x]", Key.Q));
        Assert.Equal((3, "T-2"), (m.Rows.Count, m.Selected!.Id));
    }

    [Fact]
    public void Shift_l_removes_the_label_filter()
    {
        var m = WithRepos();
        m.FilterLabels(["shop"]);
        Play(s => View(m, s), new("label shop", "", new Key('L')), new("label any", "[ ]", Key.Q));
        Assert.Equal((3, "T-2"), (m.Rows.Count, m.Selected!.Id));
    }

    [Fact]
    public void L_outside_the_task_list_says_only_tasks_have_labels() =>
        Play(s => View(Model(), s), new("tasks (", "", Key.D4), new("specs (1)", "", new Key('l')), new("Only tasks have labels.", "[ ]", Key.Q));

    [Fact]
    public void Following_a_link_shows_a_done_task()
    {
        var m = WithDone();
        Play(s => View(m, s),
            new("Text of T-1.", "", Key.Enter),
            new("depends on", "", Key.Enter),
            new("tasks (3)", "", Key.Q));
        Assert.Equal("T-2", m.Selected!.Id);
    }

    [Fact]
    public void A_typed_status_is_named_in_the_top_bar()
    {
        Play(s => View(WithDone(), s),
            new("status not Done", "", new Key('/')),
            new("Filter:", "", new Key('s')), new("Filter: s", "", new Key('t')), new("Filter: st", "", new Key('a')),
            new("Filter: sta", "", new Key('t')), new("Filter: stat", "", new Key('u')), new("Filter: statu", "", new Key('s')),
            new("Filter: status", "", new Key(':')), new("Filter: status:", "", new Key('n')),
            new("status as typed", "status not Done", Key.Enter),
            new("tasks (1)", "", Key.Q));
    }

    [Theory]
    [InlineData(60)]
    [InlineData(80)]
    public void On_a_narrow_terminal_the_top_bar_and_the_legend_wrap_whole(int width)
    {
        // The last of the top bar, then the last of the legend, in both modes and the popup.
        PlayAt(width, s => View(Model(), s),
            new("sort board", "", Key.F1),
            new("q/Esc quit", "", Key.V),
            new("Enter open", "Links (", Key.Enter),
            new("q quit", "Enter open", Key.Esc),
            new("q/Esc quit", "Links (", Key.Q));
    }

    [Fact]
    public void Columns_follow_the_lists_width_and_the_selection_stays()
    {
        // Wider than one of two panes, and narrower than the whole screen.
        const string name = "a-capability-with-a-name-that-half-of-the-screen-cannot-show";
        var m = new ViewModel(new WorkGraph { Tasks = [], Decisions = [], Changes = [], Docs = [], DeltaSpecs = _ => [], Specs = [new("imu", null), new(name, "teensypilot")] }, i => $"Text of {i.Id}.");
        m.SetList(new(ItemKind.Spec));
        m.Select(m.Rows.ToList().FindIndex(i => i.Id == name));
        // By mode, not by resizing the screen: on Windows the test screen goes back to the console's size.
        Play(s => View(m, s),
            new("a-capability-with", $"{name} (teensypilot)", Key.V),
            new($"{name} (teensypilot)", "", Key.V),
            new("a-capability-with", $"{name} (teensypilot)", Key.Q));
        Assert.Equal(name, m.Selected!.Id);
    }

    [Fact]
    public void Wrapped_text_marked_whole_stays_on_one_row()
    {
        var rows = SpanView.Wrap([new("ab ", Tone.Text), new(SpanView.Whole("cd ef"), Tone.Text)], 6);
        Assert.Equal(["ab", "cd ef"], rows.Select(r => string.Concat(r.Select(x => x.Text)).TrimEnd()));
    }

    [Fact]
    public void The_popup_closes_when_its_item_is_gone()
    {
        Play(s => View(Model(), s, listOnly: true, load: () => Graph(T("T-3"))),
            new("Enter open", "", Key.Enter),
            new(Popup, "", new Key('r')),
            new("tasks (1)", Popup, Key.Q));
    }

    [Fact]
    public void Groma_gets_the_popups_state_and_the_view_comes_back_to_it()
    {
        var m = Model();
        var left = Play(s => View(m, s, listOnly: true, handOff: (_, _) => new("map", null)),
            new("Enter open", "", Key.Enter),
            new(Popup, "", new Key('g')));
        Assert.Equal(new ViewApp.HandOffRequest("map", 0, ListOnly: true, Popup: true), left);
        Play(s => View(m, s, listOnly: true, popup: true), new Step("Text of T-1.", "Enter open", Key.Q));
    }
}
