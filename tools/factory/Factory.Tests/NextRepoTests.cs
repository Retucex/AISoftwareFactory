namespace Factory.Tests;

// End to end: factory next in a registered repo's checkout, in an unregistered
// one and outside any repo (change next-all-repos).
public sealed class NextRepoTests : RepoTestBase
{
    const string Url = "https://example.com/acme/TeensyPilot.git";

    static void Board(string root, params (string Id, string Status, string Labels)[] tasks)
    {
        Directory.CreateDirectory(Path.Combine(root, "backlog", "tasks"));
        File.WriteAllText(Path.Combine(root, "backlog", "config.yml"), "default_status: \"To Do\"\nstatuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        foreach (var (id, status, labels) in tasks)
            File.WriteAllText(Path.Combine(root, "backlog", "tasks", $"{id.ToLowerInvariant()} - x.md"),
                $"---\nid: {id}\ntitle: Task {id}\nstatus: {status}\nlabels: {labels}\ndependencies: []\n---\n");
    }

    static void Change(string root, string name) => Directory.CreateDirectory(Path.Combine(root, "openspec", "changes", name));

    void RepoDoc(string id, string footprint, string url = Url) =>
        File.WriteAllText(Path.Combine(run.Workspace, "knowledge", "repos", $"{id}.md"),
            FactoryRun.Doc("type: repo", $"title: {id}", "description: A repo.", "status: active", $"resource: {url}", $"footprint: {footprint}"));

    /// <summary>The workspace with work of its own, of TeensyPilot and of another repo, and one stale research note.</summary>
    void Setup(string footprint)
    {
        ListWorkspaces(run.Workspace, ws2);
        RepoDoc("teensypilot", footprint);
        RepoDoc("other", "none", "https://example.com/acme/other.git");
        Board(run.Workspace, ("W-1", "To Do", "[tools]"), ("W-2", "To Do", "[teensypilot]"), ("W-3", "To Do", "[other]"),
            ("W-4", "Done", "[teensypilot, sliced]"), ("W-5", "In Progress", "[teensypilot, imu]"));
        Change(run.Workspace, "ws-change");
        Change(Path.Combine(run.Workspace, "targets", "other"), "other-change");
        Directory.CreateDirectory(Path.Combine(run.Workspace, "knowledge", "research"));
        File.WriteAllText(Path.Combine(run.Workspace, "knowledge", "research", "old.md"),
            FactoryRun.Doc("type: research", "title: Old", "description: A note.", "status: stable", "stale_after: 2020-01-01"));
    }

    static string[] Ids(RunResult r) => r.Stdout.Split('\n').Where(l => l.StartsWith("  ", StringComparison.Ordinal) && !l.StartsWith("   ", StringComparison.Ordinal))
        .Select(l => l.Trim().Split(' ')[0]).ToArray();

    [Fact]
    public void In_a_repo_at_full_lists_its_own_board_and_changes()
    {
        Setup("full");
        Board(repo, ("TASK-1", "To Do", "[]"), ("TASK-2", "Done", "[clamp]"));
        Change(repo, "clamp");
        Change(repo, "search");
        var sub = Path.Combine(repo, "src");
        Directory.CreateDirectory(sub);

        var r = run.RunIn(sub, "next");

        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.Equal("""
            In progress in teensypilot: none

            Ready to start in teensypilot, by priority (1)
              TASK-1    Task TASK-1

            Changes ready to archive in teensypilot, all slices Done (1)
              clamp: factory tasks-md clamp, openspec archive clamp, then factory relink clamp

            Changes with no slices yet in teensypilot (1)
              search

            Details: backlog task view <id>. Start one: backlog task edit <id> -s "In Progress". Run them in the folder of the task's board:
              teensypilot: 
            """.ReplaceLineEndings("\n") + repo + "\n", r.Stdout);
        // Its name as the label means all of its own board, whatever labels its tasks carry.
        Assert.Equal(["TASK-1", "clamp:", "search", "teensypilot:"], Ids(run.RunIn(repo, "next", "--label", "TeensyPilot")));
        Assert.Equal(["clamp:"], Ids(run.RunIn(repo, "next", "--label", "clamp")));
    }

    [Fact]
    public void In_a_repo_at_specs_lists_the_workspaces_tasks_for_it_and_the_changes_in_its_checkout()
    {
        Setup("specs");
        Change(repo, "sliced");
        Change(repo, "imu");
        Change(repo, "search");

        var r = run.RunIn(repo, "next");

        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.Equal(["W-5", "W-2", "sliced:", "search"], Ids(r));
        Assert.Contains("  sliced: factory tasks-md sliced, openspec archive sliced, then factory relink sliced\n", r.Stdout);
        Assert.Contains($"\nDetails, in {run.Workspace}: backlog task view <id>.", r.Stdout);
        Assert.Equal(["W-5"], Ids(run.RunIn(repo, "next", "--label", "imu")));
    }

    [Fact]
    public void In_a_repo_at_none_lists_the_workspaces_tasks_for_it_and_the_changes_of_its_store_there()
    {
        Setup("none");
        var store = Path.Combine(run.Workspace, "targets", "teensypilot");
        Change(store, "sliced");
        Change(store, "search");

        var r = run.RunIn(repo, "next");

        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.Equal(["W-5", "W-2", "sliced:", "search"], Ids(r));
        Assert.Contains("openspec archive sliced --store teensypilot", r.Stdout);
        Assert.Contains($"\nDetails, in {run.Workspace}: backlog task view <id>.", r.Stdout);
    }

    [Fact]
    public void Reads_the_worktree_it_runs_in_not_the_recorded_checkout()
    {
        Setup("full");
        Board(repo, ("TASK-1", "To Do", "[]"));
        Git(repo, "add", ".");
        Commit(repo);
        File.WriteAllText(Path.Combine(run.Home, ".config", "factory", "checkouts"), $"{run.Workspace}\tteensypilot\t{repo}\n");
        var tree = Path.Combine(run.Root, "tree");
        Git(repo, "worktree", "add", "-q", tree);
        Board(tree, ("TASK-1", "In Progress", "[]"));

        Assert.Contains("In progress in teensypilot (1)", run.RunIn(tree, "next").Stdout);
        Assert.Contains("In progress in teensypilot: none", run.RunIn(repo, "next").Stdout);
    }

    [Theory]
    [InlineData("full")]
    [InlineData("specs")]
    [InlineData("none")]
    public void Research_warnings_show_for_the_workspace_only(string footprint)
    {
        Setup(footprint);
        Board(repo, ("TASK-1", "To Do", "[]"));

        Assert.DoesNotContain("Research notes", run.RunIn(repo, "next").Stdout);
        Assert.Contains("Research notes: 1 status warning(s); factory index lists them.\n", run.Run("next").Stdout);
    }

    [Fact]
    public void The_workspace_option_in_a_repo_gives_the_whole_workspace_as_before()
    {
        Setup("none");
        Board(repo, ("TASK-1", "To Do", "[]"));

        var r = run.RunIn(repo, "next", "--workspace", run.Workspace);

        Assert.Equal(run.Run("next").Stdout, r.Stdout);
        Assert.Equal("""
            In progress (1): resume one of these first
              W-5       Task W-5  [teensypilot, imu]

            Ready to start, by priority (3)
              W-1       Task W-1  [tools]
              W-2       Task W-2  [teensypilot]
              W-3       Task W-3  [other]

            Changes with no slices yet (2)
              ws-change
              other-change  [other]

            Research notes: 1 status warning(s); factory index lists them.

            Details: backlog task view <id>. Start one: backlog task edit <id> -s "In Progress".

            """.ReplaceLineEndings("\n"), r.Stdout);
    }

    [Fact]
    public void Outside_any_repo_shows_the_default_workspace_and_names_it()
    {
        Setup("none");
        Board(ws2, ("X-1", "To Do", "[]"));

        var r = run.RunIn(run.Home, "next");

        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.StartsWith($"Not in a repo, so this is the default workspace: {run.Workspace}. Run the commands below there.\n\n", r.Stdout);
        Assert.EndsWith(run.Run("next").Stdout, r.Stdout);
    }

    [Fact]
    public void With_no_workspace_listed_names_factory_init()
    {
        var r = run.RunIn(run.Home, "next");
        Assert.NotEqual(0, r.ExitCode);
        Assert.Equal("factory: next: no workspace is listed on this machine; make one with: factory init <folder>\n", r.Stderr);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void In_an_unregistered_repo_names_factory_register_and_lists_nothing(bool origin)
    {
        Setup("none");
        File.Delete(Path.Combine(run.Workspace, "knowledge", "repos", "teensypilot.md"));
        if (!origin) Git(repo, "remote", "remove", "origin");

        var r = run.RunIn(repo, "next");

        Assert.NotEqual(0, r.ExitCode);
        Assert.Equal("", r.Stdout);
        Assert.Equal($"factory: next: no workspace on this machine registers {repo}; add it with: factory register {repo}\n", r.Stderr);
    }
}
