using Factory.Cli.Okf;
using Factory.Cli.Tui;
using Factory.Cli.Work;

namespace Factory.Tests;

// The state behind `factory view`: filtering, selection, jumps along links and back.
public class ViewModelTests
{
    static WorkTask T(string id, string status = "To Do", string[]? labels = null, string[]? deps = null, string[]? refs = null,
        string priority = "", string updated = "") =>
        new(id, $"Task {id}", status, labels ?? [], null, deps ?? [], refs ?? [], priority, updated);

    static WorkGraph Graph(params WorkDoc[] docs) => new()
    {
        Tasks =
        [
            T("T-1", "Done", ["cli"], priority: "low", updated: "2026-12-10T00:00:00Z"),
            T("T-2", "In Progress", ["cli", "docs"], deps: ["T-1", "T-9"], refs: ["https://example.com/4"], priority: "high", updated: "2026-12-12T00:00:00Z"),
            T("T-3", labels: ["add-imu"], updated: "2026-12-14T00:00:00Z"),
        ],
        TaskStatuses = ["To Do", "In Progress", "Done"],
        Decisions = [new("decision-1", "Use the BNO055", "accepted")],
        Changes = [new("add-imu", "in-progress", false, null)],
        Specs = [new("imu", null)],
        Docs = [new("research/imu", "research", "IMU choice", "draft", ["T-3"], "", []), .. docs],
        DeltaSpecs = _ => ["imu"],
    };

    /// <summary>The model with done tasks shown too.</summary>
    static ViewModel Whole(WorkGraph graph)
    {
        var m = new ViewModel(graph);
        m.ToggleAllStatuses();
        m.Select(0);
        return m;
    }

    static List<string> Ids(ViewModel m) => m.Rows.Select(r => r.Id).ToList();

    [Fact]
    public void A_specs_links_name_the_change_each_task_came_through()
    {
        var g = Graph();
        var lines = g.Links(g.Find("spec:imu").Single()).Select(ViewModel.LinkText).ToList();
        Assert.Equal(["change      change add-imu  in-progress", "task        task T-3  To Do  via add-imu  Task T-3"], lines);
    }

    [Fact]
    public void Lists_every_task_with_the_first_selected()
    {
        var m = Whole(Graph());
        Assert.Equal(["T-1", "T-2", "T-3"], Ids(m));
        Assert.Equal("T-1", m.Selected!.Id);
    }

    [Fact]
    public void A_docs_sources_are_in_its_links_and_jump_there_and_back()
    {
        var m = new ViewModel(Graph(new WorkDoc("research/audit", "research", "Audit", "draft", [], "", [],
            Sources: ["../../backlog/tasks/t-1%20-%20x.md", "https://example.com/4"])));
        m.SetList(Docs("research"));
        m.Select(Ids(m).IndexOf("research/audit"));
        Assert.Equal("research/audit", m.Selected!.Id);
        Assert.Equal(["cites       task T-1  Done  Task T-1"], m.Links.Select(ViewModel.LinkText));
        Assert.Null(m.Jump(m.Links[0].Item));
        Assert.Contains("cited by    doc research/audit  draft  Audit", m.Links.Select(ViewModel.LinkText));
    }

    static WorkDoc N(string id, string? reason = null, string until = "", params string[] repos) =>
        new("notices/" + id, "notice", "Rule " + id, "active", [], "", repos, new Notice(id, "Rule " + id, "Body.", until, "", repos, reason));

    [Fact]
    public void Lists_notices_with_their_effective_status_and_reason()
    {
        var m = new ViewModel(Graph(N("imu", null, "T-3", "app"), N("old", "T-1 done", "T-1"), N("plain")));
        m.SetList(new(ItemKind.Notice));
        Assert.Equal(["notices/imu", "notices/old", "notices/plain"], Ids(m));
        var c = m.RowColumns();
        Assert.Equal(["imu    active    until T-3  Rule imu", "old    inactive  T-1 done   Rule old", "plain  active               Rule plain"],
            m.Rows.Select(i => m.RowText(i, c)));
        Assert.Equal(["notice notices/imu  active  until T-3", "Rule imu", "repos app", "open knowledge/notices/imu.md"], m.Heading());
        Assert.Equal(["active", "inactive"], m.StatusChoices());

        // From the notice to the task that ends it, which lists it with its reason.
        m.Select(1);
        Assert.Null(m.Jump(m.Links.Single().Item));
        Assert.Equal("T-1", m.Selected!.Id);
        Assert.Contains(m.Links, l => ViewModel.LinkText(l) == "notice      notice notices/old  inactive (T-1 done)  Rule old");
        m.SetList(Docs("research"));
        Assert.Equal(["research/imu"], Ids(m));
    }

    [Theory]
    [InlineData("status:todo", new[] { "T-3" })]
    [InlineData("status:progress", new[] { "T-2" })]
    [InlineData("-status:done", new[] { "T-2", "T-3" })]
    [InlineData("label:cli", new[] { "T-1", "T-2" })]
    [InlineData("label:cli -label:docs", new[] { "T-1" })]
    [InlineData("status:done status:todo", new[] { "T-1", "T-3" })]
    [InlineData("task t-2", new[] { "T-2" })]
    [InlineData("nothing", new string[0])]
    [InlineData("status:DoNe", new[] { "T-1" })]
    [InlineData("Status: done", new[] { "T-1" })]
    [InlineData("DONE", new[] { "T-1" })]
    [InlineData("-status: done label:cli", new[] { "T-2" })]
    [InlineData("\"to do\"", new[] { "T-3" })]
    [InlineData("status:\"In Progress\"", new[] { "T-2" })]
    [InlineData("-\"in progress\" -done", new[] { "T-3" })]
    public void Filters_tasks_by_status_label_and_words(string filter, string[] ids)
    {
        var m = Whole(Graph());
        m.SetFilter(filter);
        Assert.Equal(ids, Ids(m));
    }

