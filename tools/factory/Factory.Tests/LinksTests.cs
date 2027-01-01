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

    static WorkGraph Graph(Func<WorkChange, IReadOnlyList<string>>? deltas = null,
        Func<WorkDecision, IReadOnlyList<RelatedEntry>>? related = null,
        Func<WorkChange, IReadOnlyList<string>>? archived = null,
        Func<string?, string, string>? elements = null,
        WorkTask[]? more = null,
        WorkDoc[]? docs = null) => new()
    {
        Tasks =
        [
            T("T-1", "Done", ["add-imu", "pilot"]),
            T("T-2", labels: ["add-imu"], deps: ["T-1"], refs: ["knowledge/research/imu.md", "https://example.com/issues/4", "src/imu.c"]),
            T("T-3", parent: "T-2", deps: ["T-9"]),
            T("T-10", "Done", ["old-one"]),
            .. more ?? [],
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
            .. docs ?? [],
        ],
        DeltaSpecs = deltas ?? (c => c.Name == "add-imu" ? ["imu", "motor"] : []),
        DecisionRelated = related ?? (_ => []),
        ArchivedSpecs = archived ?? (_ => []),
        ElementStatus = elements ?? ((_, _) => "not checked"),
    };

    static List<(string, string)> Links(WorkGraph g, string query) =>
        g.Links(g.Find(query).Single()).Select(l => (l.Relation, $"{l.Item.KindName} {l.Item.Id}")).ToList();

    [Fact]
    public void A_spec_lists_the_tasks_of_each_change_that_touches_it()
    {
        var g = Graph(archived: c => c.Name == "old-one" ? ["motor"] : []);
        Assert.Equal(["add-imu ", "old-one ", "T-1 add-imu", "T-2 add-imu", "T-10 old-one", "repos/pilot "],
            g.Links(g.Find("spec:motor").Single()).Select(l => $"{l.Item.Id} {l.Via}"));
        // A task reached any other way names no change in between.
        Assert.All(g.Links(g.Find("change:add-imu").Single()), l => Assert.Null(l.Via));
    }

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
        var imu = g.Links(g.Find("add-imu").Single()).First(l => l.Item.Id == "imu").Item;
        Assert.Equal("proposed", imu.Status);
        // openspec show finds no spec that is not living yet.
        Assert.Equal("openspec show add-imu --type change --store pilot", imu.Open);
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
        Assert.Equal([("change", "change add-imu"), ("task", "task T-1"), ("task", "task T-2"), ("repo", "doc repos/pilot")], Links(g, "motor"));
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

    [Fact]
    public void A_decision_links_to_what_its_Related_list_names_and_they_link_back()
    {
        var asked = 0;
        var g = Graph(related: d =>
        {
            asked++;
            return [new("T-2"), new("change:add-imu"), new("IMU research", "knowledge/research/imu.md"), new("pilot"), new("NOPE-1")];
        });
        Assert.Equal([
            ("change", "change add-imu"),
            ("task", "task T-2"),
            ("repo", "doc repos/pilot"),
            ("doc", "doc research/imu"),
            ("reference", "reference NOPE-1"),
        ], Links(g, "decision-1"));
        Assert.Contains(("decision", "decision decision-1"), Links(g, "T-2"));
        Assert.Contains(("decision", "decision decision-1"), Links(g, "add-imu"));
        Assert.Contains(("decision", "decision decision-1"), Links(g, "research/imu"));
        Assert.DoesNotContain(("decision", "decision decision-1"), Links(g, "T-1"));
        Assert.Equal(1, asked);
    }

    static WorkDoc Citing(params string[] sources) =>
        new("research/audit", "research", "Audit", "draft", [], "", [], Sources: sources);

    [Fact]
    public void A_docs_sources_are_cites_links_both_ways()
    {
        var g = Graph(docs: [Citing("../../backlog/tasks/t-1%20-%20Any%20title.md", "imu.md#findings", "https://example.com/knowledge/ideas/imu.md",
            "../../docs/guide.md", "../../backlog/tasks", "audit.md")]);
        Assert.Equal([("cites", "task T-1"), ("cites", "doc research/imu")], Links(g, "research/audit"));
        Assert.Contains(("cited-by", "doc research/audit"), Links(g, "T-1"));
        Assert.Contains(("cited-by", "doc research/audit"), Links(g, "research/imu"));
        Assert.DoesNotContain(Links(g, "ideas/imu"), l => l.Item1 == "cited-by");
    }

    [Theory]
    [InlineData("../../backlog/completed/t-10 - Task.md", "task T-10")]
    [InlineData("../../backlog/decisions/decision-1%20-%20Use-the-BNO055.md", "decision decision-1")]
    [InlineData("../../targets/pilot/openspec/changes/add-imu/design.md", "change add-imu")]
    [InlineData("../../targets/pilot/openspec/changes/old-one/proposal.md", "change old-one")] // archived since
    [InlineData("../../openspec/changes/tidy", "change tidy")]
    [InlineData("../../targets/pilot/openspec/specs/motor/spec.md", "spec motor")]
    [InlineData("../ideas/imu.md", "doc ideas/imu")]
    [InlineData("knowledge/ideas/imu.md", "doc ideas/imu")] // from the workspace root
    [InlineData("../../openspec/specs/motor/spec.md", null)] // another store's spec
    [InlineData("../../backlog/tasks/t-99 - Gone.md", null)]
    [InlineData("../../../backlog/tasks/t-1 - Outside.md", null)]
    [InlineData("../ideas/gone.md", null)]
    public void A_source_resolves_to_the_item_its_path_names(string resource, string? item) =>
        Assert.Equal(item is null ? [] : [("cites", item)], Links(Graph(docs: [Citing(resource)]), "research/audit"));

    [Fact]
    public void A_task_names_groma_elements_and_each_is_checked_once()
    {
        var checks = new List<string>();
        var g = Graph(
            more: [T("T-20", refs: ["groma:imu-driver", "groma:pilot/motor-loop", "groma:gone"])],
            elements: (repo, id) => { checks.Add($"{repo}/{id}"); return id is "gone" or "never-named" ? "not found" : ""; });
        var links = g.Links(g.Find("T-20").Single());
        Assert.Equal(
            ["element gone  not found", "element imu-driver  ", "element motor-loop pilot "],
            links.Select(l => $"{l.Relation} {l.Item.Id} {l.Item.Repo} {l.Item.Status}"));
        Assert.Equal("cd targets/pilot && groma view motor-loop --plain", links[2].Item.Open);
        Assert.Equal("groma view imu-driver --plain", links[1].Item.Open);

        Assert.Equal([("task", "task T-20"), ("repo", "doc repos/pilot")], Links(g, "groma:pilot/motor-loop"));
        Assert.Equal(ItemKind.Element, g.Find("groma:gone").Single().Kind); // a task names it, so it is shown
        Assert.Empty(g.Find("groma:never-named"));
        Assert.Equal(4, checks.Count); // three from T-20, one for never-named
    }

    [Theory]
    [InlineData("groma:imu", null, "imu")]
    [InlineData("GROMA:pilot/imu", "pilot", "imu")]
    [InlineData("groma:", null, null)]
    [InlineData("groma:/imu", null, null)]
    [InlineData("groma:a/b/c", null, null)]
    [InlineData("knowledge/research/imu.md", null, null)]
    public void Reads_a_groma_reference(string reference, string? repo, string? id)
    {
        var g = WorkGraph.GromaRef(reference);
        Assert.Equal(id, g?.Id);
        Assert.Equal(repo, g?.Repo);
    }

    [Fact]
    public void An_archived_change_opens_at_its_proposal_in_its_store()
    {
        Assert.Equal("openspec/changes/archive/2026-12-16-done/proposal.md",
            new WorkItem(ItemKind.Change, "done", "done", WorkGraph.Archived, null, "2026-12-16-done").Open);
        Assert.Equal("targets/pilot/openspec/changes/archive/2026-12-01-old-one/proposal.md",
            new WorkItem(ItemKind.Change, "old-one", "old-one", WorkGraph.Archived, "pilot", "2026-12-01-old-one").Open);
        // An active change still opens through openspec show.
        Assert.Equal("openspec show add-imu --type change --store pilot", new WorkItem(ItemKind.Change, "add-imu", "add-imu", "in-progress", "pilot").Open);
    }

    [Fact]
    public void The_graph_carries_an_archived_changes_folder()
    {
        var g = new WorkGraph
        {
            Tasks = [], Decisions = [], Specs = [], Docs = [],
            Changes = [new("old-one", "complete", true, "pilot", "2026-12-01-old-one"), new("live", "in-progress", false, "pilot", "ignored")],
            DeltaSpecs = _ => [], DecisionRelated = _ => [], ArchivedSpecs = _ => [], ElementStatus = (_, _) => "not checked",
        };
        Assert.Equal("targets/pilot/openspec/changes/archive/2026-12-01-old-one/proposal.md", g.Find("old-one").Single().Open);
        Assert.Null(g.Find("live").Single().Folder);
    }

    [Fact]
    public void An_archived_change_shows_the_specs_its_folder_names()
    {
        var g = Graph(archived: c => c.Name == "old-one" ? ["gone", "motor"] : []);
        Assert.Equal([
            ("spec", "spec gone"),
            ("spec", "spec motor"),
            ("task", "task T-10"),
            ("repo", "doc repos/pilot"),
        ], Links(g, "old-one"));
        Assert.Equal("not found", g.Links(g.Find("old-one").Single()).First(l => l.Item.Id == "gone").Item.Status);
        Assert.Equal([("change", "change add-imu"), ("change", "change old-one"), ("task", "task T-1"), ("task", "task T-2"), ("task", "task T-10"), ("repo", "doc repos/pilot")], Links(g, "motor"));
    }

    [Fact]
    public void Reads_a_decisions_Related_list()
    {
        const string content = """
            ## Context

            <!-- SECTION:CONTEXT:BEGIN -->
            Why we chose it.

            ### Related

            - TASK-31: the research task
            - `change:add-imu`, which carries it out
            * [TASK-56](../tasks/task-56%20-%20links.md)
            - [Worktrees](../../knowledge/research/parallel-sessions-worktrees.md) — the research
            not a bullet
            - groma:pilot/imu
            <!-- SECTION:CONTEXT:END -->

            ## Decision

            - TASK-99 is outside the list
            """;
        Assert.Equal([
            new RelatedEntry("TASK-31"),
            new RelatedEntry("change:add-imu"),
            new RelatedEntry("TASK-56", "tasks/task-56 - links.md"),
            new RelatedEntry("Worktrees", "knowledge/research/parallel-sessions-worktrees.md"),
            new RelatedEntry("groma:pilot/imu"),
        ], WorkLoader.ParseRelated(content.Replace("\r\n", "\n")));
        Assert.Empty(WorkLoader.ParseRelated("## Context\n\n- TASK-1\n"));
    }

    [Fact]
    public void Reads_an_archived_changes_specs_folder()
    {
        var dir = Directory.CreateTempSubdirectory("factory-archive-").FullName;
        try
        {
            var specs = Path.Combine(dir, "openspec", "changes", "archive", "2026-12-01-old", "specs");
            Directory.CreateDirectory(Path.Combine(specs, "motor"));
            Directory.CreateDirectory(Path.Combine(specs, "imu"));
            Assert.Equal(["imu", "motor"], WorkLoader.ArchivedSpecs(dir, "2026-12-01-old"));
            Assert.Empty(WorkLoader.ArchivedSpecs(dir, "2026-12-02-none"));
        }
        finally { Directory.Delete(dir, true); }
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
        Assert.Equal([new WorkChange("old", "complete", true, "r", "2026-12-01-old")],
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
        f.Write("decision-1.json", """{"decision":{"id":"decision-1","content":"## Context\n\nNo list yet."}}""");
        f.Write("targets/pilot/changes.json", """{"changes":[{"name":"add-imu","status":"in-progress"}]}""");
        f.Write("targets/pilot/specs.json", """{"specs":[{"id":"motor"}]}""");
        f.Write("targets/pilot/show.json", """{"deltas":[{"spec":"motor"}]}""");
        // Each stand-in answers from a file in the folder it runs in, as the real ones read their own store.
        f.Write("bin/backlog", """
            #!/bin/sh
            case "$1 $2 $3" in
              "task list --json") cat tasks.json ;;
              "decision list --json") cat decisions.json ;;
              "decision view decision-1") cat decision-1.json ;;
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
        f.Write("bin/groma", """
            #!/bin/sh
            [ "$1 $2 $3" = "view imu-driver --plain" ] && [ -d groma ] && echo "imu-driver  component  IMU driver" && exit 0
            echo "unknown target: $2" >&2; exit 1
            """.Replace("\r\n", "\n"));
        if (!OperatingSystem.IsWindows())
            foreach (var tool in new[] { "backlog", "openspec", "groma" })
                FactoryRun.MakeExecutable(Path.Combine(f.Workspace, "bin", tool));
        return f;
    }

    static RunResult Links(FactoryRun f, params string[] args) =>
        f.RunWith(f.Workspace, null, [("PATH", ToolFreePath.After(Path.Combine(f.Workspace, "bin")))], ["links", .. args]);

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
    public void A_notice_and_what_ends_it_link_both_ways()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        f.Write("backlog/tasks/t-1 - x.md", "---\nid: T-1\ntitle: Read the IMU\nstatus: To Do\n---\n");
        f.Write("knowledge/notices/no-motor.md", NoticeTests.Text("Leave the motor off", "Off.", "status: active", "until: T-1"));
        f.Write("knowledge/notices/frozen.md", NoticeTests.Text("Frozen", "Frozen.", "status: active", "until: change:add-imu"));
        f.Write("knowledge/notices/past.md", NoticeTests.Text("Past", "Past.", "status: active", "until: T-1", "expires: 2020-01-01"));

        var r = Links(f, "T-1");
        Assert.Equal("", r.Stderr);
        Assert.Contains("""
            notice
              notice notices/no-motor: Leave the motor off [active]
                  knowledge/notices/no-motor.md
              notice notices/past: Past [inactive: expired 2020-01-01]
                  knowledge/notices/past.md
            """.Replace("\r\n", "\n"), r.Stdout);
        Assert.Contains("  notice notices/frozen: Frozen [active]\n", Links(f, "add-imu").Stdout);

        foreach (var name in new[] { "notices/no-motor", "knowledge/notices/no-motor.md", "no-motor", "notice:no-motor", "doc:notices/no-motor" })
        {
            r = Links(f, name);
            Assert.Equal("", r.Stderr);
            Assert.Contains("task\n  task T-1: Read the IMU [To Do]\n", r.Stdout);
        }
        Assert.Contains("change\n  change add-imu (repo pilot) [in-progress]\n", Links(f, "frozen").Stdout);
        Assert.Equal(1, Links(f, "notice:imu").ExitCode);

        using var doc = JsonDocument.Parse(Links(f, "--json", "past").Stdout);
        var item = doc.RootElement.GetProperty("item");
        Assert.Equal(("notice", "inactive", "expired 2020-01-01"),
            (item.GetProperty("kind").GetString(), item.GetProperty("status").GetString(), item.GetProperty("reason").GetString()));
    }

    [Fact]
    public void A_docs_sources_show_as_cites_and_cited_by_but_urls_do_not()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        f.Write("knowledge/research/audit.md", FactoryRun.Doc("type: research", "title: Audit", "description: x.", "status: stable", "stale_after: 2099-01-01",
            "sources:", "  - title: The task", "    resource: ../../backlog/tasks/t-2%20-%20Tune.md", "  - title: A page", "    resource: https://example.com/x",
            "  - title: Other note", "    resource: other.md"));
        f.Write("knowledge/research/other.md", FactoryRun.Doc("type: research", "title: Other", "description: x.", "status: stable", "stale_after: 2099-01-01",
            "sources:", "  - title: A page", "    resource: https://example.com/x"));

        var r = Links(f, "knowledge/research/audit.md");
        Assert.Equal("", r.Stderr);
        Assert.Equal("""
            doc research/audit: Audit [stable]
              knowledge/research/audit.md

            cites
              task T-2: Tune [To Do]
                  backlog task view T-2
              doc research/other: Other [stable]
                  knowledge/research/other.md

            """.Replace("\r\n", "\n"), r.Stdout);
        Assert.Contains("cited by\n  doc research/audit: Audit [stable]\n", Links(f, "T-2").Stdout);
        var other = Links(f, "research/other").Stdout;
        Assert.Contains("cited by\n  doc research/audit", other);
        Assert.DoesNotContain("example.com", other);
        Assert.DoesNotContain("cites\n", other);

        using var doc = JsonDocument.Parse(Links(f, "--json", "T-2").Stdout);
        Assert.Equal(["depends-on T-1", "cited-by research/audit"], doc.RootElement.GetProperty("links").EnumerateArray()
            .Select(l => $"{l.GetProperty("relation").GetString()} {l.GetProperty("id").GetString()}"));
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
    public void Follows_a_decisions_Related_list_groma_references_and_an_archived_changes_specs()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        f.Write("decision-1.json", """
            {"decision":{"id":"decision-1","content":"## Context\n\n<!-- SECTION:CONTEXT:BEGIN -->\nWhy.\n\n### Related\n\n- T-1: the slice\n- change:add-imu\n<!-- SECTION:CONTEXT:END -->"}}
            """);
        File.WriteAllText(Path.Combine(f.Workspace, "tasks.json"), """
            {"tasks":[{"id":"T-1","title":"Read the IMU","status":"To Do","labels":[],"dependencies":[],"references":["groma:pilot/imu-driver","groma:pilot/nope"]}]}
            """);
        File.WriteAllText(Path.Combine(f.Workspace, "targets/pilot/changes.json"),
            """{"changes":[{"name":"add-imu","status":"in-progress"},{"name":"2026-12-01-old-one","status":"complete","archived":true}]}""");
        f.Write("targets/pilot/groma/project.md", "---\ntype: Groma Project\n---\n");
        f.Write("targets/pilot/openspec/changes/archive/2026-12-01-old-one/specs/motor/spec.md", "## ADDED Requirements\n");

        var task = Links(f, "--json", "T-1");
        Assert.Equal("", task.Stderr);
        using (var doc = JsonDocument.Parse(task.Stdout))
            Assert.Equal(
                ["decision decision-1 accepted", "doc ideas/imu promoted", "element imu-driver ", "element nope not found"],
                doc.RootElement.GetProperty("links").EnumerateArray()
                    .Select(l => $"{l.GetProperty("relation").GetString()} {l.GetProperty("id").GetString()} {l.GetProperty("status").GetString()}"));

        var decision = Links(f, "decision-1");
        Assert.Equal(0, decision.ExitCode);
        Assert.Contains("change\n  change add-imu (repo pilot) [in-progress]", decision.Stdout);
        Assert.Contains("task\n  task T-1: Read the IMU [To Do]", decision.Stdout);

        var element = Links(f, "groma:pilot/imu-driver");
        Assert.Equal(0, element.ExitCode);
        Assert.StartsWith("element imu-driver (repo pilot)\n  cd targets/pilot && groma view imu-driver --plain\n", element.Stdout);
        Assert.Contains("task T-1: Read the IMU", element.Stdout);

        var archived = Links(f, "--json", "old-one");
        Assert.Equal("", archived.Stderr);
        using (var doc = JsonDocument.Parse(archived.Stdout))
            Assert.Equal(["spec motor", "repo repos/pilot"],
                doc.RootElement.GetProperty("links").EnumerateArray()
                    .Select(l => $"{l.GetProperty("relation").GetString()} {l.GetProperty("id").GetString()}"));
        Assert.Contains("change old-one (repo pilot) [archived]", Links(f, "spec:motor").Stdout);
    }

    [Fact]
    public void A_specs_task_follows_the_tasks_label()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        Assert.Contains("via add-imu\n      backlog task view T-1\n", Links(f, "spec:motor").Stdout);
        using (var doc = JsonDocument.Parse(Links(f, "--json", "spec:motor").Stdout))
        {
            Assert.Equal(1, doc.RootElement.GetProperty("schemaVersion").GetInt32());
            var links = doc.RootElement.GetProperty("links").EnumerateArray().ToList();
            var task = Assert.Single(links, l => l.GetProperty("relation").GetString() == "task");
            Assert.Equal("T-1 add-imu", $"{task.GetProperty("id").GetString()} {task.GetProperty("via").GetString()}");
            Assert.All(links.Where(l => l.GetProperty("relation").GetString() != "task"), l => Assert.False(l.TryGetProperty("via", out _)));
        }

        // Only the label changes, and the link moves with it: no file holds a copy.
        File.WriteAllText(Path.Combine(f.Workspace, "tasks.json"), """
            {"tasks":[{"id":"T-1","title":"Read the IMU","status":"To Do","labels":[],"dependencies":[],"references":[]},
                      {"id":"T-2","title":"Other","status":"To Do","labels":["add-imu"],"dependencies":[],"references":[]}]}
            """);
        var moved = Links(f, "spec:motor").Stdout;
        Assert.DoesNotContain("T-1", moved);
        Assert.Contains("via add-imu\n      backlog task view T-2\n", moved);
    }

    [Fact]
    public void An_unknown_or_ambiguous_name_fails()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        var r = Links(f, "nothing");
        Assert.Equal(1, r.ExitCode);
        Assert.Equal("factory: links: no task, decision, change, spec, knowledge doc or groma element is named nothing\n", r.Stderr);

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
