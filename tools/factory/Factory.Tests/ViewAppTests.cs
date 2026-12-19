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

    /// <summary>One key to press once the screen shows <paramref name="Shows"/> and not <paramref name="Hides"/>.</summary>
    sealed record Step(string Shows, string Hides, Key Press);

    /// <summary>Runs the view through the steps; a screen that never comes fails with the last one seen. Returns what Run does.</summary>
    static ViewApp.HandOffRequest? Play(Func<Func<IApplication>, ViewApp> make, params Step[] steps) => PlayAt(120, make, steps);

    static ViewApp.HandOffRequest? PlayAt(int width, Func<Func<IApplication>, ViewApp> make, params Step[] steps)
    {
        var at = 0;
        var last = "";
        var deadline = DateTime.UtcNow.AddSeconds(20);
        IApplication Screen()
        {
            var app = Application.Create().Init("ansi");
            app.Driver!.SetScreenSize(width, 30);
            app.AddTimeout(TimeSpan.FromMilliseconds(20), () =>
            {
                last = app.Driver!.ToString() ?? "";
                if (at < steps.Length && last.Contains(steps[at].Shows) && (steps[at].Hides == "" || !last.Contains(steps[at].Hides)))
                    app.Keyboard.RaiseKeyDownEvent(steps[at++].Press);
                else if (DateTime.UtcNow > deadline) app.RequestStop();
                return true;
            });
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