    [Fact]
    public void Done_tasks_are_hidden_at_first_and_other_lists_start_whole()
    {
        var m = new ViewModel(Graph());
        Assert.Equal(["T-2", "T-3"], Ids(m));
        Assert.Equal("not Done", m.StatusSummary());
        m.SetList(new(ItemKind.Decision));
        Assert.Equal(["decision-1"], Ids(m));
        Assert.Equal("any", m.StatusSummary());
        m.SetList(null);
        Assert.Contains("T-1", Ids(m));
    }

    [Fact]
    public void The_boards_last_status_is_the_done_one()
    {
        var m = new ViewModel(new WorkGraph
        {
            Tasks = [T("T-1", "Done"), T("T-2", "Shipped")], TaskStatuses = ["To Do", "Done", "Shipped"],
            Decisions = [], Changes = [], Specs = [], Docs = [], DeltaSpecs = _ => [],
        });
        Assert.Equal(["T-1"], Ids(m));
        Assert.Equal([("To Do", true), ("Done", true), ("Shipped", false)], m.StatusBoxes());
    }

    [Fact]
    public void Any_statuses_can_be_hidden_and_each_list_keeps_its_own()
    {
        var m = new ViewModel(Graph());
        Assert.Equal([("To Do", true), ("In Progress", true), ("Done", false)], m.StatusBoxes());
        m.Select(1);
        m.HideStatuses(["In Progress"]);
        Assert.Equal(["T-1", "T-3"], Ids(m));
        Assert.Equal("T-3", m.Selected!.Id);
        m.HideStatuses(["to do", "Done"]);
        Assert.Equal(["T-2"], Ids(m));
        Assert.Equal("In Progress", m.StatusSummary());
        m.SetList(new(ItemKind.Decision));
        Assert.Equal("any", m.StatusSummary());
        m.SetList(new(ItemKind.Task));
        Assert.Equal(["T-2"], Ids(m));
        m.HideStatuses(["To Do", "In Progress", "Done"]);
        Assert.Equal([], Ids(m));
        Assert.Equal("none", m.StatusSummary());
        m.ClearFilters();
        Assert.Equal("not Done", m.StatusSummary());
        m.ToggleAllStatuses();
        Assert.Equal(("any", 3), (m.StatusSummary(), m.Rows.Count));
        m.ToggleAllStatuses();
        Assert.Equal("not Done", m.StatusSummary());
    }

    [Fact]
    public void Items_with_no_status_have_a_box_only_beside_items_with_one()
    {
        var m = new ViewModel(Graph());
        m.SetList(new(ItemKind.Spec));
        Assert.Empty(m.StatusBoxes());
        m.SetList(null);
        Assert.Contains(("", true), m.StatusBoxes());
        m.HideStatuses([""]);
        Assert.DoesNotContain("imu", Ids(m));
        Assert.Equal("not no status", m.StatusSummary());
    }

    [Fact]
    public void A_typed_status_shows_it_though_it_is_unchecked()
    {
        var m = new ViewModel(Graph());
        m.SetFilter("status:done");
        Assert.Equal(["T-1"], Ids(m));
        Assert.Equal("as typed", m.StatusSummary());
        m.SetFilter("-status:todo");
        Assert.Equal(["T-2"], Ids(m));
        Assert.Equal("not Done", m.StatusSummary());
    }

    [Fact]
    public void A_jump_to_a_done_task_shows_its_status_and_back_hides_it_again()
    {
        var m = new ViewModel(Graph());
        m.SetFilter("label:cli");
        Assert.Null(m.Jump(m.Links.First(l => l.Item.Id == "T-1").Item));
        Assert.Equal(("T-1", "label:cli", "any"), (m.Selected!.Id, m.Filter, m.StatusSummary()));
        Assert.True(m.Back());
        Assert.Equal(("T-2", "not Done"), (m.Selected!.Id, m.StatusSummary()));
    }

    [Fact]
    public void A_task_that_gets_done_leaves_the_list_and_the_next_is_selected()
    {
        static WorkGraph G(string two) => new()
        {
            Tasks = [T("T-1"), T("T-2", two), T("T-3")], TaskStatuses = ["To Do", "Done"],
            Decisions = [], Changes = [], Specs = [], Docs = [], DeltaSpecs = _ => [],
        };
        var m = new ViewModel(G("To Do"));
        m.Select(1);
        m.Reload(G("Done"));
        Assert.Equal(["T-1", "T-3"], Ids(m));
        Assert.Equal("T-3", m.Selected!.Id);
    }

    [Fact]
    public void The_label_filter_shows_tasks_with_any_of_the_chosen_labels()
    {
        var m = Whole(Graph());
        var all = Ids(m);
        Assert.Equal([("add-imu", false), ("cli", false), ("docs", false)], m.LabelBoxes());
        m.FilterLabels(["CLI"]);
        Assert.Equal(["T-1", "T-2"], Ids(m));
        m.FilterLabels(["docs", "add-imu"]);
        Assert.Equal("add-imu, docs", m.LabelSummary());
        Assert.Equal([("add-imu", true), ("cli", false), ("docs", true)], m.LabelBoxes());
        Assert.Equal(["T-2", "T-3"], Ids(m));
        m.FilterLabels([]);
        Assert.Equal(all, Ids(m));
        m.FilterLabels(["cli"]);
        m.ClearFilters();
        Assert.Equal("any", m.LabelSummary());
    }

    [Fact]
    public void Ties_sort_by_id_ascending_even_when_reversed()
    {
        var m = Whole(new WorkGraph
        {
            Tasks = [T("T-10"), T("T-2", "Done"), T("T-1"), T("T-3", "Done")],
            TaskStatuses = ["To Do", "In Progress", "Done"],
            Decisions = [], Changes = [], Specs = [], Docs = [], DeltaSpecs = _ => [],
        });
        while (m.Sort != SortBy.Status) m.CycleSort();
        Assert.Equal(["T-1", "T-10", "T-2", "T-3"], Ids(m));
        m.ReverseSort();
        Assert.Equal(["T-2", "T-3", "T-1", "T-10"], Ids(m));
    }

