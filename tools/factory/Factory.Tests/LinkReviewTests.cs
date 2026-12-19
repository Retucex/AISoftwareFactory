using System.Text.Json;
using Factory.Cli.Backlog;
using Factory.Cli.Work;
using static Factory.Cli.Backlog.LinkReview;

namespace Factory.Tests;

public class LinkReviewTests
{
    static Dictionary<string, IReadOnlyList<RelatedEntry>> Related(params (string Id, RelatedEntry[] Entries)[] decisions) =>
        decisions.ToDictionary(d => d.Id, d => (IReadOnlyList<RelatedEntry>)d.Entries, StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Lists_an_accepted_decision_that_names_only_tasks()
    {
        var found = DecisionsWithNoChange(
            [new("decision-10", "Agent text", "accepted"), new("decision-2", "Pins", "accepted"), new("decision-14", "Stores", "accepted"),
             new("decision-3", "Draft", "proposed")],
            Related(
                ("decision-10", [new("no change", null, NoChange: true), new("TASK-1")]),
                ("decision-2", [new("TASK-4"), new("TASK-5")]),
                ("decision-14", [new("change:referenced-stores")]),
                ("decision-3", [new("TASK-6")]))).ToList();
        var c = Assert.Single(found);
        Assert.Equal("decision-with-no-change", c.Kind);
        Assert.Equal(["decision-2"], c.Items);
        Assert.Equal(["factory links decision-2"], c.Look);
    }

    [Fact]
    public void Reads_a_no_change_bullet()
    {
        var entries = WorkLoader.ParseRelated("### Related\n\n- No change: sets how agent text is written\n- TASK-1: the task\n");
        Assert.Equal([new RelatedEntry("no change", null, true), new RelatedEntry("TASK-1")], entries);
    }

    [Fact]
    public void A_no_change_bullet_links_to_nothing()
    {
        var g = new WorkGraph
        {
            Tasks = [], Changes = [], Specs = [], Docs = [],
            Decisions = [new("decision-1", "D", "accepted")],
            DeltaSpecs = _ => [],
            DecisionRelated = _ => [new("no change", null, true)],
        };
        Assert.Empty(g.Related(g.Decisions[0]));
    }
}

// End to end: factory index --review with stand-in backlog and openspec on PATH.
public class IndexReviewTests
{
    static FactoryRun Workspace()
    {
        var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        f.Write("backlog/config.yml", "statuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        f.Write("tasks.json", """{"tasks":[{"id":"T-1","status":"To Do","labels":[]}]}""");
        f.Write("decisions.json", """{"decisions":[{"id":"decision-1","title":"Use the BNO055","status":"accepted"},{"id":"decision-2","title":"House rule","status":"accepted"}]}""");
        f.Write("decision-1.json", "{\"decision\":{\"id\":\"decision-1\",\"content\":\"## Context\\n\\n### Related\\n\\n- T-1\\n\"}}");
        f.Write("decision-2.json", "{\"decision\":{\"id\":\"decision-2\",\"content\":\"## Context\\n\\n### Related\\n\\n- no change: a house rule\\n\"}}");
        f.Write("bin/backlog", """
            #!/bin/sh
            case "$1 $2" in
              "task list") cat tasks.json ;;
              "decision list") cat decisions.json ;;
              "decision view") cat "$3.json" ;;
              "config get") [ "$3" = statuses ] && echo "To Do, In Progress, Done" || echo "" ;;
              *) exit 9 ;;
            esac
            """.Replace("\r\n", "\n"));
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(Path.Combine(f.Workspace, "bin", "backlog"), (UnixFileMode)0b111_101_101);
        return f;
    }

    static RunResult Index(FactoryRun f, params string[] args) =>
        f.RunWith(f.Workspace, null, [("PATH", ToolFreePath.After(Path.Combine(f.Workspace, "bin")))], ["index", .. args]);

    [Fact]
    public void Lists_candidates_and_exits_zero_while_check_stays_quiet()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        Assert.Equal(0, Index(f).ExitCode); // writes the index

        var r = Index(f, "--review");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("Review: 1 candidate(s) to check by hand (they never fail index)\n  ?     decision-with-no-change: decision-1\n", r.Stdout);
        Assert.Contains("          factory links decision-1\n", r.Stdout);
        Assert.DoesNotContain("decision-2", r.Stdout);

        var check = Index(f, "--check");
        Assert.Equal(0, check.ExitCode);
        Assert.DoesNotContain("Review", check.Stdout);
        Assert.DoesNotContain("decision-with-no-change", check.Stdout);
    }

    [Fact]
    public void A_doc_cited_only_in_sources_is_not_uncited_and_needs_no_reverse_link()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        f.Write("knowledge/research/a.md", FactoryRun.Doc("type: research", "title: A", "description: x.", "status: stable", "stale_after: 2099-01-01",
            "sources:", "  - title: B", "    resource: b.md", "  - title: The task", "    resource: ../../backlog/tasks/t-1%20-%20x.md",
            "  - title: A page", "    resource: https://example.com/c.md"));
        foreach (var name in new[] { "b", "c" })
            f.Write($"knowledge/research/{name}.md", FactoryRun.Doc("type: research", "title: N", "description: x.", "status: stable", "stale_after: 2099-01-01"));

        var r = Index(f, "--review");
        Assert.Equal(0, r.ExitCode);
        Assert.DoesNotContain("uncited-doc: knowledge/research/b.md", r.Stdout);
        Assert.Contains("uncited-doc: knowledge/research/c.md", r.Stdout); // only a URL ends in its name

        var check = Index(f, "--check");
        Assert.Equal(0, check.ExitCode);
        Assert.DoesNotContain("warn", check.Stdout);
        Assert.DoesNotContain("T-1", check.Stdout);
    }

    [Fact]
    public void Prints_json_with_kind_items_reason_and_look()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        var r = Index(f, "--review", "--json");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("knowledge/index.md", r.Stderr); // the usual lines go to stderr
        using var doc = JsonDocument.Parse(r.Stdout);
        Assert.Equal("link-review", doc.RootElement.GetProperty("kind").GetString());
        var c = Assert.Single(doc.RootElement.GetProperty("candidates").EnumerateArray().ToList());
        Assert.Equal("decision-with-no-change", c.GetProperty("kind").GetString());
        Assert.Equal(["decision-1"], c.GetProperty("items").EnumerateArray().Select(x => x.GetString()));
        Assert.Contains("no change: <why>", c.GetProperty("reason").GetString());
        Assert.Equal(["factory links decision-1"], c.GetProperty("look").EnumerateArray().Select(x => x.GetString()));
    }

    [Theory]
    [InlineData(new[] { "--json" }, "index: --json needs --review")]
    [InlineData(new[] { "--check", "--review" }, "index: --check lists no candidates; use --review or --check, not both")]
    public void Usage_errors(string[] args, string message)
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        var r = Index(f, args);
        Assert.Equal(1, r.ExitCode);
        Assert.Equal($"factory: {message}\n", r.Stderr);
    }
}

public class LinkReviewDecisionTaskTests
{
    static WorkTask T(string id, string status, params string[] labels) => new(id, id, status, labels, null, [], []);

    [Fact]
    public void Lists_a_done_decision_task_no_decision_names()
    {
        var related = new Dictionary<string, IReadOnlyList<RelatedEntry>>(StringComparer.OrdinalIgnoreCase)
        {
            ["decision-1"] = [new("task-11"), new("change:x")],
        };
        var found = DecisionTasksWithNoDecision(
            [T("TASK-10", "Done", "decision"), T("TASK-11", "Done", "decision"), T("TASK-12", "To Do", "decision"), T("TASK-13", "Done", "build")],
            "Done", related).ToList();
        var c = Assert.Single(found);
        Assert.Equal("decision-task-with-no-decision", c.Kind);
        Assert.Equal(["TASK-10"], c.Items);
    }

    [Fact]
    public void Lists_an_older_proposal_with_no_line()
    {
        var found = ProposalsWithNoLine(
            [new("old-one", null, null), new("new-one", null, []), new("add-imu", "pilot", null)],
            [new("old-one", "complete", true, null, "2026-12-01-old-one"), new("new-one", "in-progress", false, null), new("add-imu", "in-progress", false, "pilot")]).ToList();
        Assert.Equal(2, found.Count);
        Assert.Equal(["--repo pilot change:add-imu"], found[0].Items);
        Assert.Equal("targets/pilot/openspec/changes/add-imu/proposal.md", found[0].Where);
        Assert.Equal(["change:old-one"], found[1].Items);
        Assert.StartsWith("archived, and its proposal has no Decisions: line", found[1].Reason);
        Assert.Equal("openspec/changes/archive/2026-12-01-old-one/proposal.md", found[1].Where);
    }
}

public class LinkReviewGuessTests
{
    [Fact]
    public void Lists_a_guess_that_outlived_its_task_reading_the_whole_callout()
    {
        var found = SettledGuesses([
            ("docs/distribution.md", "# D\n\n> [!question] Guess\n> The stores folder may move;\n> TASK-10 decides it.\n\nTASK-11 is not in a callout.\n"),
            ("knowledge/a.md", "> [!question] Guess\n> Open until TASK-12.\n> [!question] Guess\n> And TASK-10 again.\n"),
            ("notes.md", "> [!note]\n> TASK-10\n"),
        ], ["TASK-10", "TASK-11"]).ToList();
        Assert.Equal(["docs/distribution.md:3", "knowledge/a.md:3"], found.Select(c => c.Where));
        Assert.Equal(["TASK-10"], found[0].Items);
        Assert.Equal("settled-guess", found[0].Kind);
        Assert.Equal(["factory links TASK-10"], found[0].Look);
    }
}

public class LinkReviewDocTests
{
    static WorkDoc D(string id, string type = "research", string change = "", params string[] tasks) => new(id, type, id, "draft", tasks, change, []);

    [Fact]
    public void Lists_a_doc_cited_nowhere()
    {
        var found = UncitedDocs(
            [D("research/old-note"), D("research/by-task"), D("research/by-link"), D("research/by-self"), D("ideas/promoted", "idea", "add-imu"),
             D("ideas/tasked", "idea", "", "T-1"), D("repos/pilot", "repo"), D("research/by-proposal")],
            [
                ("backlog/tasks/t-1.md", "references:\n  - knowledge/research/by-task.md\n"),
                ("knowledge/ideas/x.md", "See [the note](../research/by-link.md#findings)."),
                ("knowledge/research/by-self.md", "This note is knowledge/research/by-self.md."),
                ("openspec/changes/add-imu/proposal.md", "Research: knowledge/research/by-proposal."),
            ]).ToList();
        Assert.Equal(["knowledge/research/by-self.md", "knowledge/research/old-note.md"], found.SelectMany(c => c.Items));
        Assert.Equal("uncited-doc", found[0].Kind);
        Assert.Equal(["factory links knowledge/research/by-self.md"], found[0].Look);

        // A doc named only in another doc's sources is cited.
        Assert.Empty(UncitedDocs([D("research/old-note")], [], [new(ItemKind.Doc, "research/old-note", "x", "draft")]));
    }
}

public class LinkReviewPairTests
{
    static readonly (string, string)[] Decisions =
    [
        ("decision-1", "Referenced stores are git URLs\nA referenced store is cloned by doctor into the shared stores folder; the registry holds the clone."),
        ("decision-2", "Proposals use OpenSpec sections\nWhy, What Changes, Capabilities and Impact headings in every proposal."),
        ("decision-3", "Tasks live on the board\nThe board keeps every task and its status."),
    ];
    static readonly (string, string)[] Changes =
    [
        ("change:store-clones", "store clones\nDoctor clones a referenced store into the stores folder and registers the clone in the registry."),
        ("change:imu", "imu\nRead the accelerometer over the board's serial bus."),
    ];

    [Fact]
    public void Lists_a_pair_on_the_same_topic_with_no_link()
    {
        var found = RelatedPairs(Decisions, Changes, (_, _) => false).ToList();
        var top = found[0];
        Assert.Equal("possibly-related", top.Kind);
        Assert.Equal(["decision-1", "change:store-clones"], top.Items);
        Assert.Matches(@"^score 0\.\d\d, sharing .*clone", top.Reason);
        Assert.DoesNotContain(found, c => c.Items.SequenceEqual(["decision-2", "change:imu"]));
    }

    [Fact]
    public void A_linked_pair_is_not_listed()
    {
        var found = RelatedPairs(Decisions, Changes, (d, c) => d == "decision-1" && c == "change:store-clones").ToList();
        Assert.DoesNotContain(found, c => c.Items[0] == "decision-1" && c.Items[1] == "change:store-clones");
    }
}

public class LinkReviewFastLaneTests
{
    static WorkTask T(string id, string status, params string[] labels) => new(id, id, status, labels, null, [], []);

    static readonly Dictionary<(string?, string), IReadOnlyList<string>> Owners = new()
    {
        [(null, "src/Doctor.cs")] = ["spec:doctor"],
        [("pilot", "imu/driver.c")] = ["--repo pilot spec:imu"],
    };

    [Fact]
    public void Lists_a_fast_lane_task_whose_commit_edits_a_capabilitys_code()
    {
        var found = FastLaneCode(
            [T("TASK-50", "Done", "build"), T("TASK-51", "Done", "build", "add-imu"), T("TASK-52", "To Do"), T("TASK-53", "Done"), T("TASK-54", "Done")],
            "Done", ["add-imu"],
            [
                new("a1", "TASK-50: doctor fixes the PATH check", ["src/Doctor.cs", "README.md"]),
                new("b2", "TASK-51: built in its change", ["src/Doctor.cs"]),
                new("c3", "TASK-52: not done", ["src/Doctor.cs"]),
                new("d4", "TASK-53: docs only", ["README.md"]),
                new("e5", "task-54 imu tweak", ["imu/driver.c"], "pilot"),
                new("f6", "TASK-54 same path, other repo", ["imu/driver.c"]),
            ],
            Owners).ToList();
        Assert.Equal(2, found.Count);
        Assert.Equal("fast-lane-code-change", found[0].Kind);
        Assert.Equal(["TASK-50", "spec:doctor"], found[0].Items);
        Assert.Contains("(a1) touch src/Doctor.cs, code of spec:doctor", found[0].Reason);
        Assert.Equal(["TASK-54", "--repo pilot spec:imu"], found[1].Items);
        Assert.Contains("pilot:imu/driver.c", found[1].Reason);
    }

    [Fact]
    public void Reads_elements_from_a_specs_purpose()
    {
        var refs = SpecElements("Check a machine.\n\nCode: `groma:doctorcommand`, groma:pilot/imu-driver, and groma:doctorcommand.", "pilot").ToList();
        Assert.Equal([("pilot", "doctorcommand"), ("pilot", "imu-driver")], refs);
        Assert.Equal([((string?)null, "indexcommand")], SpecElements("Code: groma:indexcommand.", null));
    }

    [Fact]
    public void Reads_an_elements_files_and_children()
    {
        Assert.Equal(["a/B.cs", "a/C.cs"], ElementFiles("---\ntype: C4 Component\ngroma:\n  id: b\n  code:\n    - scanner: csharp\n      file: a/B.cs\n    - scanner: csharp\n      file: a/C.cs\n---\nfile: not/this.cs\n"));
        Assert.Equal(["b", "c"], ElementChildren("Element\n-------\nf  container  f\n\nChildren\n--------\nb  component  B  a/B.cs\nc  component  C  a/C.cs\n\nIncoming relationships\n----------------------\nnone\n"));
        Assert.Empty(ElementChildren("Children\n--------\nnone\n\n"));
    }

    [Fact]
    public void Reads_the_commits_of_a_fixture_git_repo()
    {
        var dir = Directory.CreateTempSubdirectory("factory-fastlane-").FullName;
        try
        {
            void Git(params string[] args)
            {
                var (code, text) = Factory.Cli.Machine.Run("git", dir, ["-c", "user.name=t", "-c", "user.email=t@example.com", .. args]);
                Assert.True(code == 0, text);
            }
            Git("init", "-q");
            Directory.CreateDirectory(Path.Combine(dir, "src"));
            File.WriteAllText(Path.Combine(dir, "src", "Doctor.cs"), "class Doctor {}\n");
            File.WriteAllText(Path.Combine(dir, "README.md"), "# r\n");
            Git("add", ".");
            Git("commit", "-q", "-m", "TASK-49: start");
            File.WriteAllText(Path.Combine(dir, "src", "Doctor.cs"), "class Doctor { int x; }\n");
            Git("commit", "-q", "-am", "TASK-50: doctor checks more\n\nA body line.");

            var (_, log) = Factory.Cli.Machine.Run("git", dir, "log", "--no-merges", "--relative", LogFormat, "--name-only");
            var commits = ParseLog(log).ToList();
            Assert.Equal(2, commits.Count);
            Assert.StartsWith("TASK-50: doctor checks more", commits[0].Message);
            Assert.Equal(["src/Doctor.cs"], commits[0].Files);
            Assert.Equal(["README.md", "src/Doctor.cs"], commits[1].Files.Order());

            var found = FastLaneCode([T("TASK-49", "Done", "add-doctor"), T("TASK-50", "Done", "build")], "Done", ["add-doctor"], commits, Owners).ToList();
            var c = Assert.Single(found);
            Assert.Equal(["TASK-50", "spec:doctor"], c.Items);
            Assert.Equal(["factory links TASK-50", "factory links spec:doctor"], c.Look);

            // A commit before the spec was added had no requirement to change.
            Assert.True(commits[0].Time > 0);
            Assert.Empty(FastLaneCode([T("TASK-50", "Done")], "Done", [], commits, Owners, new Dictionary<string, long> { ["spec:doctor"] = commits[0].Time }));
            Assert.Single(FastLaneCode([T("TASK-50", "Done")], "Done", [], commits, Owners, new Dictionary<string, long> { ["spec:doctor"] = commits[0].Time - 1 }));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }
}
