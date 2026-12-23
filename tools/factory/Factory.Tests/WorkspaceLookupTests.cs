using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Factory.Cli;

namespace Factory.Tests;

// End to end: which workspace the commands use in a folder that is in no repo and no workspace
// (decision-23, spec workspace-lookup), and what the session hooks give a session there. The workspaces are outside the home folder, the checkouts in it.
public sealed partial class WorkspaceLookupTests : RepoTestBase
{
    const string Default = "Not in a repo, so this is the default workspace: ";
    const string Below = "Not in a repo, so this is the workspace of the repos below this folder: ";

    string Src => Path.Combine(run.Home, "src");
    string CheckoutList => Path.Combine(run.Home, ".config", "factory", "checkouts");

    public WorkspaceLookupTests()
    {
        ListWorkspaces(run.Workspace, ws2);
        Directory.CreateDirectory(Src);
        // One task per workspace, so next's list shows which board it read.
        Board(run.Workspace, "W-1");
        Board(ws2, "X-1");
    }

    static void Board(string ws, string id)
    {
        Directory.CreateDirectory(Path.Combine(ws, "backlog", "tasks"));
        File.WriteAllText(Path.Combine(ws, "backlog", "config.yml"), "default_status: \"To Do\"\nstatuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        File.WriteAllText(Path.Combine(ws, "backlog", "tasks", $"{id.ToLowerInvariant()} - x.md"),
            $"---\nid: {id}\ntitle: Task {id}\nstatus: To Do\nlabels: []\ndependencies: []\n---\n");
    }

    /// <summary>A checkout at <paramref name="path"/> under the home folder, with its repo doc in <paramref name="ws"/> and its line in the checkout list.</summary>
    string Checkout(string ws, string path)
    {
        var top = Path.Combine(run.Home, path);
        var id = Path.GetFileName(path);
        Directory.CreateDirectory(top);
        Git(top, "init", "-q");
        Git(top, "remote", "add", "origin", $"https://example.com/acme/{id}.git");
        File.WriteAllText(Path.Combine(ws, "knowledge", "repos", $"{id}.md"),
            FactoryRun.Doc("type: repo", $"title: {id}", "description: A repo.", "status: active", $"resource: https://example.com/acme/{id}.git", "footprint: none"));
        File.AppendAllText(CheckoutList, $"{ws}\t{id}\t{top}\n");
        return top;
    }

    RunResult In(string dir, params string[] args) => FactoryIn(dir, [], null, args);

    /// <summary>The first line next prints, once its list is that of <paramref name="ws"/>.</summary>
    string Resolved(string dir, string ws)
    {
        var r = In(dir, "next");
        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.EndsWith(In(ws, "next").Stdout, r.Stdout);
        return r.Stdout.Split('\n')[0];
    }

    void AssertDefault(string dir) => Assert.StartsWith($"{Default}{run.Workspace}. ", Resolved(dir, run.Workspace));

    [Fact]
    public void A_folder_of_repos_resolves_to_the_workspace_that_registers_them_at_any_depth()
    {
        Checkout(ws2, "work/acme/shop");

        Assert.StartsWith($"{Below}{ws2}. ", Resolved(Path.Combine(run.Home, "work"), ws2));
        Assert.StartsWith($"{Below}{ws2}. ", Resolved(Path.Combine(run.Home, "work", "acme"), ws2));
        AssertDefault(Src);
    }

    [Fact]
    public void Repos_of_two_workspaces_resolve_to_the_default_one()
    {
        Checkout(ws2, "src/api");
        Checkout(run.Workspace, "src/shop");
        Assert.StartsWith($"{Below}{run.Workspace}. ", Resolved(Src, run.Workspace));
    }

    [Fact]
    public void A_worktree_counts_as_a_checkout()
    {
        var shop = Checkout(ws2, "elsewhere/shop");
        Git(shop, "-c", "user.name=t", "-c", "user.email=t@example.com", "commit", "-qm", "c", "--allow-empty");
        Git(shop, "worktree", "add", "-q", Path.Combine(Src, "tree"));
        File.WriteAllText(CheckoutList, $"{ws2}\tshop\t{Path.Combine(Src, "tree")}\n");
        Assert.StartsWith($"{Below}{ws2}. ", Resolved(Src, ws2));
    }