    [Fact]
    public void Sorts_by_priority_updated_and_in_reverse()
    {
        var m = Whole(Graph());
        Assert.Equal([SortBy.Board, SortBy.Id, SortBy.Status, SortBy.Title, SortBy.Priority, SortBy.Updated], m.SortChoices());
        while (m.Sort != SortBy.Priority) m.CycleSort();
        Assert.Equal(["T-2", "T-1", "T-3"], Ids(m));
        m.CycleSort();
        Assert.Equal(["T-3", "T-2", "T-1"], Ids(m));
        m.ReverseSort();
        Assert.Equal(["T-1", "T-2", "T-3"], Ids(m));
        m.CycleSort();
        Assert.Equal(SortBy.Board, m.Sort);
    }

    [Fact]
    public void Each_kind_keeps_its_own_filters_and_sort()
    {
        var m = new ViewModel(Graph());
        m.SetFilter("label:cli");
        m.CycleSort();
        m.SetList(new(ItemKind.Decision));
        Assert.Equal(("", SortBy.Board), (m.Filter, m.Sort));
        Assert.Equal(["decision-1"], Ids(m));
        Assert.Equal([SortBy.Board, SortBy.Id, SortBy.Status, SortBy.Title], m.SortChoices());
        m.SetList(new(ItemKind.Task));
        Assert.Equal(("label:cli", SortBy.Id), (m.Filter, m.Sort));
    }

    [Fact]
    public void Rows_colour_status_and_priority_and_dim_finished_titles()
    {
        var m = Whole(Graph());
        var c = m.RowColumns();
        Assert.Equal([Tone.Id, Tone.Done, Tone.Low, Tone.Muted], m.RowSpans(m.Rows[0], c).Select(s => s.Tone));
        Assert.Equal([Tone.Id, Tone.Doing, Tone.High, Tone.Text], m.RowSpans(m.Rows[1], c).Select(s => s.Tone));
        m.SetList(new(ItemKind.Decision));
        Assert.Equal(0, m.RowColumns().Priority);
        Assert.Equal(Tone.Done, ViewModel.StatusTone("accepted"));
        Assert.Equal(Tone.Problem, ViewModel.StatusTone("not on the board"));
    }

    [Fact]
    public void Clear_also_puts_the_sort_back()
    {
        var m = new ViewModel(Graph());
        m.CycleSort();
        m.ReverseSort();
        m.ClearFilters();
        Assert.Equal((SortBy.Board, false), (m.Sort, m.Reversed));
    }

    [Fact]
    public void Wrapping_breaks_at_spaces_and_keeps_colours()
    {
        var rows = SpanView.Wrap([new("abc ", Tone.Id), new("defgh ij", Tone.Text)], 6);
        Assert.Equal(["abc", "defgh", "ij"], rows.Select(r => string.Concat(r.Select(x => x.Text))));
        Assert.Equal(Tone.Id, rows[0][0].Tone);
        Assert.Single(SpanView.Wrap([new("short", Tone.Text)], 40));
    }

    [Fact]
    public void Switching_kind_lists_that_kind_and_null_lists_all()
    {
        var m = new ViewModel(Graph());
        m.SetList(new(ItemKind.Decision));
        Assert.Equal(["decision-1"], Ids(m));
        m.SetList(null);
        Assert.Equal(7, m.Rows.Count);
    }

    [Fact]
    public void A_filter_keeps_the_selection_when_it_still_shows()
    {
        var m = Whole(Graph());
        m.Select(1);
        m.SetFilter("label:cli");
        Assert.Equal("T-2", m.Selected!.Id);
        m.SetFilter("status:todo");
        Assert.Equal("T-3", m.Selected!.Id);
    }

    [Fact]
    public void Jumping_switches_kind_clears_a_hiding_filter_and_back_restores()
    {
        var m = new ViewModel(Graph());
        m.SetFilter("label:add-imu");
        var change = m.Links.Single(l => l.Relation == "change").Item;
        Assert.Null(m.Jump(change));
        Assert.Equal(ItemKind.Change, m.Kind);
        Assert.Equal("add-imu", m.Selected!.Id);

        var spec = m.Links.Single(l => l.Relation == "spec").Item;
        Assert.Null(m.Jump(spec));
        Assert.Equal((ItemKind.Spec, "imu"), (m.Selected!.Kind, m.Selected.Id));

        Assert.True(m.Back());
        Assert.Equal("add-imu", m.Selected!.Id);
        Assert.True(m.Back());
        Assert.Equal((ItemKind.Task, "label:add-imu", "T-3"), (m.Kind!.Value, m.Filter, m.Selected!.Id));
        Assert.False(m.Back());
    }

    [Fact]
    public void A_jump_within_the_kind_clears_the_filter_only_when_it_hides_the_target()
    {
        var m = Whole(Graph());
        m.SetFilter("label:cli");
        m.Select(1);
        Assert.Null(m.Jump(m.Links.First(l => l.Item.Id == "T-1").Item));
        Assert.Equal("label:cli", m.Filter);
        m.SetFilter("T-2");
        Assert.Null(m.Jump(m.Links.First(l => l.Item.Id == "T-1").Item));
        Assert.Equal("", m.Filter);
        Assert.Equal("T-1", m.Selected!.Id);
    }

    [Fact]
    public void References_and_items_off_the_board_cannot_be_followed()
    {
        var m = Whole(Graph());
        m.Select(1);
        Assert.Contains("is a reference", m.Jump(m.Links.Single(l => l.Relation == "reference").Item));
        Assert.Contains("not in this workspace", m.Jump(m.Links.Single(l => l.Item.Id == "T-9").Item));
        Assert.Equal("T-2", m.Selected!.Id);
        Assert.False(m.CanGoBack);
    }

    [Fact]
    public void Reload_keeps_kind_filter_and_selection()
    {
        var m = Whole(Graph());
        m.SetFilter("label:cli");
        m.Select(1);
        m.Reload(Graph());
        Assert.Equal(("label:cli", "T-2"), (m.Filter, m.Selected!.Id));
    }

