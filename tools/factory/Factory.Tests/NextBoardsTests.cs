namespace Factory.Tests;

// End to end: factory next in a workspace with a repo at footprint full, whose
// board is in its own checkout (change next-all-repos).
public sealed class NextBoardsTests : RepoTestBase
{
    readonly string shop;

    public NextBoardsTests()
    {
        shop = Path.Combine(run.Root, "shop");
        Directory.CreateDirectory(shop);
        Git(shop, "init", "-q");
        Git(shop, "remote", "add", "origin", "git@example.com:acme/shop.git");
        ListWorkspaces(run.Workspace);
        RepoDoc("shop", "https://example.com/acme/shop.git");
        Record(("shop", shop));
    }

    void RepoDoc(string id, string url) => run.Write($"knowledge/repos/{id}.md",
        FactoryRun.Doc("type: repo", $"title: {id}", "description: A repo.", "status: active", $"resource: {url}", "footprint: full"));

    void Record(params (string Id, string Path)[] checkouts) =>
        File.WriteAllLines(Path.Combine(run.Home, ".config", "factory", "checkouts"), checkouts.Select(c => $"{run.Workspace}\t{c.Id}\t{c.Path}"));

    static void Board(string root, params (string Id, string Status, string Priority, string Extra)[] tasks)
    {
        Directory.CreateDirectory(Path.Combine(root, "backlog", "tasks"));
        File.WriteAllText(Path.Combine(root, "backlog", "config.yml"), "default_status: \"To Do\"\nstatuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        foreach (var (id, status, priority, extra) in tasks)
            File.WriteAllText(Path.Combine(root, "backlog", "tasks", $"{id.ToLowerInvariant()} - x.md"),
                $"---\nid: {id}\ntitle: Task {id}\nstatus: {status}\npriority: {priority}\n{extra}\n---\n");
    }

    static string[] Tasks(RunResult r) => r.Stdout.Split('\n').Where(l => l.Contains(" Task ")).Select(l => l[..l.IndexOf(" Task ", StringComparison.Ordinal)].Trim()).ToArray();

    [Fact]
    public void Two_boards_make_one_list_and_each_folder_is_given()
    {
        Board(run.Workspace, ("W-1", "To Do", "medium", ""));
        Board(shop, ("PF-3", "To Do", "high", ""), ("PF-4", "In Progress", "low", ""));

        var r = run.Run("next");

        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.Equal($"""
            In progress (1): resume one of these first
              PF-4 (shop) Task PF-4  [low]

            Ready to start, by priority (2)
              PF-3 (shop) Task PF-3  [high]
              W-1       Task W-1  [medium]

            Details: backlog task view <id>. Start one: backlog task edit <id> -s "In Progress". Run them in the folder of the task's board:
              workspace: {run.Workspace}
              shop: {shop}

            """.ReplaceLineEndings("\n"), r.Stdout);
        // Only the boards with a task listed.
        var one = run.Run("next", "--label", "shop").Stdout;
        Assert.EndsWith($"board:\n  shop: {shop}\n", one);
        // From outside any repo, the tasks' commands do not all belong in the default workspace.
        Assert.StartsWith($"Not in a repo, so this is the default workspace: {run.Workspace}. Run the commands below there, but those for a task in its board's folder, given at the end.\n",
            run.RunIn(run.Home, "next").Stdout);
    }

    [Fact]
    public void A_dependency_is_looked_up_on_the_tasks_own_board()
    {
        Board(run.Workspace, ("TASK-1", "Done", "high", ""), ("TASK-2", "To Do", "low", "dependencies: [TASK-1]"));
        Board(shop, ("TASK-1", "To Do", "low", ""), ("TASK-2", "To Do", "high", "dependencies: [TASK-1]"));

        Assert.Equal(["TASK-1 (shop)", "TASK-2"], Tasks(run.Run("next")));
    }

    [Fact]
    public void The_repos_name_as_label_selects_its_whole_board_and_the_workspaces_tasks_with_it()
    {
        Board(run.Workspace, ("W-1", "To Do", "high", "labels: [shop]"), ("W-2", "To Do", "high", "labels: [cli]"));
        Board(shop, ("PF-1", "To Do", "low", ""), ("PF-2", "To Do", "low", "labels: [cli]"));

        Assert.Equal(["W-1", "PF-1 (shop)", "PF-2 (shop)"], Tasks(run.Run("next", "--label", "shop")));
        Assert.Equal(["W-2", "PF-2 (shop)"], Tasks(run.Run("next", "--label", "cli")));
    }

    [Fact]
    public void One_limit_over_the_boards_with_a_count_for_each()
    {
        Board(run.Workspace, [.. Enumerable.Range(1, 5).Select(i => ($"W-{i}", "To Do", "high", ""))]);
        Board(shop, ("PF-1", "To Do", "low", ""), ("PF-2", "To Do", "low", ""));

        var r = run.Run("next", "--limit", "5");

        Assert.Equal(["W-1", "W-2", "W-3", "W-4", "W-5"], Tasks(r));
        Assert.Contains("by priority (7, first 5)\n", r.Stdout);
        Assert.Contains("\n  Ready by repo: workspace 5, shop 2\n", r.Stdout);
        Assert.DoesNotContain("Ready by repo", run.Run("next", "--limit", "7").Stdout);
        Assert.Equal(6, Tasks(run.Run("next", "--limit", "6")).Length);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_workspace_registered_as_a_repo_is_covered_once(bool recorded)
    {
        Git(run.Workspace, "remote", "add", "origin", "https://example.com/acme/ws.git");
        RepoDoc("ws", "https://example.com/acme/ws.git");
        if (recorded) Record(("shop", shop), ("ws", run.Workspace));
        Board(run.Workspace, ("W-1", "To Do", "high", ""));
        Board(shop);

        var r = run.Run("next");

        Assert.Equal(["W-1"], Tasks(r));
        Assert.DoesNotContain("Skipped", r.Stdout);
    }

    [Fact]
    public void A_repo_with_no_checkout_recorded_is_named_and_the_rest_listed()
    {
        Record();
        Board(run.Workspace, ("W-1", "To Do", "high", ""));

        var r = run.Run("next");

        Assert.Equal(0, r.ExitCode);
        Assert.Equal(["W-1"], Tasks(r));
        Assert.Contains("\nSkipped shop: this machine has no checkout of it recorded; run: factory map <path to its checkout>\n", r.Stdout);
    }

    [Theory]
    [InlineData(true)] // no board at all
    [InlineData(false)] // two tasks with one ID
    public void A_board_that_cannot_be_read_is_named_and_the_rest_listed(bool missing)
    {
        Board(run.Workspace, ("W-1", "To Do", "high", ""));
        if (!missing)
        {
            Board(shop, ("PF-1", "To Do", "high", ""));
            File.Copy(Path.Combine(shop, "backlog", "tasks", "pf-1 - x.md"), Path.Combine(shop, "backlog", "tasks", "pf-1 - y.md"));
        }

        var r = run.Run("next");

        Assert.Equal(0, r.ExitCode);
        Assert.Equal(["W-1"], Tasks(r));
        Assert.Contains("\nSkipped shop: its board could not be read (", r.Stdout);
    }
}
