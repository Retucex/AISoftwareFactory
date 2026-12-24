namespace Factory.Tests;

// End to end: factory index on a workspace whose repo is at footprint full, so
// its board and changes are in its own checkout (change index-full-repos).
public sealed class IndexFullRepoTests : RepoTestBase
{
    (string, string)[] Env => [("PATH", ToolFreePath.After(bin))];

    void Setup(string tasks, bool recorded = true, string ideaChange = "clamp-pulses")
    {
        // Each stand-in answers from a file in the folder it runs in, as the real ones read their own board or store.
        Stub(Path.Combine(bin, "backlog"), """
            case "$1 $2" in
              "task list") cat backlog/tasks.json ;;
              "decision list") echo '{"decisions":[]}' ;;
              "config get") [ "$3" = statuses ] && echo "To Do, In Progress, Done" || echo "" ;;
              *) exit 9 ;;
            esac
            """);
        Stub(Path.Combine(bin, "openspec"), """
            case "$1" in
              list) [ "$2" = --specs ] && echo '{"specs":[]}' || cat openspec/changes.json ;;
              validate) echo '{"items":[]}' ;;
              *) exit 9 ;;
            esac
            """);
        ListWorkspaces(run.Workspace);
        File.WriteAllText(Path.Combine(run.Workspace, "knowledge", "repos", "teensypilot.md"),
            FactoryRun.Doc("type: repo", "title: TeensyPilot", "description: A repo.", "status: active", "resource: https://example.com/acme/TeensyPilot.git", "footprint: full"));
        Directory.CreateDirectory(Path.Combine(run.Workspace, "knowledge", "ideas"));
        File.WriteAllText(Path.Combine(run.Workspace, "knowledge", "ideas", "clamp.md"),
            FactoryRun.Doc("type: idea", "title: Clamp", "description: An idea.", "status: promoted", $"change: {ideaChange}", "repos: [teensypilot]"));
        Board(run.Workspace, """{"tasks":[]}""");
        Board(repo, tasks);
        Directory.CreateDirectory(Path.Combine(repo, "openspec"));
        File.WriteAllText(Path.Combine(repo, "openspec", "changes.json"),
            """{"changes":[{"name":"2026-12-17-clamp-pulses","archived":true},{"name":"add-imu","archived":false}]}""");
        if (!recorded) return;
        File.WriteAllText(Path.Combine(run.Home, ".config", "factory", "checkouts"), $"{run.Workspace}\tteensypilot\t{repo}\n");
    }