    [Theory]
    [InlineData("deleted")]
    [InlineData("no longer a checkout")]
    [InlineData("workspace not listed")]
    [InlineData("repo doc gone")]
    public void A_checkout_that_is_gone_or_of_no_listed_workspace_does_not_count(string why)
    {
        var shop = Checkout(ws2, "src/shop");
        switch (why)
        {
            case "deleted": FactoryRun.DeleteTree(shop); break;
            case "no longer a checkout": FactoryRun.DeleteTree(Path.Combine(shop, ".git")); break;
            case "workspace not listed": ListWorkspaces(run.Workspace); break;
            default: File.Delete(Path.Combine(ws2, "knowledge", "repos", "shop.md")); break;
        }
        AssertDefault(Src);
    }

    [Fact]
    public void The_home_folder_and_those_above_it_hold_no_repos()
    {
        Checkout(ws2, "src/shop");
        AssertDefault(run.Home);
        AssertDefault(run.Root);
        Assert.StartsWith(Below, Resolved(Src, ws2));
    }

    [Fact]
    public void A_folder_whose_name_begins_the_checkouts_does_not_hold_it()
    {
        Checkout(ws2, "src-old/shop");
        AssertDefault(Src);
    }

    [Fact]
    public void A_notice_is_written_and_changed_in_the_resolved_workspace_which_is_named()
    {
        Checkout(ws2, "src/shop");
        var file = Path.Combine(ws2, "knowledge/notices/linux-only.md"); // as notices prints it, on Windows too

        var add = In(Src, "notices", "add", "Linux only", "Build for Linux only.", "--repos", "shop");
        Assert.Equal((0, ""), (add.ExitCode, add.Stderr));
        Assert.StartsWith($"{Below}{ws2}.\n  ok    added {file} ", add.Stdout);
        Assert.True(File.Exists(file));
        Assert.Contains("Linux only", Read(ws2, "knowledge/index.md"));

        // As if run in the workspace: every active notice, those for one repo labelled.
        var shown = In(Src, "notices").Stdout;
        Assert.Equal($"{Below}{ws2}.\n{In(ws2, "notices").Stdout}", shown);
        Assert.Contains("## Linux only (repos: shop)", shown);
        Assert.Equal($"{Below}{ws2}.\n{In(ws2, "notices", "list").Stdout}", In(Src, "notices", "list").Stdout);

        Assert.StartsWith($"{Below}{ws2}.\n", In(Src, "notices", "deactivate", "linux-only").Stdout);
        Assert.Contains("status: inactive", File.ReadAllText(file));
        Assert.Equal(0, In(Src, "notices", "rm", "linux-only").ExitCode);
        Assert.False(File.Exists(file));
        Assert.False(Directory.Exists(Path.Combine(run.Workspace, "knowledge", "notices")));
    }

    [Fact]
    public void Links_names_the_workspace_and_keeps_its_json_alone_on_standard_output()
    {
        if (Skip) return;
        Checkout(ws2, "src/shop");
        File.WriteAllText(Path.Combine(ws2, "tasks.json"), """{"tasks":[{"id":"TASK-1","title":"One","status":"To Do","labels":[],"dependencies":[],"references":[]}]}""");
        Stub(Path.Combine(bin, "backlog"), """
            if [ "$1 $2" = "task list" ]; then cat tasks.json; exit 0; fi
            echo '{"decisions":[]}'
            """);

        var text = In(Src, "links", "TASK-1");
        Assert.Equal((0, ""), (text.ExitCode, text.Stderr));
        Assert.Equal($"{Below}{ws2}. Run the commands below there; their paths start there too.\n\n{In(ws2, "links", "TASK-1").Stdout}", text.Stdout);

        var json = In(Src, "links", "TASK-1", "--json");
        Assert.Equal(0, json.ExitCode);
        Assert.Equal(In(ws2, "links", "TASK-1", "--json").Stdout, json.Stdout);
        using (JsonDocument.Parse(json.Stdout)) { }
        Assert.StartsWith($"{Below}{ws2}. ", json.Stderr);
    }

