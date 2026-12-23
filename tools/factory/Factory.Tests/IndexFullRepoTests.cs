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
}