    static void Board(string root, string tasks)
    {
        Directory.CreateDirectory(Path.Combine(root, "backlog", "tasks"));
        File.WriteAllText(Path.Combine(root, "backlog", "config.yml"), "statuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        File.WriteAllText(Path.Combine(root, "backlog", "tasks.json"), tasks);
    }

    RunResult Index(string cwd, params string[] args) => FactoryIn(cwd, Env, null, ["index", .. args]);

    const string Good = """{"tasks":[{"id":"TASK-1","status":"Done","labels":["clamp-pulses","teensypilot"]}]}""";
    const string Broken = """{"tasks":[{"id":"TASK-1","status":"To Do","labels":["add-imv"],"acceptanceCriteriaCount":0}]}""";

    [Fact]
    public void Good_links_in_the_repo_pass_check_from_the_workspace_and_from_the_repo()
    {
        if (Skip) return;
        Setup(Good);
        Assert.Equal(0, Index(run.Workspace).ExitCode); // writes the index

        foreach (var cwd in new[] { run.Workspace, repo })
        {
            var r = Index(cwd, "--check");
            Assert.Equal(0, r.ExitCode);
            Assert.Contains("  ok    links: teensypilot: 1 task(s) and 2 change(s) agree\n", r.Stdout);
            Assert.Contains("  ok    openspec: teensypilot: 1 store(s) validate\n", r.Stdout);
            Assert.DoesNotContain("clamp.md", r.Stdout);
        }
    }

    [Fact]
    public void A_broken_link_in_the_repo_is_reported_and_fails_check()
    {
        if (Skip) return;
        Setup(Broken);
        Index(run.Workspace);

        var r = Index(run.Workspace, "--check");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("  FAIL  links: teensypilot: label add-imv on TASK-1 names no OpenSpec change, repo or configured label (did you mean add-imu?)\n", r.Stdout);
        Assert.Contains("  warn  tasks: teensypilot: TASK-1 has no acceptance criteria", r.Stdout);
        // Its board is the repo's own, so a task with no repo label is not unassigned.
        Assert.DoesNotContain("names no repo", r.Stdout);
    }

    [Fact]
    public void A_missing_checkout_is_named_as_skipped_and_passes_check()
    {
        if (Skip) return;
        Setup(Broken, recorded: false, ideaChange: "clamp-pulse");
        Index(run.Workspace);

        var r = Index(run.Workspace, "--check");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  warn  links: teensypilot: skipped, this machine has no checkout of it recorded; run: factory map <path to its checkout>\n", r.Stdout);
        Assert.DoesNotContain("add-imv", r.Stdout);
        Assert.DoesNotContain("clamp.md", r.Stdout);

        // Run from the checkout, it needs no record.
        Assert.Contains("add-imv", Index(repo).Stdout);
    }

    [Fact]
    public void An_idea_naming_no_change_is_reported()
    {
        if (Skip) return;
        Setup(Good, ideaChange: "clamp-pulse");
        Index(run.Workspace);

        var r = Index(run.Workspace, "--check");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("  FAIL  links: knowledge/ideas/clamp.md has change: clamp-pulse, which names no change, active or archived\n", r.Stdout);
    }

    [Fact]
    public void A_repo_nobody_registered_has_no_workspace_to_check()
    {
        if (Skip) return;
        var r = Index(repo);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("index: no factory.yml here or above", r.Stderr);
    }

    /// <summary>The repo at <paramref name="footprint"/> with its board in targets/, beside the workspace's.</summary>
    string Target(string footprint, string tasks, string workspaceTasks = """{"tasks":[]}""")
    {
        Setup(Good);
        Directory.Delete(Path.Combine(repo, "backlog"), true);
        Stub(Path.Combine(bin, "backlog"), """
            case "$1 $2" in
              "task list") cat backlog/tasks.json ;;
              "decision list") [ -e backlog/decisions.json ] && cat backlog/decisions.json || echo '{"decisions":[]}' ;;
              "config get") [ "$3" = statuses ] && echo "To Do, In Progress, Done" || echo "" ;;
              *) exit 9 ;;
            esac
            """);
        run.Write("knowledge/repos/teensypilot.md", FactoryRun.Doc("type: repo", "title: TeensyPilot", "description: A repo.", "status: active", "resource: https://example.com/acme/TeensyPilot.git", $"footprint: {footprint}"));
        var target = Path.Combine(run.Workspace, "targets", "teensypilot");
        Board(target, tasks);
        Board(run.Workspace, workspaceTasks);
        if (footprint == "none") Directory.Move(Path.Combine(repo, "openspec"), Path.Combine(target, "openspec"));
        return target;
    }

    [Fact]
    public void A_board_in_targets_is_checked_as_the_workspaces()
    {
        if (Skip) return;
        var target = Target("none", """{"tasks":[{"id":"TP-1","status":"To Do","labels":["add-imv"],"acceptanceCriteriaCount":0},{"id":"TP-2","status":"To Do","labels":["clamp-pulses"],"acceptanceCriteriaCount":1}]}""");
        File.WriteAllText(Path.Combine(target, "backlog", "tasks", "tp-2 - a.md"),
            "---\nid: TP-2\ntitle: a\nstatus: To Do\nlabels: []\ndocumentation:\n  - openspec/changes.json\n  - docs/old.md\n  - knowledge/ideas/clamp.md\n---\n");
        Index(run.Workspace);

        var r = Index(run.Workspace, "--check");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("  FAIL  links: label add-imv on TP-1 names no OpenSpec change, repo or configured label (did you mean add-imu?)\n", r.Stdout);
        Assert.Contains("  FAIL  links: change clamp-pulses is archived but TP-2 labelled with it is not Done\n", r.Stdout);
        Assert.Contains($"  warn  tasks: teensypilot: TP-1 has no acceptance criteria; add one with backlog task edit TP-1 --ac \"<criterion>\" (in {target})\n", r.Stdout);
        Assert.Contains("  warn  tasks: teensypilot: TP-2's documentation docs/old.md does not exist\n", r.Stdout);
        Assert.DoesNotContain("changes.json does not", r.Stdout);
        Assert.DoesNotContain("clamp.md does not", r.Stdout);
        Assert.DoesNotContain("names no repo", r.Stdout);
    }

    [Fact]
    public void At_specs_the_labels_of_a_board_in_targets_are_skipped_as_its_changes_are_in_the_repo()
    {
        if (Skip) return;
        Target("specs", """{"tasks":[{"id":"TP-1","status":"To Do","labels":["add-imu"],"acceptanceCriteriaCount":1}]}""");
        Index(run.Workspace);
        Assert.Equal(0, Index(run.Workspace, "--check").ExitCode);
    }

    [Fact]
    public void An_open_task_on_the_workspaces_board_of_a_repo_with_its_own_is_named()
    {
        if (Skip) return;
        var target = Target("none", """{"tasks":[]}""", """{"tasks":[{"id":"WS-1","status":"To Do","labels":["teensypilot"]},{"id":"WS-2","status":"Done","labels":["teensypilot"]},{"id":"WS-3","status":"To Do","labels":["global"]}]}""");
        Index(run.Workspace);

        var r = Index(run.Workspace, "--check");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"  warn  tasks: WS-1 is labelled teensypilot, which has its own board in {target}: ", r.Stdout);
        Assert.DoesNotContain("WS-2 is labelled", r.Stdout);
        Assert.DoesNotContain("WS-3 is", r.Stdout);
    }

    [Fact]
    public void The_same_decision_number_on_two_boards_is_two_decisions()
    {
        if (Skip) return;
        var target = Target("none", """{"tasks":[]}""");
        foreach (var (root, related) in new[] { (run.Workspace, "- no change: x"), (target, "- change:add-imu: builds it") })
        {
            File.WriteAllText(Path.Combine(root, "backlog", "decisions.json"), """{"decisions":[{"id":"decision-1","title":"Choice","status":"accepted"}]}""");
            Directory.CreateDirectory(Path.Combine(root, "backlog", "decisions"));
            File.WriteAllText(Path.Combine(root, "backlog", "decisions", "decision-1 - x.md"), $"---\nid: decision-1\ntitle: Choice\n---\n### Related\n\n{related}\n");
        }
        var proposal = Path.Combine(target, "openspec", "changes", "add-imu", "proposal.md");
        Directory.CreateDirectory(Path.GetDirectoryName(proposal)!);
        File.WriteAllText(proposal, "## What Changes\n\nDecisions: decision-1.\n");
        Index(run.Workspace);

        var r = Index(run.Workspace, "--check");
        Assert.Contains("2 decision(s) and their changes name each other\n", r.Stdout);
        Assert.Equal(0, r.ExitCode);

        File.WriteAllText(proposal, "## What Changes\n\nDecisions: none\n");
        Assert.Contains("  FAIL  links: teensypilot's decision-1's Related list names change:add-imu", Index(run.Workspace, "--check").Stdout);
    }
}
