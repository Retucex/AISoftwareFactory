using System.Text.Json;

namespace Factory.Tests;

// End to end: factory links in the checkout of a registered repo at each footprint, and in an
// unregistered one (change work-from-any-folder, spec links). backlog and openspec are stubs that
// answer from the folder they run in, so an item of the wrong board or store would show.
public sealed class LinksRepoTests : RepoTestBase
{
    string Ws => run.Workspace;
    string Named => $"This repo is registered in the workspace {Ws}. Run the commands below there; their paths start there too.";

    public LinksRepoTests()
    {
        ListWorkspaces(ws2, Ws);
        Stub(Path.Combine(bin, "backlog"), """
            case "$1 $2" in
              "task list") cat tasks.json ;;
              "decision list") cat decisions.json ;;
              *) echo '{"decision":{"content":""}}' ;;
            esac
            """);
        Stub(Path.Combine(bin, "openspec"), """
            case "$*" in
              *--specs*) echo '{"specs":[]}' ;;
              list*) cat changes.json ;;
              *) echo '{"deltas":[]}' ;;
            esac
            """);
        Board(Ws, """{"id":"WS-2","title":"Theirs","status":"To Do","labels":["phase-2"],"dependencies":["TASK-1"],"references":[]},{"id":"TASK-1","title":"Workspace one","status":"To Do","labels":[],"dependencies":[],"references":[]}""");
        Store(Ws, "phase-2");
    }

    static void Board(string root, string tasks)
    {
        Directory.CreateDirectory(Path.Combine(root, "backlog", "tasks"));
        File.WriteAllText(Path.Combine(root, "backlog", "config.yml"), "default_status: \"To Do\"\nstatuses: [\"To Do\", \"Done\"]\n");
        File.WriteAllText(Path.Combine(root, "tasks.json"), $$"""{"tasks":[{{tasks}}]}""");
        File.WriteAllText(Path.Combine(root, "decisions.json"), """{"decisions":[{"id":"decision-1","title":"Workspace choice","status":"accepted"}]}""");
    }

    static void Store(string root, string change)
    {
        Directory.CreateDirectory(Path.Combine(root, "openspec", "changes", change));
        File.WriteAllText(Path.Combine(root, "changes.json"), $$"""{"changes":[{"name":"{{change}}","status":"in-progress"}]}""");
    }

    /// <summary>A git checkout with an origin, registered in the workspace at <paramref name="footprint"/>.</summary>
    string Checkout(string id, string footprint)
    {
        var top = Path.Combine(run.Home, "src", id);
        Directory.CreateDirectory(top);
        Git(top, "init", "-q");
        Git(top, "remote", "add", "origin", $"git@example.com:acme/{id}.git");
        File.WriteAllText(Path.Combine(Ws, "knowledge", "repos", $"{id}.md"),
            FactoryRun.Doc("type: repo", $"title: {id}", "description: A repo.", "status: active", $"resource: https://example.com/acme/{id}.git", $"footprint: {footprint}"));
        if (footprint is "specs" or "full") Store(top, "paging");
        if (footprint == "full") Board(top, """{"id":"TASK-1","title":"Repo one","status":"To Do","labels":[],"dependencies":[],"references":[]}""");
        return top;
    }

    RunResult Links(string dir, params string[] args) => FactoryIn(dir, [], null, ["links", .. args]);

    [Theory]
    [InlineData("none")]
    [InlineData("specs")]
    public void Below_full_a_task_is_the_workspaces(string footprint)
    {
        if (Skip) return;
        var sub = Path.Combine(Checkout("shop", footprint), "src");
        Directory.CreateDirectory(sub);

        var r = Links(sub, "WS-2");
        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.Equal($"{Named}\n\n{Links(Ws, "WS-2").Stdout}", r.Stdout);
        Assert.Contains("task TASK-1: Workspace one", r.Stdout);
        Assert.Contains("decision decision-1: Workspace choice", Links(sub, "decision-1").Stdout);
    }