    [Fact]
    public void Index_checks_and_rebuilds_the_resolved_workspace()
    {
        if (Skip) return;
        Checkout(ws2, "src/shop");

        var r = In(Src, "index");
        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.StartsWith($"{Below}{ws2}.\n  ok    1 doc(s) valid; knowledge/index.md rebuilt\n", r.Stdout);
        Assert.True(File.Exists(Path.Combine(ws2, "knowledge", "index.md")));
        Assert.False(File.Exists(Path.Combine(run.Workspace, "knowledge", "index.md")));

        var json = In(Src, "index", "--review", "--json");
        Assert.Equal(0, json.ExitCode);
        Assert.NotNull(JsonNode.Parse(json.Stdout));
        Assert.StartsWith($"{Below}{ws2}.\n", json.Stderr);
    }

    /// <summary>factory view in <paramref name="dir"/>, in a terminal of 160 by 40, quit with a key.</summary>
    RunResult View(string dir, string args = "") =>
        run.RunProgram("/usr/bin/script", dir, "q", [("FACTORY_HOME", factoryHome), ("CALLS", calls), ("SHELL", "/bin/sh"), ("TERM", "xterm-256color")],
            "-qec", $"stty cols 160 rows 40; '{FactoryRun.Binary}' view {args}", "/dev/null");

    [Fact]
    public void View_opens_the_resolved_workspace_and_its_title_is_the_folder()
    {
        if (!FactoryRun.HasTerminal) return;
        Checkout(ws2, "src/shop");
        Assert.Contains($"factory view: {ws2}", View(Src).Stdout);
        var inside = View(ws2).Stdout;
        Assert.Contains("factory view: ws2", inside);
        Assert.DoesNotContain($"factory view: {ws2}", inside);
    }

    [Theory]
    [InlineData("next")]
    [InlineData("index")]
    [InlineData("notices")]
    [InlineData("notices", "add", "T", "Body.")]
    [InlineData("links", "TASK-1")]
    [InlineData("view")]
    public void With_no_workspace_listed_each_names_factory_init(params string[] args)
    {
        if (args[0] == "view" && !FactoryRun.HasTerminal) return;
        ListWorkspaces();
        var r = args[0] == "view" ? View(run.Home) : In(run.Home, args);
        Assert.NotEqual(0, r.ExitCode);
        Assert.Contains($"factory: {args[0]}: no workspace is listed on this machine; make one with: factory init <folder>", r.Stderr + r.Stdout);
    }

    [Fact]
    public void A_default_workspace_that_is_gone_is_named_and_no_other_is_used()
    {
        FactoryRun.DeleteTree(run.Workspace);
        var r = In(run.Home, "notices", "add", "T", "Body.");
        Assert.Equal((1, $"factory: notices: no factory.yml in {run.Workspace}\n"), (r.ExitCode, r.Stderr));
    }

    [Theory]
    [InlineData("next")]
    [InlineData("index")]
    [InlineData("notices", "add", "T", "Body.")]
    [InlineData("links", "TASK-1")]
    public void In_an_unregistered_repo_no_workspace_is_used(params string[] args)
    {
        // A bare repo has no working tree, but it is a repo all the same.
        var bare = Path.Combine(Src, "bare.git");
        Directory.CreateDirectory(bare);
        Git(bare, "init", "-q", "--bare");
        foreach (var dir in new[] { repo, bare })
        {
            var r = In(dir, args);
            Assert.Equal((1, ""), (r.ExitCode, r.Stdout));
            Assert.Contains(dir == repo && args[0] is ("next" or "links") ? "factory register" : "no factory.yml here or above", r.Stderr);
        }
        Assert.False(Directory.Exists(Path.Combine(run.Workspace, "knowledge", "notices")));
    }