    static WorkDoc Repo(string name) => new("repos/" + name, "repo", name, "active", [], "", []);

    /// <summary>A workspace that registers api and shop, with items of each, of both, of none and unassigned.</summary>
    static WorkGraph TwoRepos(params WorkTask[] more) => new()
    {
        Tasks =
        [
            T("T-1", labels: ["api"], deps: ["T-2", "T-4", "T-5"]), T("T-2", labels: ["Shop"]), T("T-3", labels: ["api", "shop"], priority: "high"),
            T("T-4", labels: ["global"]), T("T-5"), T("T-6", "Done", ["api"]), .. more,
        ],
        TaskStatuses = ["To Do", "Done"],
        Decisions = [new("decision-1", "API: Paging uses cursors", "accepted"), new("decision-2", "One board", "accepted")],
        Changes = [new("paging", "in-progress", false, "api"), new("cart", "in-progress", false, "shop"), new("own", "in-progress", false, null)],
        Specs = [new("pages", "api"), new("baskets", "shop"), new("cli", null)],
        Docs =
        [
            new("ideas/all", "idea", "Global idea", "draft", [], "", []), new("ideas/api", "idea", "API idea", "draft", [], "", ["api"]),
            N("api-only", repos: "api"), N("everywhere"), N("shop-only", repos: "shop"), Repo("api"), Repo("shop"),
        ],
        DeltaSpecs = _ => [],
    };

    static ViewModel Chosen(string repo) => new(TwoRepos(), choice: RepoChoice.Of(repo));

    static List<string> Everything(ViewModel m)
    {
        m.SetList(null);
        return Ids(m);
    }

    [Fact]
    public void A_chosen_repo_lists_what_belongs_to_it_and_the_notices_for_every_repo()
    {
        var m = Chosen("api");
        Assert.Equal(["T-1", "T-3"], Ids(m)); // T-3 is of both repos; T-6 is done
        Assert.Equal(["api", "shop"], m.LabelChoices());
        Assert.Equal(["T-1", "T-3", "T-6", "decision-1", "paging", "pages", "ideas/api", "notices/api-only", "notices/everywhere", "repos/api"], Everything(m));
        m.SetList(Docs("idea"));
        Assert.Equal(["ideas/api"], Ids(m));
        Assert.Equal(["T-2", "T-3"], Ids(Chosen("shop")));
    }

    [Fact]
    public void Global_lists_what_belongs_to_no_repo_and_only_All_the_unassigned_tasks()
    {
        var m = new ViewModel(TwoRepos());
        Assert.Contains("T-5", Everything(m));
        m.Choose(RepoChoice.Global);
        Assert.Equal(["T-4", "decision-2", "own", "cli", "ideas/all", "notices/everywhere"], Ids(m));
        Assert.DoesNotContain(Docs("repo"), m.Lists()); // no repo doc is global
    }

    [Fact]
    public void Stepping_goes_through_All_Global_and_the_repos_and_around()
    {
        var m = new ViewModel(TwoRepos());
        string Step(int by) { m.CycleChoice(by); return m.Choice.Name; }
        Assert.Equal(["Global", "api", "shop", "All", "Global"], new[] { 1, 1, 1, 1, 1 }.Select(Step));
        Assert.Equal(["All", "shop"], new[] { -1, -1 }.Select(Step));
    }

    [Fact]
    public void Each_choice_counts_its_open_tasks()
    {
        var m = new ViewModel(TwoRepos());
        Assert.Equal([("All", 5), ("Global", 1), ("api", 2), ("shop", 2)], m.Choices().Select(c => (c.Name, m.OpenTasks(c))));
    }

    [Fact]
    public void A_choice_keeps_the_filters_the_sort_and_a_selection_still_listed()
    {
        var m = new ViewModel(TwoRepos());
        m.ToggleAllStatuses();
        m.FilterLabels(["api"]);
        while (m.Sort != SortBy.Priority) m.CycleSort();
        m.Select(2);
        Assert.Equal(["T-3", "T-1", "T-6"], Ids(m));
        Assert.Equal("T-6", m.Selected!.Id);
        m.Choose(RepoChoice.Of("api"));
        Assert.Equal("T-6", m.Selected!.Id);
        m.Choose(RepoChoice.Of("shop"));
        Assert.Equal(("api", SortBy.Priority, "any", "T-3"), (m.LabelSummary(), m.Sort, m.StatusSummary(), m.Selected!.Id));
    }

    [Theory]
    [InlineData("T-2", "shop")]
    [InlineData("T-4", "Global")]
    [InlineData("T-5", "All")]
    public void A_link_to_a_hidden_item_chooses_whose_it_is_and_back_returns(string to, string chosen)
    {
        var m = Chosen("api");
        Assert.Null(m.Jump(m.Links.Single(l => l.Item.Id == to).Item));
        Assert.Equal((chosen, to), (m.Choice.Name, m.Selected!.Id));
        Assert.True(m.Back());
        Assert.Equal(("api", "T-1"), (m.Choice.Name, m.Selected!.Id));
    }

    [Fact]
    public void A_link_to_a_listed_item_keeps_the_choice()
    {
        var m = new ViewModel(TwoRepos());
        Assert.Null(m.Jump(m.Links.Single(l => l.Item.Id == "T-2").Item));
        Assert.Equal(RepoChoice.All, m.Choice);
    }

    [Fact]
    public void A_reload_keeps_the_choice_until_its_repo_is_no_longer_registered()
    {
        var m = Chosen("api");
        m.Reload(TwoRepos(T("T-7", labels: ["api"])));
        Assert.Equal(["T-1", "T-3", "T-7"], Ids(m));
        Assert.Null(m.Jump(m.Links.Single(l => l.Item.Id == "T-2").Item)); // back would return to api
        m.Reload(Graph(Repo("shop")));
        Assert.Equal("shop", m.Choice.Name);
        Assert.True(m.Back());
        Assert.Equal(RepoChoice.All, m.Choice);
    }

