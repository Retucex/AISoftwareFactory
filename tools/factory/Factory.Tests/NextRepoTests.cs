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
            """.ReplaceLineEndings("\n") + repo + "\n1 task ready in other repos. To list the whole workspace: factory next --all\n", r.Stdout);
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

    /// <summary>A repo at full with a board of its own and a recorded checkout, whose origin is <paramref name="id"/>'s.</summary>
    string FullRepo(string id, params (string Id, string Status, string Labels)[] tasks)
    {
        var url = $"https://example.com/acme/{id}.git";
        var top = Path.Combine(run.Root, id);
        Directory.CreateDirectory(top);
        Git(top, "init", "-q");
        Git(top, "remote", "add", "origin", url);
        RepoDoc(id, "full", url);
        File.AppendAllText(Path.Combine(run.Home, ".config", "factory", "checkouts"), $"{run.Workspace}\t{id}\t{top}\n");
        Board(top, tasks);
        return top;
    }

    static string Elsewhere(int count, string label = "") =>
        $"\n{count} task{(count == 1 ? "" : "s")} {(label.Length > 0 ? $"labelled {label} " : "")}ready in other repos. To list the whole workspace: factory next --all{(label.Length > 0 ? $" --label {label}" : "")}\n";

    [Theory]
    [InlineData("full")]
    [InlineData("specs")]
    [InlineData("none")]
    public void Ends_with_the_number_of_tasks_ready_in_other_repos(string footprint)
    {
        ListWorkspaces(run.Workspace);
        RepoDoc("teensypilot", footprint);
        RepoDoc("app", "none", "https://example.com/acme/app.git");
        // Not counted: the workspace's own, this repo's, what is blocked, in progress or done.
        Board(run.Workspace, ("W-1", "To Do", "[tools]"), ("W-2", "To Do", "[teensypilot]"), ("W-3", "To Do", "[app, cli]"), ("W-4", "Done", "[app]"));
        Board(repo, ("TASK-1", "To Do", "[]"));
        FullRepo("api", ("A-1", "To Do", "[cli]"), ("A-2", "To Do", "[]"), ("A-3", "In Progress", "[]"), ("A-4", "Done", "[]"), ("A-5", "To Do", "[]"));
        var blocked = Path.Combine(run.Root, "api", "backlog", "tasks", "a-5 - x.md");
        File.WriteAllText(blocked, File.ReadAllText(blocked).Replace("dependencies: []", "dependencies: [A-3]"));

        var r = run.RunIn(repo, "next");

        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.EndsWith(Elsewhere(3), r.Stdout);
        Assert.Contains("Ready to start in teensypilot, by priority (1)\n", r.Stdout);
        Assert.DoesNotContain("A-1", r.Stdout);
        Assert.DoesNotContain("W-3", r.Stdout);
        Assert.EndsWith(Elsewhere(2, "cli"), run.RunIn(repo, "next", "--label", "cli").Stdout);
        Assert.DoesNotContain("other repos", run.RunIn(repo, "next", "--label", "nothing").Stdout);
        Assert.DoesNotContain("other repos", run.Run("next").Stdout);
    }

    [Theory]
    [InlineData("full")]
    [InlineData("none")]
    public void All_lists_what_next_lists_in_the_workspace(string footprint)
    {
        Setup(footprint);
        Board(repo, ("TASK-1", "To Do", "[]"));
        File.WriteAllText(Path.Combine(run.Home, ".config", "factory", "checkouts"), $"{run.Workspace}\tteensypilot\t{repo}\n");
        FullRepo("api", ("A-1", "To Do", "[]"));

        var r = run.RunIn(repo, "next", "--all");

        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        // The commands it prints work in the workspace, so it says where that is.
        Assert.Equal($"The whole workspace: {run.Workspace}. Run the commands below there, unless another folder is given.\n\n{run.Run("next").Stdout}", r.Stdout);
        Assert.Contains("A-1 (api)", r.Stdout);
        Assert.Contains("W-1 ", r.Stdout);
        Assert.Equal(run.Run("next").Stdout, run.Run("next", "--all").Stdout);
    }

    [Theory]
    [InlineData("full")]
    [InlineData("specs")]
    [InlineData("none")]
    public void Ready_global_tasks_are_counted_beside_those_of_other_repos(string footprint)
    {
        const string all = " To list the whole workspace: factory next --all";
        ListWorkspaces(run.Workspace);
        RepoDoc("teensypilot", footprint);
        RepoDoc("app", "none", "https://example.com/acme/app.git");
        Board(repo, ("TASK-1", "To Do", "[]"));
        // Not counted as global: one in progress, one with no label, and one that is this repo's all the same.
        Board(run.Workspace, ("W-1", "To Do", "[Global, cli]"), ("W-2", "In Progress", "[global]"), ("W-3", "To Do", "[tools]"),
            ("W-4", "To Do", "[global, teensypilot]"));

        var r = run.RunIn(repo, "next");
        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.EndsWith($"\n1 global task ready.{all}\n", r.Stdout);
        Assert.DoesNotContain("W-1", r.Stdout);
        Assert.EndsWith($"\n1 global task labelled cli ready.{all} --label cli\n", run.RunIn(repo, "next", "--label", "cli").Stdout);

        // A task with another repo's name is that repo's, also when it says global.
        Board(run.Workspace, ("W-5", "To Do", "[global]"), ("W-6", "To Do", "[app, cli]"), ("W-7", "To Do", "[app, global]"));
        Assert.EndsWith($"\n2 tasks ready in other repos, and 2 global tasks.{all}\n", run.RunIn(repo, "next").Stdout);
        Assert.EndsWith($"\n1 task labelled cli ready in other repos, and 1 global task.{all} --label cli\n", run.RunIn(repo, "next", "--label", "cli").Stdout);
        Assert.DoesNotContain("To list the whole workspace", run.Run("next").Stdout);
    }

    [Theory]
    [InlineData("full")]
    [InlineData("specs")]
    [InlineData("none")]
    public void Global_tasks_are_counted_when_the_workspace_has_no_other_repo(string footprint)
    {
        ListWorkspaces(run.Workspace);
        RepoDoc("teensypilot", footprint);
        if (footprint == "full") Board(repo, ("TASK-1", "To Do", "[]"));
        Board(run.Workspace, ("W-1", "To Do", "[global]"));

        Assert.EndsWith("\n1 global task ready. To list the whole workspace: factory next --all\n", run.RunIn(repo, "next").Stdout);
    }

    [Fact]
    public void Nothing_ready_in_other_repos_leaves_the_line_out()
    {
        ListWorkspaces(run.Workspace);
        RepoDoc("teensypilot", "full");
        Board(run.Workspace, ("W-1", "To Do", "[tools]"), ("W-2", "To Do", "[teensypilot]"));
        Board(repo, ("TASK-1", "To Do", "[]"));
        FullRepo("api", ("A-1", "In Progress", "[]"));

        var r = run.RunIn(repo, "next");

        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.DoesNotContain("other repos", r.Stdout);
        Assert.EndsWith($"  teensypilot: {repo}\n", r.Stdout);
    }

    [Fact]
    public void Boards_that_cannot_be_read_do_not_stop_next_in_a_repo()
    {
        ListWorkspaces(run.Workspace); // the workspace has no board
        RepoDoc("teensypilot", "full");
        RepoDoc("gone", "full", "https://example.com/acme/gone.git"); // no checkout recorded
        Board(repo, ("TASK-1", "To Do", "[]"));
        FullRepo("api", ("A-1", "To Do", "[]"));
        var twice = Path.Combine(FullRepo("web", ("B-1", "To Do", "[]")), "backlog", "tasks");
        File.Copy(Path.Combine(twice, "b-1 - x.md"), Path.Combine(twice, "b-1 - y.md")); // two tasks with one ID
        Directory.Delete(Path.Combine(FullRepo("shop"), "backlog"), recursive: true);

        var r = run.RunIn(repo, "next");

        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.Contains("  TASK-1 ", r.Stdout);
        Assert.EndsWith(Elsewhere(1), r.Stdout);
    }

    [Fact]
    public void A_workspace_registered_as_a_repo_at_full_counts_its_board_once()
    {
        const string url = "https://example.com/acme/ws.git";
        ListWorkspaces(run.Workspace);
        Git(run.Workspace, "remote", "add", "origin", url);
        RepoDoc("ws", "full", url);
        RepoDoc("teensypilot", "none");
        File.WriteAllText(Path.Combine(run.Home, ".config", "factory", "checkouts"), $"{run.Workspace}\tws\t{run.Workspace}\n");
        Board(run.Workspace, ("W-1", "To Do", "[]"), ("W-2", "To Do", "[ws]"), ("W-3", "To Do", "[teensypilot]"));

        Assert.EndsWith(Elsewhere(2), run.RunIn(repo, "next").Stdout);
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