    [Fact]
    public void In_a_workspace_and_a_registered_repo_nothing_is_said_about_the_lookup()
    {
        if (Skip) return;
        var shop = Checkout(ws2, "src/shop");
        foreach (var dir in new[] { ws2, shop })
            foreach (var args in new[] { new[] { "next" }, ["notices", "list"], ["index"] })
            {
                var r = In(dir, args);
                Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
                Assert.DoesNotContain("Not in a repo", r.Stdout);
            }
    }

    /// <summary>The view's first screen has this title and choice of repo.</summary>
    void AssertOpens(string title, string choice, RunResult r)
    {
        Assert.Contains($"factory view: {title}", r.Stdout);
        Assert.Matches($@"repo\s{choice}\s", AnsiEscape().Replace(r.Stdout, ""));
    }

    [GeneratedRegex(@"\x1b\[[0-9;?]*[ -/]*[@-~]")] private static partial Regex AnsiEscape();

    [Fact]
    public void View_in_a_registered_repo_opens_its_workspace_on_that_repo()
    {
        if (!FactoryRun.HasTerminal) return;
        var shop = Checkout(ws2, "src/shop");
        Checkout(ws2, "src/api");
        AssertOpens(ws2, "shop", View(shop));
        AssertOpens(ws2, "shop", View(Directory.CreateDirectory(Path.Combine(shop, "lib")).FullName));
        AssertOpens(ws2, "api", View(shop, "--repo API"));
        AssertOpens("ws2", "shop", View(shop, $"--workspace '{ws2}'"));
        AssertOpens("ws", "All", View(shop, $"--workspace '{run.Workspace}'"));
        AssertOpens("ws2", "All", View(ws2));
        AssertOpens("ws2", "shop", View(ws2, "--repo shop"));
    }

    [Fact]
    public void View_fails_on_an_unknown_repo_and_lists_the_registered_ones()
    {
        if (!FactoryRun.HasTerminal) return;
        Checkout(ws2, "src/shop");
        Checkout(ws2, "src/api");
        var r = View(ws2, "--repo shp");
        Assert.NotEqual(0, r.ExitCode);
        Assert.Contains($"factory: view: no repo is registered as shp in {ws2}; its repos: api, shop", r.Stdout);
    }

    [Fact]
    public void View_in_an_unregistered_repo_names_factory_register()
    {
        if (!FactoryRun.HasTerminal) return;
        var r = View(repo);
        Assert.NotEqual(0, r.ExitCode);
        Assert.Contains($"factory: view: no workspace on this machine registers {repo}; add it with: factory register {repo}", r.Stdout);
    }

    static readonly RunResult Nothing = new(0, "", "");

    /// <summary>A session start hook, run elsewhere with <paramref name="dir"/> in its event, as the AI tools do.</summary>
    RunResult Hook(string name, string dir) => FactoryIn(ws2, [], new JsonObject { ["cwd"] = dir }.ToJsonString(), "hook", name);

    /// <summary>A CLAUDE.md and an active notice for the repo shop in both workspaces, each naming its folder.</summary>
    void Rules()
    {
        foreach (var ws in new[] { run.Workspace, ws2 })
        {
            File.WriteAllText(Path.Combine(ws, "CLAUDE.md"), $"Canary: rules of {Path.GetFileName(ws)}\n");
            Directory.CreateDirectory(Path.Combine(ws, "knowledge", "notices"));
            File.WriteAllText(Path.Combine(ws, "knowledge", "notices", "n.md"),
                NoticeTests.Text($"Notice of {Path.GetFileName(ws)}", "Body.", "status: active", "repos: [shop]"));
        }
    }

