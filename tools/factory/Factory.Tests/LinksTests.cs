using System.Text.Json;
using Factory.Cli;
using Factory.Cli.Okf;
using Factory.Cli.Work;

namespace Factory.Tests;

// The work graph behind `factory links`: which items it finds and how they link.
public class WorkGraphTests
{
    static WorkTask T(string id, string status = "To Do", string[]? labels = null, string? parent = null,
        string[]? deps = null, string[]? refs = null) =>
        new(id, $"Task {id}", status, labels ?? [], parent, deps ?? [], refs ?? []);

    static WorkGraph Graph(Func<WorkChange, IReadOnlyList<string>>? deltas = null) => new()
    {
        Tasks =
        [
            T("T-1", "Done", ["add-imu", "pilot"]),
            T("T-2", labels: ["add-imu"], deps: ["T-1"], refs: ["knowledge/research/imu.md", "https://example.com/issues/4", "src/imu.c"]),
            T("T-3", parent: "T-2", deps: ["T-9"]),
            T("T-10", "Done", ["old-one"]),
        ],
        Decisions = [new("decision-1", "Use the BNO055", "accepted")],
        Changes =
        [
            new("add-imu", "in-progress", false, "pilot"),
            new("old-one", "complete", true, "pilot"),
            new("tidy", "no-tasks", false, null),
        ],
        Specs = [new("motor", "pilot"), new("imu-bus", null)],
        Docs =
        [
            new("research/imu", "research", "IMU choice", "draft", ["T-1"], "", ["pilot"]),
            new("ideas/imu", "idea", "Add an IMU", "promoted", [], "add-imu", []),
            new("repos/pilot", "repo", "Pilot", "active", [], "", []),
        ],
        DeltaSpecs = deltas ?? (c => c.Name == "add-imu" ? ["imu", "motor"] : []),
    };

    static List<(string, string)> Links(WorkGraph g, string query) =>
        g.Links(g.Find(query).Single()).Select(l => (l.Relation, $"{l.Item.KindName} {l.Item.Id}")).ToList();

    [Fact]
    public void A_task_links_to_its_family_change_repo_and_docs()
    {
        Assert.Equal([
            ("subtask", "task T-3"),
            ("depends-on", "task T-1"),
            ("change", "change add-imu"),
            ("doc", "doc research/imu"),
            ("reference", "reference https://example.com/issues/4"),
            ("reference", "reference src/imu.c"),
        ], Links(Graph(), "T-2"));
    }

    [Fact]
    public void A_dependency_off_the_board_is_still_shown()
    {
        var g = Graph();
        var links = g.Links(g.Find("T-3").Single());
        Assert.Equal(new WorkItem(ItemKind.Task, "T-9", "", "not on the board"), links.Single(l => l.Relation == "depends-on").Item);
        Assert.Equal("T-2", links.Single(l => l.Relation == "parent").Item.Id);
    }

    [Fact]
    public void A_change_links_to_its_tasks_specs_docs_and_repo()
    {
        var g = Graph();
        Assert.Equal([
            ("spec", "spec imu"),
            ("spec", "spec motor"),
            ("task", "task T-1"),
            ("task", "task T-2"),
            ("repo", "doc repos/pilot"),
            ("doc", "doc ideas/imu"),
        ], Links(g, "add-imu"));
        // A spec the change adds is not a living spec yet.
        Assert.Equal("proposed", g.Links(g.Find("add-imu").Single()).First(l => l.Item.Id == "imu").Item.Status);
    }

    [Fact]
    public void An_archived_change_asks_for_no_deltas()
    {
        var g = Graph(c => throw new InvalidOperationException($"asked for {c.Name}"));
        Assert.Equal([("task", "task T-10"), ("repo", "doc repos/pilot")], Links(g, "old-one"));
        Assert.Equal("archived", g.Find("old-one").Single().Status);
    }

    [Fact]
    public void A_spec_links_to_the_active_changes_that_touch_it_asking_each_once()
    {
        var asked = 0;
        var g = Graph(c => { asked++; return c.Name == "add-imu" ? ["motor"] : []; });
        Assert.Equal([("change", "change add-imu"), ("repo", "doc repos/pilot")], Links(g, "motor"));
        Links(g, "motor");
        Assert.Equal(1, asked); // add-imu only: tidy lives in another store, old-one is archived
    }

    [Fact]
    public void A_doc_links_to_its_tasks_change_and_repos()
    {
        Assert.Equal([("task", "task T-1"), ("task", "task T-2"), ("repo", "doc repos/pilot")], Links(Graph(), "research/imu"));
        Assert.Equal([("change", "change add-imu")], Links(Graph(), "knowledge/ideas/imu.md"));
    }

