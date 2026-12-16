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
        f.RunWith(f.Workspace, null, [("PATH", Path.Combine(f.Workspace, "bin") + ":/usr/bin:/bin")], ["index", .. args]);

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