    [Fact]
    public void A_session_in_a_folder_of_repos_loads_its_workspace_and_all_its_notices()
    {
        Rules();
        Checkout(ws2, "src/acme/api");
        foreach (var dir in new[] { Src, Path.Combine(Src, "acme") })
            Assert.Equal(new RunResult(0, $"This folder holds repos registered in the factory workspace {ws2}.\n"
                + $"The workspace instructions follow; resolve their relative paths against {ws2}.\n\nCanary: rules of ws2\n", ""), Hook("session-start", dir));

        // With repos of both below it, the default workspace, as every command there uses.
        Checkout(run.Workspace, "src/shop");
        Assert.Contains($"{run.Workspace}.\n\nCanary: rules of ws\n", Hook("session-start", Src).Stdout);
        var notices = Hook("notices", Src);
        Assert.Equal((0, ""), (notices.ExitCode, notices.Stderr));
        Assert.Contains("## Notice of ws (repos: shop)\n", notices.Stdout);
        Assert.Equal(In(run.Workspace, "notices").Stdout, notices.Stdout);

        // Instructions over the output limit are named, as in a repo.
        File.WriteAllText(Path.Combine(run.Workspace, "CLAUDE.md"), "Canary" + new string('x', 12_000));
        var text = Hook("session-start", Src).Stdout;
        Assert.Contains($"Before anything else, read the whole of {Path.Combine(run.Workspace, "CLAUDE.md")}", text);
        Assert.DoesNotContain("Canary", text);
    }

    [Fact]
    public void A_session_in_any_other_folder_gets_a_pointer_to_each_workspace()
    {
        Rules();
        Checkout(run.Workspace, "src/shop");
        Checkout(run.Workspace, "src/api");
        var other = Directory.CreateDirectory(Path.Combine(run.Home, "Documents")).FullName;
        foreach (var dir in new[] { run.Home, other, run.Root })
        {
            var r = Hook("session-start", dir);
            Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
            Assert.Contains($"\nWorkspace {run.Workspace}\n  repos: api, shop\n  tasks: `factory next --workspace \"{run.Workspace}\"`\n", r.Stdout);
            Assert.Contains($"\nWorkspace {ws2}\n  repos: none\n  tasks: `factory next --workspace \"{ws2}\"`\n", r.Stdout);
            foreach (var part in new[] { "`factory work <task>`", "CLAUDE.md", "knowledge/repos/<repo>.md", "`factory notices`" }) Assert.Contains(part, r.Stdout);
            Assert.DoesNotContain("Canary", r.Stdout);
            Assert.DoesNotContain("Notice of", r.Stdout);
            Assert.Equal(Nothing, Hook("notices", dir));
        }
        foreach (var dir in new[] { run.Workspace, Path.Combine(run.Workspace, "knowledge") }) Assert.Equal(Nothing, Hook("session-start", dir));
    }

    [Fact]
    public void The_pointer_leaves_out_a_workspace_that_is_gone()
    {
        FactoryRun.DeleteTree(run.Workspace);
        var text = Hook("session-start", run.Home).Stdout;
        Assert.Contains($"Workspace {ws2}\n", text);
        Assert.DoesNotContain($"Workspace {run.Workspace}\n", text);

        ListWorkspaces(run.Workspace);
        foreach (var name in new[] { "session-start", "notices" }) Assert.Equal(Nothing, Hook(name, run.Home));
    }

    [Fact]
    public void The_repo_list_gives_each_repos_checkout_then_names_the_other_workspaces()
    {
        Rules();
        var shop = Checkout(run.Workspace, "src/shop");
        var away = Checkout(run.Workspace, "elsewhere/api");
        var gone = Checkout(run.Workspace, "src/admin");
        FactoryRun.DeleteTree(gone);
        var doc = Path.Combine(run.Workspace, "knowledge", "repos", "shop.md");
        File.WriteAllText(doc, File.ReadAllText(doc).Replace("footprint: none", "footprint: full"));
        var head = $"Repos of the factory workspace {run.Workspace} and their checkouts. Before working in one, read its repo doc, {Path.Combine(run.Workspace, "knowledge", "repos", "<repo>.md")}.\n\n"
            + $"- api (footprint: none): {away}\n- shop (footprint: full): {shop}\n- admin (footprint: none): no checkout on this machine\n";
        Assert.Equal(new RunResult(0, head, ""), Hook("repos", Src));

        // A repo of ws2 below the folder: that workspace is named, all its repos with it.
        Checkout(ws2, "src/team/web");
        Checkout(ws2, "elsewhere/tool");
        var r = Hook("repos", Src);
        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.StartsWith(head + "\nThis folder also holds repos of other workspaces", r.Stdout);
        Assert.EndsWith($"\nWorkspace {ws2}\n  repos: tool, web\n  tasks: `factory next --workspace \"{ws2}\"`\n", r.Stdout);
        Assert.DoesNotContain("Canary", r.Stdout);
        Assert.DoesNotContain("Notice of", r.Stdout);

        // Below team/ are only ws2's repos, so it is the workspace listed and no other is named.
        r = Hook("repos", Path.Combine(Src, "team"));
        Assert.Contains($"workspace {ws2} and", r.Stdout);
        Assert.DoesNotContain("other workspaces", r.Stdout);
    }

