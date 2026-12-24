namespace Factory.Tests;

// End to end: factory next in a workspace with repos at footprint specs and full,
// whose boards and changes are in their own checkouts (change next-all-repos).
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

    void RepoDoc(string id, string url, string footprint = "full") => run.Write($"knowledge/repos/{id}.md",
        FactoryRun.Doc("type: repo", $"title: {id}", "description: A repo.", "status: active", $"resource: {url}", $"footprint: {footprint}"));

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
        Assert.StartsWith($"Not in a repo, so this is the default workspace: {run.Workspace}. Run the commands below there, unless another folder is given.\n",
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

    static void Change(string root, params string[] names)
    {
        foreach (var n in names) Directory.CreateDirectory(Path.Combine(root, "openspec", "changes", n));
    }

    static string ChangeLines(RunResult r) => string.Join('\n', r.Stdout.Split('\n').SkipWhile(l => !l.StartsWith("Changes ", StringComparison.Ordinal))
        .TakeWhile(l => !l.StartsWith("Details", StringComparison.Ordinal) && !l.StartsWith("Skipped", StringComparison.Ordinal))).Trim();

    [Fact]
    public void Changes_in_a_repo_at_specs_are_matched_to_the_workspaces_board()
    {
        RepoDoc("shop", "https://example.com/acme/shop.git", "specs");
        Board(run.Workspace, ("W-1", "Done", "low", "labels: [cart, shop]"), ("W-2", "Done", "low", "labels: [pay, shop]"),
            ("W-3", "In Progress", "low", "labels: [pay, shop]"));
        Board(shop, ("PF-1", "To Do", "low", "labels: [search]")); // at specs a board in the repo is not the factory's
        Change(shop, "cart", "pay", "search", "archive");

        var r = run.Run("next");

        Assert.Equal($"""
            Changes ready to archive, all slices Done (1)
              cart  [shop]: in {shop}: factory tasks-md cart, openspec archive cart, then factory relink cart

            Changes with no slices yet (1)
              search  [shop]
            """.ReplaceLineEndings("\n"), ChangeLines(r));
        Assert.Equal(["W-3"], Tasks(r));
        Assert.StartsWith($"Not in a repo, so this is the default workspace: {run.Workspace}. Run the commands below there, unless another folder is given.\n",
            run.RunIn(run.Home, "next").Stdout);
        // The printed command acts on that repo's store from the folder given.
        Assert.Equal(0, run.RunIn(shop, "tasks-md", "cart").ExitCode);
        Assert.Contains("- [x] W-1 ", Read(shop, "openspec/changes/cart/tasks.md"));
    }

    [Fact]
    public void Changes_in_a_repo_at_full_are_matched_to_its_own_board()
    {
        Board(run.Workspace, ("W-1", "Done", "low", "labels: [search]"), ("W-2", "To Do", "low", "labels: [cart]"));
        Board(shop, ("PF-1", "Done", "low", "labels: [cart]"));
        Change(shop, "cart", "search");
        Change(run.Workspace, "cart");

        Assert.Equal($"""
            Changes ready to archive, all slices Done (1)
              cart  [shop]: in {shop}: factory tasks-md cart, openspec archive cart, then factory relink cart

            Changes with no slices yet (1)
              search  [shop]
            """.ReplaceLineEndings("\n"), ChangeLines(run.Run("next")));
        Assert.Equal(0, run.RunIn(shop, "tasks-md", "cart").ExitCode);
        Assert.Contains("- [x] PF-1 ", Read(shop, "openspec/changes/cart/tasks.md"));
    }

    [Theory]
    [InlineData("specs")]
    [InlineData("full")]
    public void A_label_selects_the_changes_of_the_repo_it_names_and_those_it_marks(string footprint)
    {
        RepoDoc("shop", "https://example.com/acme/shop.git", footprint);
        (string, string, string, string)[] slices = [("T-1", "Done", "low", "labels: [pay, api]")];
        Board(run.Workspace, footprint == "specs" ? slices : []);
        Board(shop, footprint == "full" ? slices : []);
        Change(shop, "cart", "pay");
        Change(run.Workspace, "ws-change");
        Change(Path.Combine(run.Workspace, "targets", "app"), "app-change");

        var named = run.Run("next", "--label", "shop").Stdout;
        Assert.Contains("Changes with no slices yet labelled shop (1)\n  cart  [shop]\n", named);
        Assert.Contains("(1)\n  pay  [shop]: in ", named);
        Assert.DoesNotContain("-change", named);
        var api = run.Run("next", "--label", "api").Stdout;
        Assert.Contains("(1)\n  pay  [shop]: in ", api);
        Assert.DoesNotContain("no slices yet", api);
        Assert.Contains("(1)\n  cart  [shop]\n", run.Run("next", "--label", "cart").Stdout);
    }

    [Theory]
    [InlineData("specs")]
    [InlineData("full")]
    public void Changes_that_cannot_be_read_are_named_and_the_rest_listed(string footprint)
    {
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess) return; // no folder it may not read
        RepoDoc("shop", "https://example.com/acme/shop.git", footprint);
        Board(run.Workspace, ("W-1", "To Do", "high", ""));
        Board(shop, ("PF-1", "To Do", "low", ""));
        Change(shop, "cart");
        var changes = Path.Combine(shop, "openspec", "changes");
        File.SetUnixFileMode(changes, UnixFileMode.None);
        try
        {
            var r = run.Run("next");
            Assert.Equal(0, r.ExitCode);
            Assert.Equal(footprint == "full" ? ["W-1", "PF-1 (shop)"] : ["W-1"], Tasks(r));
            Assert.Contains($"\nSkipped the changes of shop: they could not be read ({changes})\n", r.Stdout);
        }
        finally { File.SetUnixFileMode(changes, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute); }
    }

    [Theory]
    [InlineData("specs")]
    [InlineData("full")]
    public void A_repo_with_no_checkout_recorded_is_named_and_the_rest_listed(string footprint)
    {
        RepoDoc("shop", "https://example.com/acme/shop.git", footprint);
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

    string Target(string id) => Path.Combine(run.Workspace, "targets", id);

    [Theory]
    [InlineData("none")]
    [InlineData("specs")]
    public void A_board_in_targets_is_listed_with_its_folder(string footprint)
    {
        RepoDoc("shop", "https://example.com/acme/shop.git", footprint);
        Board(run.Workspace, ("TASK-1", "To Do", "medium", ""), ("TASK-2", "To Do", "low", "labels: [shop]"));
        Board(Target("shop"), ("SHOP-1", "To Do", "high", ""));

        var r = run.Run("next");

        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.Equal(["SHOP-1 (shop)", "TASK-1", "TASK-2"], Tasks(r));
        Assert.EndsWith($"board:\n  workspace: {run.Workspace}\n  shop: {Target("shop")}\n", r.Stdout);
        Assert.Equal(["SHOP-1 (shop)", "TASK-2"], Tasks(run.Run("next", "--label", "shop")));
    }

    [Theory]
    [InlineData("none")]
    [InlineData("specs")]
    public void In_the_repo_its_board_in_targets_and_the_workspaces_tasks_for_it_are_listed(string footprint)
    {
        RepoDoc("shop", "https://example.com/acme/shop.git", footprint);
        RepoDoc("api", "https://example.com/acme/api.git", "none");
        Board(run.Workspace, ("TASK-1", "To Do", "medium", ""));
        Board(Target("shop"), ("SHOP-1", "To Do", "high", ""));
        Board(Target("api"), ("API-1", "To Do", "high", ""), ("API-2", "To Do", "high", ""));

        var r = run.RunIn(shop, "next");
        Assert.Equal(["SHOP-1"], Tasks(r));
        Assert.Contains($"board:\n  shop: {Target("shop")}\n2 tasks ready in other repos.", r.Stdout);

        Board(run.Workspace, ("TASK-2", "To Do", "low", "labels: [shop]"));
        Assert.Equal(["SHOP-1 (shop)", "TASK-2"], Tasks(run.RunIn(shop, "next")));

        Board(Target("shop"), ("SHOP-1", "Done", "high", ""));
        Assert.Contains($"\nDetails, in {run.Workspace}: ", run.RunIn(shop, "next").Stdout);
        Board(run.Workspace, ("TASK-2", "Done", "low", "labels: [shop]"));
        Assert.Contains($"\nDetails, in {Target("shop")}: ", run.RunIn(shop, "next").Stdout);
    }

    [Theory]
    [InlineData("none")]
    [InlineData("specs")]
    public void Changes_are_matched_to_the_board_in_targets_and_the_workspaces(string footprint)
    {
        RepoDoc("shop", "https://example.com/acme/shop.git", footprint);
        Board(run.Workspace, ("TASK-1", "Done", "low", "labels: [pay, shop]"));
        Board(Target("shop"), ("SHOP-1", "Done", "low", "labels: [cart]"), ("SHOP-2", "To Do", "low", "labels: [pay]"));
        Change(footprint == "none" ? Target("shop") : shop, "cart", "pay", "search");

        foreach (var r in new[] { run.Run("next"), run.RunIn(shop, "next") })
        {
            Assert.Contains("(1)\n  cart", r.Stdout);
            Assert.Contains("(1)\n  search", r.Stdout);
            Assert.DoesNotContain("\n  pay", r.Stdout);
        }
    }

    [Fact]
    public void A_board_in_targets_that_cannot_be_read_is_named()
    {
        RepoDoc("shop", "https://example.com/acme/shop.git", "none");
        Board(run.Workspace, ("TASK-1", "To Do", "medium", ""));
        Board(Target("shop"), ("SHOP-1", "To Do", "high", "dependencies: [SHOP-2]"), ("SHOP-2", "To Do", "high", ""));
        File.Copy(Path.Combine(Target("shop"), "backlog/tasks/shop-1 - x.md"), Path.Combine(Target("shop"), "backlog/tasks/shop-1 - y.md"));

        var r = run.Run("next");
        Assert.Equal(["TASK-1"], Tasks(r));
        Assert.Contains($"\nSkipped shop: its board could not be read ({Path.Combine(Target("shop"), "backlog")})\n", r.Stdout);
    }
}
