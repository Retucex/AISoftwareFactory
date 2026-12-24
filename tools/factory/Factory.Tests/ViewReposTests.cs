using Factory.Cli;
using Factory.Cli.Commands;
using Factory.Cli.Tui;
using Factory.Cli.Work;
using Terminal.Gui.Input;

namespace Factory.Tests;

// What `factory view` shows of repos that keep their own board and specs (change view-repo-switch): a workspace with
// real git checkouts of app (footprint none), shop (specs) and pilot (full). backlog and openspec are stubs that
// answer from the folder they run in, so an item of the wrong board or store would show.
public sealed class ViewReposTests : RepoTestBase
{
    readonly string shop, pilot;
    readonly Dictionary<string, string> recorded;

    string Ws => run.Workspace;

    public ViewReposTests()
    {
        Stub(Path.Combine(bin, "backlog"), """
            here=$(basename "$PWD")
            while [ -e hold ]; do sleep 0.05; done
            if [ -e broken ]; then echo "no such board" >&2; exit 1; fi
            case "$1 $2" in
              "task list") cat tasks.json ;;
              "decision list") echo '{"decisions":[{"id":"decision-1","title":"Choice of '"$here"'","status":"accepted"}]}' ;;
              "config get") cat statuses ;;
              "task view") echo '{"task":{"description":"Text of '"$3"' in '"$here"'."}}' ;;
              "decision view") echo '{"decision":{"content":"Decided in '"$here"'."}}' ;;
              "task edit") sed "s/\"id\":\"$3\",\"status\":\"[^\"]*\"/\"id\":\"$3\",\"status\":\"$5\"/" tasks.json > next && mv next tasks.json
                 echo "$3 $5" >> backlog/tasks/edited ;;
            esac
            """);
        Stub(Path.Combine(bin, "openspec"), """
            here=$(basename "$PWD")
            case "$*" in
              *--specs*) echo '{"specs":[{"id":"'"$here"'-spec"}]}' ;;
              list*) cat changes.json ;;
              show*--deltas-only) echo '{"deltas":[{"spec":"'"$here"'-spec"}]}' ;;
              show*) echo "# $2 in $here" ;;
              validate*) echo "$2 is valid in $here" ;;
            esac
            """);
        shop = Checkout("shop", "specs");
        pilot = Checkout("pilot", "full");
        RepoDoc("app", "none");
        recorded = new() { ["shop"] = shop, ["pilot"] = pilot };

        Board(Ws, T("TASK-1", "To Do", "pilot"), T("TASK-2", "To Do", "shop", "cart"));
        Board(pilot, T("TASK-1", "In Progress", "loop"), T("TASK-7", "To Do", "", deps: "TASK-1"), T("TASK-8", "Shipped", ""));
        File.WriteAllText(Path.Combine(pilot, "statuses"), "To Do, In Progress, Shipped\n");
        Decision(Ws, "Workspace"); // both decisions relate to a TASK-1
        Decision(pilot, "Pilot");
        Store(Ws, "own");
        Store(Path.Combine(Ws, "targets", "app"), "login");
        Store(shop, "cart");
        Store(pilot, "loop");
    }

    void RepoDoc(string id, string footprint) => run.Write($"knowledge/repos/{id}.md",
        FactoryRun.Doc("type: repo", $"title: {id}", "description: A repo.", "status: active", $"resource: https://example.com/acme/{id}.git", $"footprint: {footprint}"));

    string Checkout(string id, string footprint)
    {
        var top = Directory.CreateDirectory(Path.Combine(run.Root, id)).FullName;
        Git(top, "init", "-q", "-b", "main");
        Git(top, "remote", "add", "origin", $"git@example.com:acme/{id}.git");
        RepoDoc(id, footprint);
        return top;
    }

    static string T(string id, string status, string labels, string label = "", string deps = "") =>
        $$"""{"id":"{{id}}","status":"{{status}}","title":"Task {{id}}","labels":[{{Quoted(labels, label)}}],"dependencies":[{{Quoted(deps)}}],"references":[]}""";

    static string Quoted(params string[] items) => string.Join(',', items.Where(i => i.Length > 0).Select(i => $"\"{i}\""));

