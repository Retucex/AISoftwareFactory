using Factory.Cli;

namespace Factory.Tests;

// End to end: factory work, one test per scenario of the spec work, with real git checkouts of repos
// at none (api, shop), specs (site) and full (pilot, tuner) in a home folder of the test's own.
public sealed class WorkTests : RepoTestBase
{
    readonly string api, shop, site, pilot, tuner;

    string CheckoutList => Path.Combine(run.Home, ".config", "factory", "checkouts");

    public WorkTests()
    {
        ListWorkspaces(run.Workspace, ws2);
        api = Checkout(run.Workspace, "api", "none");
        shop = Checkout(run.Workspace, "shop", "none");
        site = Checkout(run.Workspace, "site", "specs");
        pilot = Checkout(run.Workspace, "pilot", "full");
        tuner = Checkout(run.Workspace, "tuner", "full");
        Tasks(run.Workspace, ("WS-1", "[]"), ("WS-2", "[api]"), ("WS-3", "[api, shop]"), ("WS-4", "[site]"));
        Tasks(pilot, ("TASK-1", "[]"), ("PF-1", "[]"));
        Tasks(tuner, ("TASK-1", "[]"));
        Tasks(ws2, ("TF-3", "[]"));
        run.Write("CLAUDE.md", "Canary: WS-ALPHA\n");
    }

    string Checkout(string ws, string id, string footprint)
    {
        var top = Path.Combine(run.Home, "src", id);
        Directory.CreateDirectory(top);
        Git(top, "init", "-q");
        Git(top, "remote", "add", "origin", $"git@example.com:acme/{id}.git");
        File.WriteAllText(Path.Combine(ws, "knowledge", "repos", $"{id}.md"),
            FactoryRun.Doc("type: repo", $"title: {id}", "description: A repo.", "status: active", $"resource: https://example.com/acme/{id}.git", $"footprint: {footprint}"));
        Directory.CreateDirectory(Path.GetDirectoryName(CheckoutList)!);
        File.AppendAllText(CheckoutList, $"{ws}\t{id}\t{top}\n");
        return top;
    }