    [Fact]
    public void A_repo_doc_links_to_its_tasks_changes_and_specs()
    {
        Assert.Equal([
            ("change", "change add-imu"),
            ("change", "change old-one"),
            ("spec", "spec motor"),
            ("task", "task T-1"),
        ], Links(Graph(), "pilot"));
    }

    [Fact]
    public void Finds_by_kind_prefix_and_store()
    {
        var g = Graph() is var x ? new WorkGraph
        {
            Tasks = x.Tasks, Decisions = x.Decisions, Docs = x.Docs, DeltaSpecs = x.DeltaSpecs,
            Changes = [.. x.Changes, new("motor", "no-tasks", false, null)],
            Specs = x.Specs,
        } : null!;
        Assert.Equal(2, g.Find("motor").Count);
        Assert.Equal(ItemKind.Spec, g.Find("spec:motor").Single().Kind);
        Assert.Equal(ItemKind.Change, g.Find("motor", ".").Single().Kind);
        Assert.Equal(ItemKind.Spec, g.Find("motor", "pilot").Single().Kind);
        Assert.Equal("decision-1", g.Find("DECISION-1").Single().Id);
        Assert.Empty(g.Find("nothing"));
    }

    [Theory]
    [InlineData("knowledge/research/imu.md", "research/imu")]
    [InlineData("./knowledge/research/imu", "research/imu")]
    [InlineData("research/imu.md", "research/imu")]
    [InlineData("research/imu", "research/imu")]
    [InlineData("https://example.com/a/b.md", null)]
    [InlineData("src/imu.c", null)]
    [InlineData("README.md", null)]
    public void Reads_a_doc_id_from_a_path(string path, string? id) => Assert.Equal(id, WorkGraph.DocId(path));

    [Fact]
    public void Parses_the_tools_json()
    {
        var tasks = WorkLoader.ParseTasks("""
            {"schemaVersion":1,"tasks":[
              {"id":"T-1","title":"One","status":"Done","labels":["a"],"parentTaskId":null,"dependencies":["T-0"],"references":["x.md"]},
              {"id":"T-2","title":"Gone","status":"To Do","archived":true}]}
            """);
        Assert.Equal("T-1", tasks.Single().Id);
        Assert.Null(tasks[0].Parent);
        Assert.Equal(["T-0"], tasks[0].Dependencies);
        Assert.Equal(["x.md"], tasks[0].References);

        Assert.Equal([new WorkDecision("decision-1", "D", "accepted")],
            WorkLoader.ParseDecisions("""{"decisions":[{"id":"decision-1","title":"D","status":"accepted"}]}"""));
        Assert.Equal([new WorkChange("old", "complete", true, "r")],
            WorkLoader.ParseChanges("""{"changes":[{"name":"2026-12-01-old","status":"complete","archived":true}]}""", "r"));
        Assert.Equal([new WorkSpec("motor", null)], WorkLoader.ParseSpecs("""{"specs":[{"id":"motor"}]}""", null));
        Assert.Equal(["imu", "motor"], WorkLoader.ParseDeltaSpecs("""{"deltas":[{"spec":"imu"},{"spec":"motor"},{"spec":"imu"}]}"""));
        Assert.Throws<FactoryException>(() => WorkLoader.ParseSpecs("[]", null));
    }

    [Fact]
    public void Frontmatter_reads_inline_and_block_lists()
    {
        var fm = Frontmatter.Parse("---\ntasks: [T-1, \"T-2\"]\nrepos:\n  - pilot # main\n  - 'web'\nchange: one\n---\n");
        Assert.Equal(["T-1", "T-2"], fm.GetList("tasks"));
        Assert.Equal(["pilot", "web"], fm.GetList("repos"));
        Assert.Equal(["one"], fm.GetList("change"));
        Assert.Empty(fm.GetList("tags"));
        Assert.Empty(fm.Errors);
    }
}