    [Fact]
    public void G_opens_the_map_of_the_items_repo_else_of_the_chosen_one()
    {
        var m = new ViewModel(TwoRepos());
        WorkItem Item(string id) => TwoRepos().Find(id).First();
        Assert.Equal(["shop", "api", "api", null], new[] { "T-2", "T-3", "paging", "T-4" }.Select(id => m.RepoForMap(Item(id))));
        m.Choose(RepoChoice.Of("shop"));
        // T-3 is of both repos, so the chosen one is meant; T-4 is of none.
        Assert.Equal(["shop", "api", "shop", "shop"], new[] { "T-3", "T-1", "T-4", "notices/everywhere" }.Select(id => m.RepoForMap(Item(id))));
        Assert.Equal("shop", m.RepoForMap(null));

        // From there to groma, as `g` does: shop's map, the element's own, and none.
        static string? Maps(string? repo) => repo is "shop" or "api" ? "targets/" + repo : null;
        Assert.Equal("targets/shop", GromaHandOff.For(Item("T-4"), null, true, Maps, m.RepoForMap(Item("T-4"))).Cwd);
        Assert.Equal("targets/api", GromaHandOff.For(Item("T-4"), new(ItemKind.Element, "e", "e", "", "api"), true, Maps, m.RepoForMap(Item("T-4"))).Cwd);
        Assert.Equal("shop has no groma map; run: factory map shop", GromaHandOff.For(Item("T-4"), null, true, _ => null, m.RepoForMap(Item("T-4"))).Message);
    }

    static WorkDoc D(string id, string type, string status, params (string Key, string Value)[] keys) =>
        new(id, type, $"Doc {id}", status, [], "", [], Keys: keys.ToDictionary(k => k.Key, k => k.Value));

    static ViewModel DocModel(params WorkDoc[] docs)
    {
        var m = new ViewModel(new WorkGraph { Tasks = [T("T-1", refs: ["knowledge/ideas/a.md"])], Decisions = [], Changes = [], Specs = [], Docs = docs, DeltaSpecs = _ => [] },
            today: () => new DateOnly(2026, 12, 18));
        return m;
    }

    static ItemList Docs(string type) => new(ItemKind.Doc, type);

    static void ToType(ViewModel m, string type) => m.SetList(Docs(type));

    [Fact]
    public void Each_numbered_list_and_each_other_doc_type_present_is_a_list()
    {
        var notice = D("notices/n", "notice", "active") with { Notice = new("n", "N", "Body", "", "", [], null) };
        var m = DocModel(D("a/new", "playbook", "open"), D("architecture/s", "system", "live"), D("ideas/a", "idea", "new"), notice, D("research/b", "research", "draft"));
        // Every numbered list, even with no docs; then the registry's order, then a type it does not know. No docs list, and no other empty type.
        Assert.Equal(["tasks", "decisions", "changes", "specs", "ideas", "questions", "research", "retrospectives", "notices", "systems", "playbooks"], m.Lists().Select(l => l.Title));
        ToType(m, "research");
        Assert.Equal(["research/b"], Ids(m));
        Assert.Equal(["draft"], m.StatusChoices());
        // A list with no docs opens empty; without a number, it shows in the bar only while it is open.
        ToType(m, "question");
        Assert.Empty(m.Rows);
        ToType(m, "repo");
        Assert.Contains(Docs("repo"), m.Lists());
        ToType(m, "idea");
        Assert.DoesNotContain(Docs("repo"), m.Lists());
    }

    [Fact]
    public void Number_keys_hold_the_same_lists_in_every_workspace() =>
        Assert.Equal(["tasks", "decisions", "changes", "specs", "ideas", "questions", "research", "retrospectives", "notices"],
            ViewModel.Numbered.Select(l => l.Title));

    [Fact]
    public void Stepping_through_the_lists_reaches_each_and_goes_around()
    {
        var m = DocModel(D("repos/app", "repo", "active"), D("ideas/a", "idea", "new"));
        var seen = new List<string>();
        do
        {
            seen.Add(m.List!.Value.Title);
            m.CycleList();
        } while (m.List != new ItemList(ItemKind.Task));
        Assert.Equal(["tasks", "decisions", "changes", "specs", "ideas", "questions", "research", "retrospectives", "notices", "repos"], seen);
        m.CycleList(-1);
        Assert.Equal(Docs("repo"), m.List);
        m.SetList(null);
        m.CycleList();
        Assert.Equal(new ItemList(ItemKind.Task), m.List);
        m.SetList(null);
        m.CycleList(-1);
        Assert.Equal(Docs("repo"), m.List);
    }

    [Fact]
    public void Each_doc_types_list_keeps_its_own_filters()
    {
        var m = DocModel(D("ideas/a", "idea", "new"), D("ideas/b", "idea", "dropped"), D("research/b", "research", "draft"));
        ToType(m, "idea");
        m.SetFilter("a");
        m.CycleSort();
        ToType(m, "research");
        Assert.Equal(("", SortBy.Board), (m.Filter, m.Sort));
        Assert.Equal(["research/b"], Ids(m));
        ToType(m, "idea");
        Assert.Equal(("a", SortBy.Id), (m.Filter, m.Sort));
    }

    [Fact]
    public void Following_a_link_to_a_doc_opens_its_types_list_and_back_returns()
    {
        var m = DocModel(D("ideas/a", "idea", "new"), D("research/b", "research", "draft"));
        Assert.Null(m.Jump(m.Links.Single().Item));
        Assert.Equal((Docs("idea"), "ideas/a"), (m.List!.Value, m.Selected!.Id));
        Assert.True(m.Back());
        Assert.Equal((new ItemList(ItemKind.Task), "T-1"), (m.List!.Value, m.Selected!.Id));
    }