    static void Tasks(string root, params (string Id, string Labels)[] tasks)
    {
        Directory.CreateDirectory(Path.Combine(root, "backlog", "tasks"));
        File.WriteAllText(Path.Combine(root, "backlog", "config.yml"), "default_status: \"To Do\"\nstatuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        foreach (var (id, labels) in tasks)
            File.WriteAllText(Path.Combine(root, "backlog", "tasks", $"{id.ToLowerInvariant()} - x.md"),
                $"---\nid: {id}\ntitle: Title of {id}\nstatus: To Do\nlabels: {labels}\ndependencies: []\n---\n");
    }

    void Notice(string id, params string[] keys) =>
        run.Write($"knowledge/notices/{id}.md", NoticeTests.Text($"Notice {id}", $"Body of {id}.", ["status: active", .. keys]));

    static string P(params string[] parts) => Path.Combine(parts);

    string Work(string dir, params string[] args)
    {
        var r = run.RunIn(dir, ["work", .. args]);
        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        return r.Stdout;
    }

    string Fails(string dir, params string[] args)
    {
        var r = run.RunIn(dir, ["work", .. args]);
        Assert.Equal((1, ""), (r.ExitCode, r.Stdout));
        return r.Stderr;
    }

    [Fact]
    public void From_another_repo_gives_the_tasks_repo_at_none()
    {
        Assert.Equal($"""
            WS-2: Title of WS-2 [To Do]
            Workspace: {run.Workspace}
            Run backlog in: {run.Workspace}
            Before working, read the whole of {P(run.Workspace, "CLAUDE.md")} unless it is already loaded: it holds the workspace instructions. Resolve their relative paths against {run.Workspace}.

            Repo api (footprint: none)
              repo doc: {P(run.Workspace, "knowledge", "repos", "api.md")}
              checkout: {api}
              specs: {P(run.Workspace, "targets", "api", "openspec")} (openspec --store api)
              glossary: {P(run.Workspace, "targets", "api", "GLOSSARY.md")}
              skills' config: {P(run.Workspace, "targets", "api", "agents")}
              At footprint none, write no factory files (specs, tasks, glossary, ADRs, skill config) in this repo: they go in the workspace. Only .git/info/exclude may change.

            """.ReplaceLineEndings("\n"), Work(shop, "ws-2"));
    }

    [Fact]
    public void A_repo_at_full_has_everything_in_its_checkout()
    {
        var text = Work(shop, "PF-1");
        Assert.Contains($"\nRun backlog in: {pilot}\n", text);
        Assert.Contains($"  checkout: {pilot}\n  specs: {P(pilot, "openspec")}\n  glossary: {P(pilot, "GLOSSARY.md")}\n  skills' config: {P(pilot, "docs", "agents")}\n", text);
        Assert.DoesNotContain("At footprint none", text);
    }

    [Fact]
    public void A_repo_at_specs_has_its_files_in_its_checkout_and_its_tasks_in_the_workspace()
    {
        var text = Work(run.Home, "WS-4");
        Assert.Contains($"\nRun backlog in: {run.Workspace}\n", text);
        Assert.Contains($"  specs: {P(site, "openspec")}\n  glossary: {P(site, "GLOSSARY.md")}\n  skills' config: {P(site, "docs", "agents")}\n", text);
        Assert.DoesNotContain("At footprint none", text);
    }

    [Fact]
    public void The_checkout_it_runs_in_is_used_when_it_is_the_tasks_repo()
    {
        Git(pilot, "-c", "user.name=t", "-c", "user.email=t@example.com", "commit", "-qm", "c", "--allow-empty");
        var tree = P(run.Home, "tree");
        Git(pilot, "worktree", "add", "-q", tree);
        Tasks(tree, ("PF-9", "[]"));

        var text = Work(tree, "PF-9");
        Assert.Contains($"\nRun backlog in: {tree}\n", text);
        Assert.Contains($"  checkout: {tree}\n", text);
        Assert.Contains("no task PF-9", Fails(shop, "PF-9"));
    }

    [Fact]
    public void With_no_checkout_it_says_so_and_prints_the_rest()
    {
        File.WriteAllText(CheckoutList, "");
        const string none = "This machine has no checkout of it recorded; record one with: factory map <path to its checkout>";

        var text = Work(run.Workspace, "WS-2");
        Assert.Contains($"  checkout: none. {none}\n  specs: {P(run.Workspace, "targets", "api", "openspec")} ", text);
        Assert.EndsWith($"\nNot searched: the board of pilot. {none}\nNot searched: the board of tuner. {none}\n", text);
        Assert.Contains("  specs: openspec in the repo\n  glossary: GLOSSARY.md in the repo\n  skills' config: docs/agents in the repo\n", Work(run.Workspace, "WS-4"));
        Assert.Contains($"\nNot searched: the board of pilot. {none}\n", Fails(run.Workspace, "PF-1"));
    }

    [Fact]
    public void Two_repos_are_both_given()
    {
        var text = Work(run.Home, "WS-3");
        foreach (var (id, top) in new[] { ("api", api), ("shop", shop) })
        {
            Assert.Contains($"\nRepo {id} (footprint: none)\n", text);
            Assert.Contains($"  checkout: {top}\n  specs: {P(run.Workspace, "targets", id, "openspec")} ", text);
        }
    }

    [Fact]
    public void A_task_of_no_repo_says_so_and_gives_the_workspace()
    {
        var text = Work(shop, "WS-1");
        Assert.Contains($"\nThe task names no repo. Its folder is the workspace: {run.Workspace}\n", text);
        Assert.DoesNotContain("\nRepo ", text);
    }

    [Fact]
    public void A_global_task_says_so_and_gives_the_workspace_and_the_notices_for_everywhere()
    {
        Tasks(run.Workspace, ("WS-5", "[global]"), ("WS-6", "[global, api]"));
        Notice("for-all");
        Notice("for-shop", "repos: [shop]");

        var text = Work(shop, "WS-5");
        Assert.Contains($"\nThe task is global: it belongs to no repo. Its folder is the workspace: {run.Workspace}\n", text);
        Assert.Contains("## Notice for-all\n", text);
        Assert.DoesNotContain("for-shop", text);
        Assert.DoesNotContain("\nRepo ", text);
        // A repo's name wins over the label.
        text = Work(shop, "WS-6");
        Assert.Contains("\nRepo api ", text);
        Assert.DoesNotContain("The task is global", text);
    }

    [Fact]
    public void A_task_on_a_repos_own_board_is_that_repos_whatever_its_labels()
    {
        Tasks(pilot, ("PF-2", "[api, global]"));

        var text = Work(shop, "PF-2");
        Assert.Contains("\nRepo pilot ", text);
        Assert.DoesNotContain("\nRepo api ", text);
        Assert.DoesNotContain("The task is global", text);
    }

    [Fact]
    public void The_notices_are_those_of_the_tasks_repos_each_once()
    {
        Notice("for-all");
        Notice("for-api", "repos: [api]");
        Notice("for-shop", "repos: [shop]");
        Notice("for-both", "repos: [api, shop]");
        Notice("ended", "expires: 2020-01-01");
        string[] Shown(string id) => Work(shop, id).Split('\n').Where(l => l.StartsWith("## ", StringComparison.Ordinal)).ToArray();

        Assert.Equal(["## Notice for-all", "## Notice for-api", "## Notice for-both"], Shown("WS-2"));
        // As in the repo itself, header and bodies included.
        Assert.EndsWith("\n\n" + run.RunIn(api, "notices").Stdout, Work(shop, "WS-2"));
        // With several repos, each notice says which it is for.
        Assert.Equal(["## Notice for-all", "## Notice for-api (repos: api)", "## Notice for-both (repos: api, shop)", "## Notice for-shop (repos: shop)"], Shown("WS-3"));
        Assert.Equal(["## Notice for-all"], Shown("WS-1"));
    }

    [Fact]
    public void The_instructions_are_named_and_not_printed()
    {
        var text = Work(run.Home, "WS-1");
        Assert.Contains($"Before working, read the whole of {P(run.Workspace, "CLAUDE.md")} unless it is already loaded", text);
        Assert.DoesNotContain("WS-ALPHA", text);

        File.Delete(P(run.Workspace, "CLAUDE.md"));
        Assert.DoesNotContain("CLAUDE.md", Work(run.Home, "WS-1"));
    }

    [Fact]
    public void Another_listed_workspace_is_searched_when_the_current_one_has_no_such_task()
    {
        Assert.Contains($"\nWorkspace: {ws2} (not the current one, {run.Workspace})\n", Work(shop, "TF-3"));
        // The current workspace's task wins over the same ID elsewhere, and --workspace limits the search.
        Tasks(ws2, ("WS-1", "[]"));
        Assert.Contains($"\nWorkspace: {run.Workspace}\n", Work(shop, "WS-1"));
        Assert.Contains($"\nWorkspace: {ws2}\n", Work(shop, "WS-1", "--workspace", ws2));
        Assert.Contains("no task TF-3 on the boards of " + run.Workspace, Fails(shop, "TF-3", "--workspace", run.Workspace));
        // A repo no workspace registers has no current one, so every listed workspace counts the same.
        Assert.Contains($"\nWorkspace: {ws2}\n", Work(repo, "TF-3"));
        var both = Fails(repo, "WS-1");
        Assert.Contains($"  factory work WS-1 --repo workspace --workspace \"{run.Workspace}\"", both);
        Assert.Contains($"  factory work WS-1 --repo workspace --workspace \"{ws2}\"", both);
    }

    [Fact]
    public void The_same_ID_on_two_boards_is_listed_and_repo_picks_one()
    {
        var both = Fails(run.Workspace, "TASK-1");
        Assert.Equal("""
            factory: work: 2 tasks are TASK-1; run the line of the one you mean:
              factory work TASK-1 --repo pilot   # Title of TASK-1 [pilot]
              factory work TASK-1 --repo tuner   # Title of TASK-1 [tuner]

            """.ReplaceLineEndings("\n"), both);
        Assert.Contains($"\nRun backlog in: {pilot}\n", Work(run.Workspace, "TASK-1", "--repo", "pilot"));

        // One on the workspace's board, labelled with a repo that has the ID too, can still be picked.
        Tasks(run.Workspace, ("TASK-1", "[pilot]"));
        Assert.Contains("--repo workspace   # Title of TASK-1 [pilot]\n", Fails(run.Workspace, "TASK-1"));
        Assert.Contains($"\nRun backlog in: {pilot}\n", Work(run.Workspace, "TASK-1", "--repo", "pilot"));
        Assert.Contains($"\nRun backlog in: {run.Workspace}\n", Work(run.Workspace, "TASK-1", "--repo", "workspace"));
        Assert.Contains("\nRepo api ", Work(run.Workspace, "WS-2", "--repo", "api"));
        Assert.Contains("no task WS-2 of shop", Fails(run.Workspace, "WS-2", "--repo", "shop"));
    }

    [Fact]
    public void A_workspace_that_another_registers_as_a_repo_is_one_board()
    {
        // ws2 is in no repo's folder but its own, and run.Workspace registers it at full.
        Git(ws2, "remote", "add", "origin", "https://example.com/acme/ws2.git");
        run.Write("knowledge/repos/ws2.md", FactoryRun.Doc("type: repo", "title: ws2", "description: A repo.", "status: active",
            "resource: https://example.com/acme/ws2.git", "footprint: full"));
        File.AppendAllText(CheckoutList, $"{run.Workspace}\tws2\t{ws2}\n");
        Assert.Contains("\nRepo ws2 (footprint: full)\n", Work(repo, "TF-3"));
    }

    [Fact]
    public void No_task_no_workspace_and_wrong_use_fail()
    {
        Assert.Contains("no task WS-99 on the boards of", Fails(shop, "WS-99"));
        Assert.Contains("name a task", Fails(shop));
        Assert.Contains("one task", Fails(shop, "WS-1", "WS-2"));
        Assert.Contains("unknown option --all", Fails(shop, "--all"));
        ListWorkspaces();
        Assert.Contains("factory init", Fails(run.Home, "WS-1"));
        Assert.Contains("factory init", Fails(repo, "WS-1"));
    }

    [Fact]
    public void Nothing_changes()
    {
        Notice("for-all");
        var before = Snapshot(run.Root);
        Work(shop, "WS-3");
        Work(run.Home, "PF-1");
        Assert.Equal(before, Snapshot(run.Root));
    }

    // That a new workspace's CLAUDE.md holds the rule: MachineCommandTests, with the other rules init writes.
    [Fact]
    public void The_front_door_skill_tells_agents_to_run_it() =>
        Assert.Contains("run `factory work <task>` first, also each time you move to another repo's task", Read(FactoryRun.ToolkitDir, "skills/factory/SKILL.md"));

    [Fact]
    public void A_board_in_targets_gives_its_folder_and_repo()
    {
        var target = P(run.Workspace, "targets", "api");
        Tasks(target, ("API-2", "[]"));
        var text = Work(shop, "API-2");
        Assert.Contains($"\nRun backlog in: {target}\n", text);
        Assert.Contains($"\nRepo api (footprint: none)\n", text);
        Assert.Contains($"  checkout: {api}\n", text);
        Assert.Contains("At footprint none", text);

        // Two boards with one ID, as the workspace's and one kept from before.
        Tasks(target, ("WS-1", "[]"));
        Assert.Contains("factory work WS-1 --repo api ", Fails(shop, "WS-1"));
        Assert.Contains($"\nRun backlog in: {target}\n", Work(shop, "WS-1", "--repo", "api"));
    }
}