    [Fact]
    public void The_repo_list_is_empty_in_a_repo_a_workspace_and_any_other_folder()
    {
        var shop = Checkout(run.Workspace, "src/shop");
        Assert.NotEqual(Nothing, Hook("repos", Src));
        var other = Directory.CreateDirectory(Path.Combine(run.Home, "Documents")).FullName;
        foreach (var dir in new[] { shop, repo, run.Workspace, run.Home, other }) Assert.Equal(Nothing, Hook("repos", dir));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(400)]
    public void The_repo_list_stays_within_the_output_limit_and_says_what_it_leaves_out(int others)
    {
        void Docs(string ws, int count)
        {
            for (var i = 0; i < count; i++)
                File.WriteAllText(Path.Combine(ws, "knowledge", "repos", $"a-registered-repo-{i:000}.md"), FactoryRun.Doc("type: repo", $"title: Repo {i}", "footprint: none"));
        }
        var shop = Checkout(run.Workspace, "src/shop");
        Checkout(ws2, "src/web");
        Docs(run.Workspace, 400);
        Docs(ws2, others - 1);

        var text = Hook("repos", Src).Stdout;
        Assert.True(text.Length is > 9_000 and <= 10_000, $"{text.Length} characters");
        Assert.Contains($"\n\n- shop (footprint: none): {shop}\n", text); // the checked out ones are first
        var listed = text.Split('\n').Count(l => l.StartsWith("- ") && l.Contains("(footprint: "));
        Assert.Contains($"\n- and {401 - listed} more, one doc each in {Path.Combine(run.Workspace, "knowledge", "repos")}\n", text);
        Assert.Contains($"\nWorkspace {ws2}\n  repos: {(others == 1 ? "web" : $"400, one doc each in {Path.Combine(ws2, "knowledge", "repos")}")}\n", text);
        Assert.Contains($"`factory next --workspace \"{ws2}\"`", text);
    }

    [Fact]
    public void Hooks_never_stop_unrelated_work()
    {
        Rules();
        var noOrigin = Directory.CreateDirectory(Path.Combine(Src, "local")).FullName;
        Git(noOrigin, "init", "-q");
        string[] hooks = ["session-start", "repos", "notices", "guard"];
        foreach (var name in hooks)
        {
            foreach (var dir in new[] { repo, noOrigin })
                Assert.Equal(Nothing, FactoryIn(ws2, [], new JsonObject
                {
                    ["cwd"] = dir,
                    ["tool_input"] = new JsonObject { ["file_path"] = Path.Combine(dir, "openspec", "config.yaml") },
                }.ToJsonString(), "hook", name));
            Assert.Equal(Nothing, FactoryIn(run.Home, [], "not json", "hook", name));
        }

        // A line of the checkout list that is no path.
        File.WriteAllText(CheckoutList, "\tshop\t\n");
        foreach (var name in hooks) Assert.Equal(Nothing, Hook(name, Src));

        File.Delete(CheckoutList);
        ListWorkspaces();
        foreach (var name in hooks)
            foreach (var dir in new[] { Src, run.Home }) Assert.Equal(Nothing, Hook(name, dir));

        var unknown = Hook("nope", Src);
        Assert.Equal((1, "factory: hook: unknown hook nope\n"), (unknown.ExitCode, unknown.Stderr));
    }
}