    [Fact]
    public void Everything_names_each_doc_by_its_type()
    {
        var m = DocModel(D("retros/a", "retrospective", "open"));
        m.SetList(null);
        var c = m.RowColumns();
        Assert.StartsWith("task           T-1", m.RowText(m.Rows[0], c));
        Assert.StartsWith("retrospective  retros/a", m.RowText(m.Rows[1], c));
    }

    [Fact]
    public void One_doc_type_shows_its_own_columns_and_no_folder()
    {
        var m = DocModel(
            D("ideas/offline", "idea", "new", ("priority", "high"), ("stage", "requirements")),
            D("ideas/b", "idea", "dropped"),
            D("research/old", "research", "stable", ("stale_after", "2026-12-17")),
            D("research/gone", "research", "deprecated", ("stale_after", "2026-12-17")),
            D("repos/app", "repo", "active"));
        ToType(m, "idea");
        Assert.Equal("offline  new      high  requirements  Doc ideas/offline", m.RowText(m.Rows[0], m.RowColumns()));
        Assert.Equal("b        dropped                      Doc ideas/b", m.RowText(m.Rows[1], m.RowColumns()));
        ToType(m, "research");
        Assert.Equal("old   stable      until 2026-12-17  Doc research/old", m.RowText(m.Rows[0], m.RowColumns()));
        Assert.Contains(new Span("2026-12-17", Tone.Problem), m.RowSpans(m.Rows[0], m.RowColumns()));
        Assert.DoesNotContain(m.RowSpans(m.Rows[1], m.RowColumns()), s => s.Tone == Tone.Problem);
        // No listed repo has a footprint: no column.
        ToType(m, "repo");
        Assert.Equal("app  active  Doc repos/app", m.RowText(m.Rows[0], m.RowColumns()));
    }

    [Fact]
    public void A_docs_heading_shows_its_description_and_its_types_facts()
    {
        var m = DocModel(
            D("ideas/a", "idea", "promoted", ("description", "Work offline."), ("priority", "high"), ("stage", "design"), ("change", "offline")),
            D("questions/q", "question", "answered", ("priority", "low"), ("answer", "Yes, from v2")),
            D("research/r", "research", "stable", ("stale_after", "2026-12-17"), ("stage", "research")),
            D("research/s", "research", "stable", ("stale_after", "2026-12-18")),
            D("playbooks/x", "playbook", "open", ("description", "A look back."), ("stage", "build")));
        m.SetList(null);
        List<string> Heading(int row)
        {
            m.Select(row + 1); // after the task
            return m.Heading();
        }
        Assert.Equal(["idea ideas/a  promoted", "Doc ideas/a", "Work offline.", "priority high  stage design  change offline", "open knowledge/ideas/a.md"], Heading(0));
        Assert.Equal(["priority low", "answer Yes, from v2"], Heading(1)[2..4]);
        Assert.Equal("stale after 2026-12-17 (past: re-check its findings)", Heading(2)[2]);
        Assert.Equal("stale after 2026-12-18", Heading(3)[2]);
        Assert.Equal(["A look back.", "stage build"], Heading(4)[2..4]);
    }

    [Fact]
    public void A_retrospective_shows_its_findings_and_those_without_a_follow_up()
    {
        static WorkDoc Retro(string id, string body) => D(id, "retrospective", "open") with { Retro = Factory.Cli.Okf.Retrospective.Parse(body) };
        const string table = "## Findings\n\n| # | Gap |\n|---|---|\n| 1 | a |\n| 2 | b |\n\n## Follow-ups\n\n- F1: TASK-1\n";
        var m = DocModel(Retro("retros/a", table), Retro("retros/b", table + "- F2: no action: rare\n"), Retro("retros/empty", "# Nothing yet\n"));
        ToType(m, "retrospective");
        Assert.Equal("a      open  2 findings  1 without follow-up  Doc retros/a", m.RowText(m.Rows[0], m.RowColumns()));
        Assert.Equal("b      open  2 findings                       Doc retros/b", m.RowText(m.Rows[1], m.RowColumns()));
        Assert.Contains("findings 2  without follow-up 1", m.Heading());
        // No Findings section: nothing to count, and the doc still opens.
        m.Select(2);
        Assert.Equal(["retrospective retros/empty  open", "Doc retros/empty", "open knowledge/retros/empty.md"], m.Heading());
    }

    [Fact]
    public void Docs_are_read_with_their_whole_frontmatter()
    {
        var dir = Directory.CreateTempSubdirectory("factory-docs").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(dir, "knowledge", "architecture"));
            File.WriteAllText(Path.Combine(dir, "knowledge", "architecture", "orders.md"),
                "---\ntype: interface\ntitle: Orders\nstatus: live\nversion: \"2\"\nconsumers:\n  - web\n  - app\n---\n");
            var keys = Factory.Cli.Work.WorkLoader.LoadDocs(dir).Single().Keys!;
            Assert.Equal("2", keys["version"]);
            Assert.Equal("web, app", keys["consumers"]);
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void A_list_with_room_shows_long_ids_whole()
    {
        var m = new ViewModel(new WorkGraph { Tasks = [], Decisions = [], Changes = [], Docs = [], DeltaSpecs = _ => [], Specs = [new("attitude-control", "teensypilot"), new("imu", null)] });
        m.SetList(new(ItemKind.Spec));
        Assert.Equal(["attitude-control (teensypilot)", "imu"], m.Rows.Select(i => m.RowText(i, m.RowColumns(100))));
        Assert.Equal("attitude-control (teens…", m.RowText(m.Rows[0], m.RowColumns(22)));
    }