    [Theory]
    [InlineData("none")]
    [InlineData("specs")]
    public void A_task_on_the_repos_board_in_targets_is_found_with_its_folder(string footprint)
    {
        if (Skip) return;
        var shop = Checkout("shop", footprint);
        Board(Path.Combine(Ws, "targets", "shop"), """{"id":"SHOP-2","title":"Ours","status":"To Do","labels":[],"dependencies":["SHOP-1"],"references":[]},{"id":"SHOP-1","title":"First","status":"To Do","labels":[],"dependencies":[],"references":[]}""");

        var r = Links(shop, "SHOP-2");
        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.StartsWith($"{Named}\n\ntask SHOP-2 (repo shop): Ours [To Do]\n  cd targets/shop && backlog task view SHOP-2\n", r.Stdout);
        Assert.Contains("depends on\n  task SHOP-1 (repo shop): First", r.Stdout);
        // Both boards have a decision-1.
        Assert.Contains("names 2 items: decision decision-1, decision decision-1 (repo shop); ", Links(shop, "decision-1").Stderr);
        Assert.Contains("cd targets/shop && backlog decision view", Links(shop, "decision-1", "--repo", "shop").Stdout);
    }

    [Theory]
    [InlineData("none", "WS-2")]
    [InlineData("specs", "WS-2")]
    [InlineData("full", "phase-2")]
    public void Json_is_alone_on_standard_output(string footprint, string item)
    {
        if (Skip) return;
        var r = Links(Checkout("shop", footprint), item, "--json");
        Assert.Equal((0, Named + "\n"), (r.ExitCode, r.Stderr));
        Assert.Equal(Links(Ws, item, "--json").Stdout, r.Stdout);
        using (JsonDocument.Parse(r.Stdout)) { }
    }

    [Theory]
    [InlineData("TASK-1", "backlog task view TASK-1")]
    [InlineData("task:task-1", "backlog task view task-1")]
    [InlineData("TASK-7.1", "backlog task view TASK-7.1")] // on neither board links reads
    [InlineData("decision-1", "backlog decision view decision-1")]
    [InlineData("decision:decision-9", "backlog decision view decision-9")]
    public void At_full_a_task_or_decision_id_is_refused(string id, string show)
    {
        if (Skip) return;
        var pilot = Checkout("pilot", "full");
        foreach (var args in new[] { new[] { id }, [id, "--json"] })
        {
            var r = Links(pilot, args);
            Assert.Equal((1, ""), (r.ExitCode, r.Stdout));
            Assert.Contains($"this repo keeps its own board, which links does not read; show {show.Split(' ')[^1]} with: {show} ", r.Stderr);
            Assert.DoesNotContain("Workspace ", r.Stderr);
        }
    }

    [Fact]
    public void At_full_the_workspaces_other_items_and_its_board_by_option_still_show()
    {
        if (Skip) return;
        var pilot = Checkout("pilot", "full");
        // A change whose name looks like an ID is a change.
        foreach (var item in new[] { "phase-2", "pilot" })
        {
            var r = Links(pilot, item);
            Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
            Assert.Equal($"{Named}\n\n{Links(Ws, item).Stdout}", r.Stdout);
        }
        Assert.Equal(Links(Ws, "TASK-1"), Links(pilot, "TASK-1", "--workspace", Ws));
    }

    [Theory]
    [InlineData("none", false)]
    [InlineData("specs", true)]
    [InlineData("full", true)]
    public void A_change_only_the_repo_has_is_not_found_and_links_says_why(string footprint, bool ownStore)
    {
        if (Skip) return;
        var r = Links(Checkout("api", footprint), "paging");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("is named paging", r.Stderr);
        Assert.Equal(ownStore, r.Stderr.Contains("this repo's own openspec/ is not read"));
    }

    [Fact]
    public void In_an_unregistered_repo_it_names_register()
    {
        if (Skip) return;
        var r = Links(repo, "WS-2");
        Assert.Equal((1, ""), (r.ExitCode, r.Stdout));
        Assert.Contains($"links: no workspace on this machine registers {repo}; add it with: factory register {repo}", r.Stderr);
    }

    [Fact]
    public void A_workspace_folder_above_comes_before_the_registration()
    {
        if (Skip) return;
        Board(ws2, """{"id":"WS-2","title":"Nearest","status":"To Do","labels":[],"dependencies":[],"references":[]}""");
        var inside = Path.Combine(ws2, "shop");
        Directory.Move(Checkout("shop", "full"), inside);
        var r = Links(inside, "WS-2");
        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.StartsWith("task WS-2: Nearest", r.Stdout);
    }
}