// End to end: factory links with stand-in backlog and openspec on PATH.
public class LinksCommandTests
{
    static FactoryRun Workspace()
    {
        var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        f.Write("backlog/config.yml", "statuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        f.Write("knowledge/repos/pilot.md", FactoryRun.Doc("type: repo", "title: Pilot", "description: A repo.", "status: active", "footprint: none", "store: pilot"));
        f.Write("knowledge/ideas/imu.md", FactoryRun.Doc("type: idea", "title: Add an IMU", "description: An idea.", "status: promoted", "change: add-imu", "tasks:", "  - T-1"));
        f.Write("targets/pilot/openspec/changes/add-imu/proposal.md", "## Why\n");
        f.Write("tasks.json", """
            {"tasks":[{"id":"T-1","title":"Read the IMU","status":"To Do","labels":["add-imu","pilot"],"dependencies":[],"references":["knowledge/ideas/imu.md"]},
                      {"id":"T-2","title":"Tune","status":"To Do","labels":[],"dependencies":["T-1"],"references":[]}]}
            """);
        f.Write("decisions.json", """{"decisions":[{"id":"decision-1","title":"Use the BNO055","status":"accepted"}]}""");
        f.Write("targets/pilot/changes.json", """{"changes":[{"name":"add-imu","status":"in-progress"}]}""");
        f.Write("targets/pilot/specs.json", """{"specs":[{"id":"motor"}]}""");
        f.Write("targets/pilot/show.json", """{"deltas":[{"spec":"motor"}]}""");
        // Each stand-in answers from a file in the folder it runs in, as the real ones read their own store.
        f.Write("bin/backlog", """
            #!/bin/sh
            case "$1 $2 $3" in
              "task list --json") cat tasks.json ;;
              "decision list --json") cat decisions.json ;;
              *) exit 9 ;;
            esac
            """.Replace("\r\n", "\n"));
        f.Write("bin/openspec", """
            #!/bin/sh
            case "$1 $2" in
              "list --all") cat changes.json ;;
              "list --specs") cat specs.json ;;
              "show add-imu") cat show.json ;;
              *) exit 9 ;;
            esac
            """.Replace("\r\n", "\n"));
        if (!OperatingSystem.IsWindows())
            foreach (var tool in new[] { "backlog", "openspec" })
                File.SetUnixFileMode(Path.Combine(f.Workspace, "bin", tool), (UnixFileMode)0b111_101_101);
        return f;
    }

    static RunResult Links(FactoryRun f, params string[] args) =>
        f.RunWith(f.Workspace, null, [("PATH", Path.Combine(f.Workspace, "bin") + ":/usr/bin:/bin")], ["links", .. args]);

    [Fact]
    public void Prints_a_task_and_its_links_with_the_commands_that_open_them()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        var r = Links(f, "t-1");
        Assert.Equal("", r.Stderr);
        Assert.Equal(0, r.ExitCode);
        Assert.Equal("""
            task T-1: Read the IMU [To Do]
              backlog task view T-1

            needed by
              task T-2: Tune [To Do]
                  backlog task view T-2
            change
              change add-imu (repo pilot) [in-progress]
                  openspec show add-imu --type change --store pilot
            repo
              doc repos/pilot: Pilot [active]
                  knowledge/repos/pilot.md
            doc
              doc ideas/imu: Add an IMU [promoted]
                  knowledge/ideas/imu.md

            """.Replace("\r\n", "\n"), r.Stdout);
    }

    [Fact]
    public void Prints_json_for_a_change()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        var r = Links(f, "--json", "add-imu");
        Assert.Equal(0, r.ExitCode);
        using var doc = JsonDocument.Parse(r.Stdout);
        var root = doc.RootElement;
        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal("links", root.GetProperty("kind").GetString());
        Assert.Equal("pilot", root.GetProperty("item").GetProperty("repo").GetString());
        Assert.Equal(
            ["spec motor", "task T-1", "repo repos/pilot", "doc ideas/imu"],
            root.GetProperty("links").EnumerateArray().Select(l => $"{l.GetProperty("relation").GetString()} {l.GetProperty("id").GetString()}"));
        Assert.Equal("openspec show motor --type spec --store pilot",
            root.GetProperty("links")[0].GetProperty("open").GetString());
    }

    [Fact]
    public void An_unknown_or_ambiguous_name_fails()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        var r = Links(f, "nothing");
        Assert.Equal(1, r.ExitCode);
        Assert.Equal("factory: links: no task, decision, change, spec or knowledge doc is named nothing\n", r.Stderr);

        f.Write("knowledge/research/add-imu.md", FactoryRun.Doc("type: research", "title: x", "description: x.", "status: draft"));
        File.WriteAllText(Path.Combine(f.Workspace, "targets/pilot/specs.json"), """{"specs":[{"id":"motor"},{"id":"add-imu"}]}""");
        var amb = Links(f, "add-imu");
        Assert.Equal(1, amb.ExitCode);
        Assert.Contains("add-imu names 2 items: change add-imu (repo pilot), spec add-imu (repo pilot)", amb.Stderr);
        Assert.Equal(0, Links(f, "spec:add-imu").ExitCode);
    }

    [Fact]
    public void Needs_an_item()
    {
        using var f = Workspace();
        Assert.Equal(1, Links(f).ExitCode);
        Assert.Equal(1, Links(f, "--bogus", "T-1").ExitCode);
    }
}