    [Fact]
    public void Long_ids_are_cut_so_every_row_lines_up()
    {
        var m = new ViewModel(Graph(new WorkDoc("research/brownfield-slice-teensypilot", "research", "Brownfield slice", "draft", [], "", [])));
        m.SetList(null);
        var c = m.RowColumns(76);
        Assert.InRange(c.Id, 24, "research/brownfield-slice-teensypilot".Length - 1);
        var rows = m.Rows.Select(i => m.RowSpans(i, c)).ToList();
        // Kind, ID: every status starts at the same column.
        Assert.All(rows, r => Assert.Equal(c.Name + 2 + c.Id + 2, r[0].Text.Length + r[1].Text.Length));
        var doc = m.Rows.ToList().FindIndex(i => i.Id == "research/brownfield-slice-teensypilot");
        Assert.EndsWith("…  ", rows[doc][1].Text);
        // The cut makes room for the titles.
        Assert.All(m.Rows, i => Assert.True(m.RowText(i, c).Length <= 76, m.RowText(i, c)));
        m.Select(doc);
        Assert.Equal("research research/brownfield-slice-teensypilot  draft", m.Heading()[0]);
    }

    [Fact]
    public void In_a_narrow_list_the_widest_columns_share_what_is_left()
    {
        var m = DocModel(D("ideas/" + new string('n', 40), "idea", "new") with { Title = new string('t', 60) });
        ToType(m, "idea");
        // "new" and the two gaps take 7 of the 57 columns; name and title get 25 each.
        Assert.Equal(new string('n', 24) + "…  new  " + new string('t', 60), m.RowText(m.Rows[0], m.RowColumns(57)));
        // A short title leaves its share to the name.
        m = DocModel(D("ideas/" + new string('n', 40), "idea", "new") with { Title = "Short" });
        ToType(m, "idea");
        Assert.Equal(40, m.RowColumns(52).Id);
        Assert.Equal(38, m.RowColumns(50).Id);
        // However narrow, a name keeps the room an ID has.
        Assert.Equal(24, m.RowColumns(5).Id);
    }

    [Fact]
    public void A_task_id_has_at_most_24_columns_and_a_title_never_cuts_it()
    {
        static ViewModel Of(string id) => Whole(new WorkGraph { Tasks = [T(id)], TaskStatuses = ["To Do"], Decisions = [], Changes = [], Specs = [], Docs = [], DeltaSpecs = _ => [] });
        Assert.Equal(24, Of("PREFIXX-" + new string('1', 30)).RowColumns().Id);
        Assert.Equal(24, Of("PREFIXX-" + new string('1', 16)).RowColumns(40).Id);
    }

    [Fact]
    public void Heading_and_row_text_show_status_labels_and_open_command()
    {
        var m = Whole(Graph());
        m.Select(1);
        Assert.Equal(["task T-2  In Progress  high", "Task T-2", "labels cli, docs", "open backlog task view T-2"], m.Heading());
        Assert.Equal("T-2  In Progress  high    Task T-2", m.RowText(m.Rows[1], m.RowColumns()));
        Assert.Equal("T-3  To Do        -       Task T-3", m.RowText(m.Rows[2], m.RowColumns()));
        Assert.Equal("depends on  task T-1  Done  Task T-1", ViewModel.LinkText(m.Links.First(l => l.Item.Id == "T-1")));
        m.SetFilter("nothing");
        Assert.Equal(["Nothing matches."], m.Heading());
    }
}

// The content pane's text: asked once per item, kept until a reload, errors shown in place.
public class ViewContentTests
{
    static WorkGraph Graph() => new()
    {
        Tasks = [new("T-1", "One", "To Do", [], null, [], []), new("T-2", "Two", "To Do", [], null, [], [])],
        Decisions = [], Changes = [], Specs = [], Docs = [], DeltaSpecs = _ => [],
    };

    [Fact]
    public void Content_is_read_once_per_item_until_reload()
    {
        var reads = 0;
        var m = new ViewModel(Graph(), i => { reads++; return i.Id == "T-2" ? throw new Factory.Cli.FactoryException("boom") : $"# {i.Id}"; });
        Assert.Equal("# T-1", m.Content);
        Assert.Equal("# T-1", m.Content);
        m.Select(1);
        Assert.Contains("boom", m.Content);
        Assert.Equal(2, reads);
        m.Reload(Graph());
        _ = m.Content;
        Assert.Equal(3, reads);
    }

    [Fact]
    public void A_task_becomes_sections_with_checklists_and_comments()
    {
        const string json = """
            {"schemaVersion":1,"kind":"task-view","task":{"id":"T-1","description":"Run `factory links <id>` on <repo>.",
             "acceptanceCriteria":[{"index":1,"text":"Works","checked":true},{"index":2,"text":"Docs","checked":false}],
             "definitionOfDone":[],"implementationPlan":null,"implementationNotes":"<!-- SECTION:NOTES:BEGIN -->\nDone it.\n<!-- SECTION:NOTES:END -->",
             "finalSummary":null,"comments":[{"index":1,"body":"Looks good","createdAt":"2026-12-14T03:30:23Z","author":"Claude"}]}}
            """;
        Assert.Equal("""
            ## Description

            Run `factory links <id>` on \<repo>.

            ## Acceptance criteria

            - [x] #1 Works
            - [ ] #2 Docs

            ## Implementation notes

            Done it.

            ## Comments

            **Claude, 2026-12-14T03:30:23Z**

            Looks good

            """.Replace("\r\n", "\n"), ItemContent.TaskMarkdown(json));
    }

    [Fact]
    public void A_decision_loses_its_section_markers_and_a_doc_its_frontmatter()
    {
        const string json = """{"decision":{"content":"## Context\n\n<!-- SECTION:CONTEXT:BEGIN -->\nWhy.\n<!-- SECTION:CONTEXT:END -->\n"}}""";
        Assert.Equal("## Context\n\nWhy.\n", ItemContent.DecisionMarkdown(json));
        Assert.Equal("# Title\n\nBody\n", ItemContent.DocMarkdown("---\ntitle: T\nstatus: draft\n---\n\n# Title\n\nBody\n"));
        Assert.Equal("No frontmatter\n", ItemContent.DocMarkdown("No frontmatter\n"));
    }