    static void Board(string root, params string[] tasks)
    {
        Directory.CreateDirectory(Path.Combine(root, "backlog", "tasks"));
        Directory.CreateDirectory(Path.Combine(root, "backlog", "decisions"));
        File.WriteAllText(Path.Combine(root, "backlog", "config.yml"), "statuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        File.WriteAllText(Path.Combine(root, "statuses"), "To Do, In Progress, Done\n");
        File.WriteAllText(Path.Combine(root, "tasks.json"), $$"""{"tasks":[{{string.Join(',', tasks)}}]}""");
    }

    static void Decision(string root, string title) => File.WriteAllText(Path.Combine(root, "backlog", "decisions", "decision-1 - x.md"),
        $"---\nid: decision-1\ntitle: {title}\n---\n## Context\n\n### Related\n\n- TASK-1: the first\n");

    static void Store(string root, string change)
    {
        Directory.CreateDirectory(Path.Combine(root, "openspec", "changes", change));
        File.WriteAllText(Path.Combine(root, "changes.json"), $$"""{"changes":[{"name":"{{change}}","status":"in-progress"}]}""");
    }

    string? Tool(string name) => Path.Combine(bin, name) is var file && File.Exists(file) ? file : null;

    WorkReader Reader((string, string)? here = null) => new(Ws, here, Tool, doc => recorded.GetValueOrDefault(doc.Id));

    ViewModel Model(WorkGraph graph, string? repo = null)
    {
        var m = new ViewModel(graph, i => ItemContent.Load(Ws, i, Tool), choice: repo is null ? RepoChoice.All : RepoChoice.Of(repo));
        m.SetList(null);
        return m;
    }

    static List<string> Rows(ViewModel m, ItemKind kind) => m.Rows.Where(i => i.Kind == kind).Select(i => i.Id + (i.Repo is null ? "" : $" ({i.Repo})")).ToList();

    static void Select(ViewModel m, string id, string? repo) => m.Select(m.Rows.ToList().FindIndex(i => i.Id == id && i.Repo == repo));

    static List<string> Links(ViewModel m) => m.Links.Select(l => $"{l.Relation} {l.Item.Id}" + (l.Item.Repo is null ? "" : $" ({l.Item.Repo})")).ToList();

    [Fact]
    public void Boards_and_stores_of_every_footprint_are_listed_and_marked()
    {
        if (Skip) return;
        var graph = Reader().All();
        var m = Model(graph);

        Assert.Equal(["TASK-1", "TASK-2", "TASK-1 (pilot)", "TASK-7 (pilot)", "TASK-8 (pilot)"], Rows(m, ItemKind.Task));
        Assert.Equal(["decision-1", "decision-1 (pilot)"], Rows(m, ItemKind.Decision));
        Assert.Equal(["own", "login (app)", "loop (pilot)", "cart (shop)"], Rows(m, ItemKind.Change));
        Assert.Equal(["ws-spec", "app-spec (app)", "pilot-spec (pilot)", "shop-spec (shop)"], Rows(m, ItemKind.Spec));

        m = Model(graph, "pilot");
        // The workspace's TASK-1 is labelled with it.
        Assert.Equal(["TASK-1", "TASK-1 (pilot)", "TASK-7 (pilot)", "TASK-8 (pilot)"], Rows(m, ItemKind.Task));
        Assert.Equal(["decision-1 (pilot)"], Rows(m, ItemKind.Decision));
        Assert.Equal("", m.ChoiceNote);
        Assert.Equal(3, m.OpenTasks(RepoChoice.Of("pilot")));
        // Shipped is the last status of pilot's own board, so it starts hidden as Done does.
        Assert.DoesNotContain("TASK-8", new ViewModel(graph).Rows.Select(r => r.Id));
    }

    [Fact]
    public void The_same_ID_on_two_boards_has_its_own_links_and_text()
    {
        if (Skip) return;
        var m = Model(Reader().All());

        Select(m, "TASK-1", null);
        Assert.Equal(["decision decision-1", "repo repos/pilot"], Links(m));
        Assert.Contains("Text of TASK-1 in ws.", m.Content);
        Assert.Contains("open backlog task view TASK-1", m.Heading());

        Select(m, "TASK-1", "pilot");
        Assert.Equal(["needed-by TASK-7 (pilot)", "change loop (pilot)", "decision decision-1 (pilot)", "repo repos/pilot"], Links(m));
        Assert.Contains("Text of TASK-1 in pilot.", m.Content);
        Assert.Contains($"open cd {pilot} && backlog task view TASK-1", m.Heading());

        Select(m, "decision-1", "pilot");
        Assert.Equal(["task TASK-1 (pilot)"], Links(m));
        Assert.Contains("Decided in pilot.", m.Content);

        // At specs the slices are on the workspace's board.
        Select(m, "cart", "shop");
        Assert.Equal(["spec shop-spec (shop)", "task TASK-2", "repo repos/shop"], Links(m));
        Assert.Contains("# cart in shop", m.Content);
        Select(m, "pilot-spec", "pilot");
        Assert.Equal(["change loop (pilot)", "task TASK-1 (pilot)", "repo repos/pilot"], Links(m));
    }

    [Fact]
    public void Boards_in_targets_are_listed_read_and_edited_there()
    {
        if (Skip) return;
        string At(string id) => Path.Combine(Ws, "targets", id);
        Board(At("app"), T("APP-1", "To Do", "login"), T("APP-2", "Done", "", deps: "APP-1"));
        Board(At("shop"), T("SHOP-1", "To Do", "cart"), T("TASK-1", "To Do", ""));
        Decision(At("app"), "App");
        run.Write("knowledge/ideas/x.md", FactoryRun.Doc("type: idea", "title: X", "description: An idea.", "status: draft", "tasks: [APP-1]"));
        var reader = Reader();
        var graph = reader.All();
        var m = Model(graph);

        Assert.Equal(["TASK-1", "TASK-2", "APP-1 (app)", "APP-2 (app)", "TASK-1 (shop)", "SHOP-1 (shop)", "TASK-1 (pilot)", "TASK-7 (pilot)", "TASK-8 (pilot)"],
            graph.Tasks.Select(t => t.Id + (t.Repo is null ? "" : $" ({t.Repo})")).OrderBy(t => t.EndsWith("(pilot)") ? 3 : t.EndsWith("(shop)") ? 2 : t.EndsWith("(app)") ? 1 : 0).ThenByDescending(t => t.StartsWith("TASK")).ThenBy(t => t));
        Assert.Equal(["decision-1 (app)"], Rows(Model(graph, "app"), ItemKind.Decision));

        Select(m, "APP-1", "app");
        Assert.Equal(["needed-by APP-2 (app)", "change login (app)", "repo repos/app", "doc ideas/x"], Links(m));
        Assert.Contains("Text of APP-1 in app.", m.Content);
        Assert.Contains("open cd targets/app && backlog task view APP-1", m.Heading());

        // At specs the board is in the workspace, beside the older tasks on the workspace's own, and the change in the repo.
        Select(m, "cart", "shop");
        Assert.Equal(["spec shop-spec (shop)", "task SHOP-1 (shop)", "task TASK-2", "repo repos/shop"], Links(m));
        Select(m, "SHOP-1", "shop");
        Assert.Contains("Text of SHOP-1 in shop.", m.Content);
        Assert.True(Updates.Run(Offered(m, "Set status").Steps("Done"), Exec).Ok);
        Assert.Contains("SHOP-1 Done", File.ReadAllText(Path.Combine(At("shop"), "backlog", "tasks", "edited")));
        Assert.False(File.Exists(Path.Combine(shop, "backlog")));
        Assert.Contains(Path.Combine(At("app"), "backlog"), BoardWatch.Folders(Ws));
    }

    [Fact]
    public void The_checkout_the_view_runs_in_comes_before_the_recorded_one()
    {
        if (Skip) return;
        var wt = Path.Combine(run.Root, "wt");
        Board(wt, T("TASK-9", "To Do", ""));
        Assert.Equal(["TASK-9 (pilot)"], Rows(Model(Reader(("pilot", wt)).All()), ItemKind.Task).Where(t => t.EndsWith("(pilot)", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_repo_with_no_checkout_or_an_unreadable_board_says_so_and_the_others_show()
    {
        if (Skip) return;
        recorded.Remove("pilot");
        var m = Model(Reader().All(), "pilot");
        Assert.Equal("No checkout of pilot is recorded on this machine, so its board and specs are not shown; run: factory map <path to its checkout>", m.ChoiceNote);
        ViewAppTests.Play(s => new ViewApp(m, () => throw new FactoryException("not read"), _ => (0, "", ""), "ws") { Screen = s },
            new("not shown; run: factory map <path", "", new Key('[')), new("repo app", "factory map <path", Key.Q));
        m.Choose(RepoChoice.All);
        Assert.Contains("cart (shop)", Rows(m, ItemKind.Change));

        recorded["pilot"] = pilot;
        File.WriteAllText(Path.Combine(pilot, "broken"), "");
        m = Model(Reader().All(), "pilot");
        Assert.StartsWith("The board of pilot could not be read: ", m.ChoiceNote);
        Assert.EndsWith("no such board", m.ChoiceNote);
        Assert.Equal(["loop (pilot)"], Rows(m, ItemKind.Change));
    }

    [Fact]
    public void A_workspace_registered_as_a_repo_is_read_once()
    {
        if (Skip) return;
        RepoDoc("self", "full");
        recorded["self"] = Ws;
        Assert.Equal(["TASK-1", "TASK-2"], Rows(Model(Reader().All()), ItemKind.Task).Where(t => !t.Contains('(')));
        Assert.DoesNotContain(Model(Reader().All()).Rows, i => i.Repo == "self");
        recorded.Remove("self"); // then by its origin
        Git(Ws, "remote", "add", "origin", "https://example.com/acme/self");
        Assert.Equal("", Model(Reader().All(), "self").ChoiceNote);
    }

    (int, string, string) Exec(ToolCall call) => ViewCommand.Exec(Ws, call, Tool);

    static Update Offered(ViewModel m, string name) => m.UpdatesFor(m.Selected!).Single(u => u.Name == name);

    [Fact]
    public void An_update_runs_on_the_board_or_store_that_holds_the_item()
    {
        if (Skip) return;
        var reader = Reader();
        var m = Model(reader.All());

        Select(m, "TASK-1", "pilot");
        var set = Offered(m, "Set status");
        Assert.Equal(["To Do", "Shipped"], set.Choices); // of pilot's own board
        Assert.True(Updates.Run(set.Steps("Shipped"), Exec).Ok);
        m.Reload(reader.All());
        Assert.Equal(["TASK-1 To Do", "TASK-1 Shipped"], m.Rows.Where(i => i.Id == "TASK-1").Select(i => $"{i.Id} {i.Status}"));

        Select(m, "TASK-1", null);
        Assert.True(Updates.Run(Offered(m, "Set status").Steps("Done"), Exec).Ok);
        m.Reload(reader.All());
        Assert.Equal(["TASK-1 Done", "TASK-1 Shipped"], m.Rows.Where(i => i.Id == "TASK-1").Select(i => $"{i.Id} {i.Status}"));

        foreach (var (change, repo, folder) in new[] { ("own", null, "ws"), ("login", "app", "app"), ("cart", "shop", "shop"), ("loop", "pilot", "pilot") })
        {
            Select(m, change, repo);
            Assert.Equal(new Outcome(true, $"{change} is valid in {folder}"), Updates.Run(Offered(m, "Validate").Steps(""), Exec));
        }
        Assert.Contains($"run in {pilot}:\n\nfactory tasks-md loop\nopenspec archive loop\n", Offered(m, "Archive (shows the commands)").Shown);
    }

    /// <summary>The screen over a reader, as `factory view` sets it up.</summary>
    ViewApp Screen(WorkReader reader, ViewModel model, Func<Terminal.Gui.App.IApplication> screen)
    {
        var app = new ViewApp(model, reader.All, Exec, "ws", BoardWatch.Folders(Ws)) { Screen = screen, Rest = reader.WithRepos };
        reader.Reading = app.Watch;
        return app;
    }

    [Fact]
    public void The_first_screen_is_drawn_before_the_repos_boards_are_read()
    {
        if (Skip) return;
        var hold = Path.Combine(pilot, "hold"); // pilot's backlog answers only once this is gone
        File.WriteAllText(hold, "");
        var reader = Reader();
        var m = Model(reader.First());
        Assert.True(reader.HasRepos);
        ViewAppTests.Play(s => Screen(reader, m, s),
            new("TASK-2", "TASK-7", Key.F1),
            new("TASK-2", "TASK-7", new Key('[')), // to shop
            new("Reading the specs of shop...", "TASK-7", new Key('[')),
            new("Reading the board and specs of pilot...", "TASK-7", Key.F1, () => File.Delete(hold)),
            new("TASK-7 (pilot)", "Reading the", Key.Q));
    }

    [Fact]
    public void An_edit_in_a_repos_checkout_shows_without_a_reload()
    {
        if (Skip) return;
        var reader = Reader();
        ViewAppTests.PlayAt(200, s => Screen(reader, Model(reader.First(), "pilot"), s),
            new("TASK-7 (pilot)", "Edited there", Key.F1, () =>
            {
                File.WriteAllText(Path.Combine(pilot, "tasks.json"), File.ReadAllText(Path.Combine(pilot, "tasks.json")).Replace("Task TASK-7", "Edited there"));
                File.WriteAllText(Path.Combine(pilot, "backlog", "tasks", "task-7 - x.md"), "x");
            }),
            new("Edited there", "", Key.Q));
    }

    [Fact]
    public void A_repos_task_has_badges_for_that_repos_worktrees()
    {
        if (Skip) return;
        void Write(string root, string status) => File.WriteAllText(Path.Combine(root, "backlog", "tasks", "task-1 - x.md"),
            $"---\nid: TASK-1\ntitle: Task TASK-1\nstatus: {status}\n---\n");
        Write(pilot, "In Progress");
        Git(pilot, "add", "-A");
        Commit(pilot);
        var wt = Path.Combine(run.Root, "wa");
        Git(pilot, "worktree", "add", "-q", "-b", "other", wt);
        Write(wt, "Shipped");
        File.WriteAllText(Path.Combine(wt, "backlog", "tasks", "task-20 - x.md"), "---\nid: TASK-20\ntitle: New there\nstatus: To Do\n---\nBody there.\n");

        var watched = new List<string>();
        var reader = Reader();
        reader.Reading = f => { lock (watched) watched.AddRange(f); };
        var m = Model(reader.All());

        Select(m, "TASK-1", "pilot");
        Assert.Equal("wa: Shipped", string.Concat(m.BadgeSpans(m.Selected!).Select(s => s.Text)));
        Select(m, "TASK-1", null);
        Assert.Empty(m.BadgeSpans(m.Selected!));
        Select(m, "TASK-20", "pilot");
        Assert.Contains("Body there.", m.Content);
        Assert.Empty(m.UpdatesFor(m.Selected!));
        Assert.Contains(Path.Combine(wt, "backlog"), watched);
        Assert.Contains(Path.Combine(pilot, "backlog"), watched);
        Assert.DoesNotContain(watched, f => f.StartsWith(Path.Combine(shop, "backlog"), StringComparison.Ordinal));
    }

    [Fact]
    public void A_reference_and_an_element_on_a_repos_board_are_that_repos()
    {
        var graph = new WorkGraph
        {
            Tasks = [new("TASK-1", "One", "To Do", [], null, [], ["groma:motor", "notes.txt", "knowledge/repos/pilot.md"], Repo: "pilot"),
                new("TASK-2", "Two", "To Do", [], null, [], ["groma:pilot/motor", "groma:motor"])],
            Decisions = [], Changes = [], Specs = [], DeltaSpecs = _ => [],
            Docs = WorkLoader.LoadDocs(Ws),
            Checkouts = new Dictionary<string, string> { ["pilot"] = pilot },
            ElementStatus = (repo, _) => repo is null ? "no map" : "",
        };
        File.WriteAllText(Path.Combine(pilot, "notes.txt"), "in the checkout");
        run.Write("notes.txt", "in the workspace");
        var links = graph.Links(graph.Item(graph.Tasks[0]));
        Assert.Equal(["repo repos/pilot", "doc repos/pilot", "element motor", "reference notes.txt"], links.Select(l => $"{l.Relation} {l.Item.Id}"));
        Assert.Equal(("pilot", pilot), (links[2].Item.Repo, links[2].Item.Checkout));
        Assert.Equal(["TASK-1", "TASK-2"], graph.Links(links[2].Item).Where(l => l.Relation == "task").Select(l => l.Item.Id));
        Assert.Contains("in the checkout", ItemContent.Load(Ws, links[3].Item));
        File.Delete(Path.Combine(pilot, "notes.txt")); // then it may be the workspace's
        Assert.Contains("in the workspace", ItemContent.Load(Ws, links[3].Item));
    }
}