    [Fact]
    public void An_archived_change_shows_its_proposal_design_and_deltas()
    {
        var ws = Directory.CreateTempSubdirectory("factory-archive-").FullName;
        try
        {
            var rel = "openspec/changes/archive/2026-12-01-old";
            var dir = Path.Combine(ws, rel);
            Directory.CreateDirectory(Path.Combine(dir, "specs", "motor"));
            Directory.CreateDirectory(Path.Combine(dir, "specs", "imu"));
            File.WriteAllText(Path.Combine(dir, "proposal.md"), "## Why\r\n\r\nRun `factory tasks-md <change>`, for <name>.\r\n");
            File.WriteAllText(Path.Combine(dir, "specs", "motor", "spec.md"), "## ADDED Requirements\n");
            File.WriteAllText(Path.Combine(dir, "specs", "imu", "spec.md"), "## REMOVED Requirements\n");
            File.WriteAllText(Path.Combine(dir, "tasks.md"), "- [x] not shown\n");
            Assert.Equal("""
                # Proposal

                ## Why

                Run `factory tasks-md <change>`, for \<name>.

                # Delta: imu

                ## REMOVED Requirements

                # Delta: motor

                ## ADDED Requirements

                """.Replace("\r\n", "\n"), ItemContent.ArchivedChangeMarkdown(dir, rel));

            File.WriteAllText(Path.Combine(dir, "design.md"), "Design text\n");
            Assert.Contains("# Proposal\n\n## Why", ItemContent.ArchivedChangeMarkdown(dir, rel));
            Assert.Contains("\n# Design\n\nDesign text\n\n# Delta: imu", ItemContent.ArchivedChangeMarkdown(dir, rel));

            // Through Load, as the view calls it, from the item's folder.
            var item = new WorkItem(ItemKind.Change, "old", "old", WorkGraph.Archived, null, "2026-12-01-old");
            Assert.StartsWith("# Proposal", ItemContent.Load(ws, item));

            var empty = Path.Combine(ws, "openspec/changes/archive/2026-12-02-empty");
            Directory.CreateDirectory(empty);
            Assert.Equal("*No proposal, design or delta spec in openspec/changes/archive/2026-12-02-empty.*\n",
                ItemContent.ArchivedChangeMarkdown(empty, "openspec/changes/archive/2026-12-02-empty"));
        }
        finally { Directory.Delete(ws, true); }
    }

    [Fact]
    public void Proposed_specs_are_read_from_the_active_changes()
    {
        var ws = Directory.CreateTempSubdirectory("factory-proposed-").FullName;
        try
        {
            void Delta(string change, string spec, string text)
            {
                var dir = Path.Combine(ws, "openspec", "changes", change, "specs", spec);
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "spec.md"), text);
            }
            Delta("add-deck", "deck-audio", "## Purpose\n\nSound.\n");
            Delta("add-deck", "view", "## MODIFIED Requirements\n");
            Delta("more-deck", "deck-audio", "## ADDED Requirements\n");
            Delta("archive/2026-12-01-old", "gone", "Old\n");
            List<WorkChange> changes = [new("add-deck", "no-tasks", false, null), new("more-deck", "no-tasks", false, null), new("old", "complete", true, null, "2026-12-01-old")];
            // Not a living one, not an archived change's, and once though two changes propose it.
            Assert.Equal([new WorkSpec("deck-audio", null, "add-deck")], WorkLoader.ProposedSpecs(ws, changes, [new("view", null)]));

            Assert.Equal("""
                *Proposed by change add-deck; a living spec once that change is archived.*

                ## Purpose

                Sound.

                *Proposed by change more-deck; a living spec once that change is archived.*

                ## ADDED Requirements

                """.Replace("\r\n", "\n"), ItemContent.Load(ws, new(ItemKind.Spec, "deck-audio", "deck-audio", WorkGraph.Proposed, null, "add-deck")));
            Assert.Equal("*No active change proposes gone any more.*\n", ItemContent.ProposedSpecMarkdown(ws, "gone"));
        }
        finally { Directory.Delete(ws, true); }
    }

    [Fact]
    public void A_reference_shows_its_file_or_a_note()
    {
        var ws = Directory.CreateTempSubdirectory("factory-ref-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(ws, "docs"));
            File.WriteAllText(Path.Combine(ws, "docs", "a.md"), "---\ntitle: A\n---\n# A\n");
            File.WriteAllText(Path.Combine(ws, "x.cs"), "var s = \"```\";\n");
            File.WriteAllBytes(Path.Combine(ws, "b.bin"), [1, 0, 2]);
            Assert.Equal("# A\n", ItemContent.ReferenceMarkdown(ws, "docs/a.md#a"));
            Assert.Equal("````cs\nvar s = \"```\";\n````\n", ItemContent.ReferenceMarkdown(ws, "./x.cs:1"));
            Assert.Contains("binary", ItemContent.ReferenceMarkdown(ws, "b.bin"));
            Assert.Contains("folder", ItemContent.ReferenceMarkdown(ws, "docs"));
            Assert.Contains("No file", ItemContent.ReferenceMarkdown(ws, "docs/none.md"));
            Assert.Contains("web link", ItemContent.ReferenceMarkdown(ws, "https://example.com/4"));
            Assert.Contains("not a file in this workspace", ItemContent.ReferenceMarkdown(ws, "../etc/passwd"));
            Assert.Contains("not a file in this workspace", ItemContent.ReferenceMarkdown(ws, "/etc/passwd"));
        }
        finally { Directory.Delete(ws, true); }
    }

    [Fact]
    public void Tags_are_escaped_outside_code_only()
    {
        Assert.Equal("a \\<b> `<c>`\n```\n<d>\n```", ItemContent.EscapeTags("a <b> `<c>`\n```\n<d>\n```"));
    }
}

// `factory view` end to end: only what runs without a terminal.
public class ViewCommandTests
{
    [Theory]
    [InlineData]
    [InlineData("--list")]
    [InlineData("--repo", "api")]
    public void Refuses_to_start_without_a_terminal(params string[] args)
    {
        using var f = new FactoryRun();
        var r = f.Run(["view", .. args]);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("needs an interactive terminal", r.Stderr);
        Assert.Equal("", r.Stdout);
    }
}
