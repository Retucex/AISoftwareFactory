using Factory.Cli;
using Factory.Cli.Commands;

namespace Factory.Tests;

/// <summary>
/// `factory register` end to end, against stub openspec and backlog scripts in
/// a throwaway release folder (FACTORY_HOME), so no network and no real store.
/// </summary>
public sealed class RegisterTests : RepoTestBase
{
    [Fact]
    public void None_writes_only_in_the_chosen_workspace()
    {
        if (Skip) return;
        ListWorkspaces(run.Workspace, ws2);

        var r = Register("2\n", repo);

        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"1) {run.Workspace}  (default)", r.Stdout);
        Assert.Contains($"openspec store setup teensypilot --path {Path.Combine(ws2, "targets", "teensypilot")} --no-init-git", File.ReadAllText(calls));
        Assert.Equal("kind: personal\ntoolkit: 0.1.1\nstores:   # stores\n  - id: teensypilot\n    path: targets/teensypilot\n", Read(ws2, "factory.yml"));
        var doc = Read(ws2, "knowledge/repos/teensypilot.md");
        Assert.Contains("title: TeensyPilot\n", doc);
        Assert.Contains("resource: https://example.com/acme/TeensyPilot.git\n", doc);
        Assert.Contains("footprint: none\n", doc);
        Assert.Contains("store: teensypilot\n", doc);
        foreach (var f in new[] { "GLOSSARY.md", "agents/issue-tracker.md", "agents/triage-labels.md", "agents/domain.md", "agents/standards.md" })
            Assert.True(File.Exists(Path.Combine(ws2, "targets", "teensypilot", f)), f);
        var tracker = Read(ws2, "targets/teensypilot/agents/issue-tracker.md");
        Assert.DoesNotContain("<!--", tracker);
        Assert.DoesNotContain("<workspace>", tracker);
        Assert.DoesNotContain("<repo>", tracker);
        Assert.Contains("Its task IDs stay on this board", tracker);
        Assert.Contains("Work that is not `teensypilot`'s alone goes on the workspace's own board, two folders up, as `TASK-<n>`", tracker);
        Assert.Contains($"live in Backlog.md in `{Path.Combine(ws2, "targets", "teensypilot")}`, a board of its own", tracker);
        AssertTaskTemplate(tracker);
        // The board has the repo's short, and is made after OpenSpec, which wants an empty folder.
        Assert.Equal("task_prefix: \"tp\"\n", Read(ws2, "targets/teensypilot/backlog/config.yml"));
        Assert.Contains("ok    targets/teensypilot/backlog/ (task IDs TP-1, -2, ...)", r.Stdout);
        Assert.Contains("The new ID (`TP-<n>`)", tracker);
        Assert.DoesNotContain("{{", Read(ws2, "targets/teensypilot/agents/domain.md"));
        // Their renders are recorded, the base of factory refresh's merge.
        var rendered = Read(ws2, ".factory/rendered").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(4, rendered.Length);
        Assert.All(rendered, l => Assert.Matches(@"^[0-9a-f]{40,64} targets/teensypilot/agents/[a-z-]+\.md$", l));
        Assert.True(File.Exists(Path.Combine(ws2, "knowledge", "index.md")));
        // The product repo: nothing new but an exclude entry.
        Assert.Equal("", Git(repo, "status", "--porcelain", "--ignored"));
        Assert.Contains(".groma\n", Read(repo, ".git/info/exclude"));
        Assert.False(File.Exists(Path.Combine(run.Workspace, "knowledge", "repos", "teensypilot.md")));
        // No groma in the release: no map, and the way to make one later.
        Assert.Contains("groma is not installed, so the repo has no map; once it is (factory install), run: factory map teensypilot", r.Stdout);
        Assert.False(Directory.Exists(Path.Combine(ws2, "targets", "teensypilot", "groma")));
    }

    [Fact]
    public void None_sets_up_and_scans_the_map_in_the_workspace()
    {
        if (Skip) return;
        StubGroma();

        var r = Register(null, "--workspace", run.Workspace, repo);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        var map = Path.Combine(run.Workspace, "targets", "teensypilot", "groma");
        Assert.Equal(map, new FileInfo(Path.Combine(repo, ".groma")).LinkTarget);
        Assert.Equal(
            ["groma init TeensyPilot --directory .groma", "groma scanner discover --json", "groma plugin add " + CSharpPin, "groma scan"],
            GromaCalls().Where(c => !c.StartsWith("groma plugin list")));
        Assert.Equal($"csharp {CSharpPin}\n", Read(map, "plugins"));
        Assert.Contains($"ok    map: scanner {CSharpPin}", r.Stdout);
        Assert.DoesNotContain("\nmap:", Read(run.Workspace, "knowledge/repos/teensypilot.md"));
        Assert.Contains("ok    map: scanned (created 2, refreshed 0, matched 0)", r.Stdout);
        // groma's background updates would move the scanner off the pin (decision-15).
        Assert.Contains("\"automaticUpdates\": false", Read(map, "config.json"));
        Assert.Contains("\"webHost\": \"127.0.0.1\"", Read(map, "config.json"));
        // groma's AGENTS.md is gone and the link is excluded: the repo shows no change.
        Assert.False(File.Exists(Path.Combine(repo, "AGENTS.md")));
        Assert.Equal("", Git(repo, "status", "--porcelain"));
    }

    [Fact]
    public void No_map_at_none_leaves_the_repo_untouched()
    {
        if (Skip) return;
        StubGroma();
        File.WriteAllText(Path.Combine(repo, "main.c"), "int main() {}\n");
        Git(repo, "add", "main.c");
        Commit(repo);
        var before = Snapshot(repo);

        var r = Register(null, "--workspace", run.Workspace, "--no-map", repo);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Equal(before, Snapshot(repo));
        Assert.Empty(GromaCalls());
        Assert.False(Directory.Exists(Path.Combine(run.Workspace, "targets", "teensypilot", "groma")));
        Assert.Contains("\nmap: none\n", Read(run.Workspace, "knowledge/repos/teensypilot.md"));
        Assert.Contains("ok    map: left out (--no-map); to get one later, run: factory map teensypilot", r.Stdout);
    }

    [Theory]
    [InlineData("specs")]
    [InlineData("full")]
    public void No_map_in_the_repo_leaves_only_the_map_out(string footprint)
    {
        if (Skip) return;
        StubGroma();

        var r = Register(null, "--workspace", run.Workspace, "--footprint", footprint, "--no-map", repo);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Empty(GromaCalls());
        Assert.False(Directory.Exists(Path.Combine(repo, "groma")));
        Assert.True(File.Exists(Path.Combine(repo, "GLOSSARY.md")));
        Assert.Contains("\nmap: none\n", Read(run.Workspace, "knowledge/repos/teensypilot.md"));
    }

    [Fact]
    public void A_scanner_the_lockfile_does_not_pin_is_named_and_not_added()
    {
        if (Skip) return;
        StubGroma();

        var r = Register(null, "--workspace", run.Workspace, repo);

        Assert.Contains("warn  map: groma recommends @groma/scanner-plankalkul, which the lockfile does not pin: not added", r.Stdout);
        Assert.DoesNotContain(GromaCalls(), c => c.StartsWith("groma plugin add") && c.Contains("plankalkul"));
    }

    // groma init adds its block to CLAUDE.md when the repo has one, else to AGENTS.md.
    [Theory]
    [InlineData("AGENTS.md")]
    [InlineData("CLAUDE.md")]
    public void None_restores_a_tracked_instructions_file(string file)
    {
        if (Skip) return;
        StubGroma();
        File.WriteAllText(Path.Combine(repo, file), "# Ours\n");
        Git(repo, "add", file);
        Commit(repo);

        var r = Register(null, "--workspace", run.Workspace, repo);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Equal("# Ours\n", Read(repo, file));
        Assert.Equal("", Git(repo, "status", "--porcelain"));
    }

    [Fact]
    public void A_scanner_error_is_passed_on_and_register_succeeds()
    {
        if (Skip) return;
        StubGroma();

        var r = RegisterWith([("GROMA_SCAN_ERROR", "cpp: cpp: shared/frame.h:45:39: unsupported or invalid C++ syntax. (saved scanner data kept)")],
            null, "--workspace", run.Workspace, repo);

        Assert.Equal(0, r.ExitCode);
        Assert.Contains("warn  map: cpp: cpp: shared/frame.h:45:39: unsupported", r.Stdout);
        Assert.Contains("scanner cpp failed, so it added nothing; to skip a file it cannot read, add it to that scanner's exclude list in", r.Stdout);
    }

    [Fact]
    public void A_scanner_the_scan_moves_is_set_back_to_the_pin()
    {
        if (Skip) return;
        StubGroma();

        var r = RegisterWith([("GROMA_DRIFT", "csharp @groma/scanner-csharp@9.9.9")], null, "--workspace", run.Workspace, repo);

        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"warn  map: the scan moved scanner csharp to @groma/scanner-csharp@9.9.9; set back to {CSharpPin}", r.Stdout);
        Assert.Contains("groma plugin update csharp " + CSharpPin, GromaCalls());
        Assert.Equal($"csharp {CSharpPin}\n", Read(Path.Combine(run.Workspace, "targets", "teensypilot", "groma"), "plugins"));
    }

    [Fact]
    public void Specs_sets_up_the_map_in_the_repo_and_keeps_AGENTS_md()
    {
        if (Skip) return;
        StubGroma();

        var r = Register(null, "--workspace", run.Workspace, "--footprint", "specs", repo);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("groma init TeensyPilot --directory groma", GromaCalls());
        Assert.True(File.Exists(Path.Combine(repo, "groma", "project.md")));
        Assert.False(Path.Exists(Path.Combine(repo, ".groma")));
        Assert.Contains("groma:start", Read(repo, "AGENTS.md"));
    }

    [Fact]
    public void An_existing_map_in_the_repo_is_kept()
    {
        if (Skip) return;
        StubGroma();
        Directory.CreateDirectory(Path.Combine(repo, "groma"));
        File.WriteAllText(Path.Combine(repo, "groma", "project.md"), "---\n");

        var r = Register(null, "--workspace", run.Workspace, "--footprint", "full", repo);

        Assert.Equal(0, r.ExitCode);
        Assert.Contains("map: groma/ in the repo already there, kept; factory map teensypilot rescans it", r.Stdout);
        Assert.DoesNotContain(GromaCalls(), c => c.StartsWith("groma init") || c.StartsWith("groma scan"));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData(null)]
    public void Enter_or_yes_takes_the_default_workspace(string? stdin)
    {
        if (Skip) return;
        ListWorkspaces(run.Workspace, ws2);

        var r = stdin is null ? Register(null, "--yes", repo) : Register(stdin, repo);

        Assert.Equal(0, r.ExitCode);
        Assert.True(File.Exists(Path.Combine(run.Workspace, "knowledge", "repos", "teensypilot.md")));
    }

    [Fact]
    public void No_answer_is_refused()
    {
        if (Skip) return;
        ListWorkspaces(run.Workspace);

        var r = Register(null, repo);

        Assert.Equal(1, r.ExitCode);
        Assert.Contains("no answer; pass --workspace DIR, or --yes", r.Stderr);
        Assert.False(File.Exists(calls));
    }

    [Fact]
    public void No_workspace_on_the_machine_points_at_init()
    {
        if (Skip) return;
        var r = Register(null, "--yes", repo);

        Assert.Equal(1, r.ExitCode);
        Assert.Contains("run factory init <folder>", r.Stderr);
    }

    [Fact]
    public void A_repo_registered_in_another_workspace_is_refused()
    {
        if (Skip) return;
        ListWorkspaces(run.Workspace, ws2);
        Assert.Equal(0, Register(null, "--workspace", ws2, repo).ExitCode);

        var r = Register(null, "--yes", "--name", "other", repo);

        Assert.Equal(1, r.ExitCode);
        Assert.Contains($"already registered in {ws2} (knowledge/repos/teensypilot.md)", r.Stderr);
    }

    [Fact]
    public void Specs_writes_the_factory_files_in_the_repo()
    {
        if (Skip) return;
        var r = Register(null, "--workspace", run.Workspace, "--footprint", "specs", repo);

        Assert.Equal(0, r.ExitCode);
        Assert.Contains("openspec init --tools none --no-animation .", File.ReadAllText(calls));
        foreach (var f in new[] { "GLOSSARY.md", "docs/agents/triage-labels.md", "docs/agents/domain.md", "docs/agents/standards.md" })
            Assert.True(File.Exists(Path.Combine(repo, f)), f);
        Assert.False(File.Exists(Path.Combine(repo, "docs", "agents", "issue-tracker.md")));
        var doc = Read(run.Workspace, "knowledge/repos/teensypilot.md");
        Assert.Contains("footprint: specs\n", doc);
        Assert.DoesNotContain("store:", doc);
        Assert.Equal("kind: personal\ntoolkit: 0.1.1\nstores: []   # stores\n", Read(run.Workspace, "factory.yml"));
        var domain = Read(repo, "docs/agents/domain.md");
        Assert.Contains("A decision goes on this repo's board: `backlog decision create`, run from `targets/teensypilot/` in the workspace", domain);
        // The board stays out of the repo.
        Assert.Equal("task_prefix: \"tp\"\n", Read(run.Workspace, "targets/teensypilot/backlog/config.yml"));
        Assert.False(Directory.Exists(Path.Combine(repo, "backlog")));
        Assert.DoesNotContain(run.Root, domain);
        Assert.DoesNotContain("{{", domain);
    }

    [Fact]
    public void Full_also_gives_the_repo_its_own_board()
    {
        if (Skip) return;
        var r = Register(null, "--workspace", run.Workspace, "--footprint", "full", repo);

        Assert.Equal(0, r.ExitCode);
        Assert.Contains("backlog init TeensyPilot --defaults", File.ReadAllText(calls));
        var tracker = Read(repo, "docs/agents/issue-tracker.md");
        Assert.Contains("live in Backlog.md in this repo", tracker);
        Assert.DoesNotContain(run.Workspace, tracker);
        Assert.DoesNotContain("<workspace>", tracker);
        AssertTaskTemplate(tracker);
        Assert.Equal("task_prefix: \"tp\"\n", Read(repo, "backlog/config.yml"));
        Assert.False(Directory.Exists(Path.Combine(run.Workspace, "targets")));
        Assert.DoesNotContain("`global`", tracker); // every task on this board is the repo's
        var domain = Read(repo, "docs/agents/domain.md");
        Assert.Contains("`backlog decision list --plain`", domain);
        Assert.Contains("A decision goes on this repo's board", domain);
        Assert.DoesNotContain("docs/adr", domain);
        Assert.DoesNotContain("{{", domain);
    }

    // GitHub is the first team tracker; register knows it only by its template (change github-issues-bridge).
    [Fact]
    public void A_team_tracker_at_none_gets_its_doc_and_is_recorded()
    {
        if (Skip) return;
        Git(repo, "remote", "set-url", "origin", "git@github.com:Acme/TeensyPilot.git");

        var r = Register(null, "--workspace", run.Workspace, "--tracker", "github", repo);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("Issue tracker: github, issues in github.com/Acme/TeensyPilot", r.Stdout);
        var tracker = Read(run.Workspace, "targets/teensypilot/agents/issue-tracker.md");
        Assert.StartsWith("# Issue tracker: GitHub Issues\n", tracker);
        AssertGitHubDoc(tracker, "github.com/Acme/TeensyPilot");
        Assert.Contains($"in `{Path.Combine(run.Workspace, "targets", "teensypilot")}`, its folder in the factory workspace", tracker);
        Assert.Contains("Given a task (`TP-7` or `tp-7`)", tracker);
        var doc = Read(run.Workspace, "knowledge/repos/teensypilot.md");
        Assert.Contains("\ntracker: github\ntracker_project: github.com/Acme/TeensyPilot\n", doc);
        Assert.Contains("the team's issue tracker (`github`, `github.com/Acme/TeensyPilot`) owns the status", doc);
        Assert.Equal("", Git(repo, "status", "--porcelain", "--ignored"));
    }

    [Fact]
    public void A_team_tracker_at_specs_goes_in_the_repo_without_this_machines_paths()
    {
        if (Skip) return;
        var r = Register(null, "--workspace", run.Workspace, "--footprint", "specs", "--tracker", "github",
            "--tracker-project", "github.com/upstream/api", repo);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        var tracker = Read(repo, "docs/agents/issue-tracker.md");
        AssertGitHubDoc(tracker, "github.com/upstream/api");
        Assert.DoesNotContain(run.Root, tracker);
        Assert.Contains("in `targets/teensypilot/` of the factory workspace that registers this repo", tracker);
        Assert.Contains("tracker_project: github.com/upstream/api\n", Read(run.Workspace, "knowledge/repos/teensypilot.md"));
    }

    /// <summary>The GitHub doc's command for each operation, the link to the issue, the closing keyword and the fast-lane test.</summary>
    static void AssertGitHubDoc(string tracker, string project)
    {
        Assert.Contains("Work that is not `teensypilot`'s alone goes on the workspace's own board", tracker);
        foreach (var command in new[] { "issue create", "issue list", "issue view <n>", "issue comment <n>", "issue close <n>", "issue edit <n>" })
            Assert.Contains($"gh {command} --repo {project} ", tracker);
        Assert.Contains($"gh issue edit <n> --repo {project} --add-label", tracker);
        Assert.Contains("-l ready-for-agent --ref <issue URL>", tracker);
        Assert.Contains("a working copy carries only `ready-for-agent` or `ready-for-human`", tracker);
        Assert.Contains("`Fixes #<n>`", tracker);
        Assert.Contains("apply the fast-lane test", tracker);
        Assert.Contains("`factory issue <url>`", tracker);
        foreach (var left in new[] { "<!--", "<workspace>", "<repo>", "<project>", "<PREFIX>", "<prefix>" })
            Assert.DoesNotContain(left, tracker);
    }

    [Fact]
    public void Backlog_is_the_default_tracker_and_records_no_key()
    {
        if (Skip) return;
        var r = Register(null, "--workspace", run.Workspace, "--tracker", "backlog", repo);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.StartsWith("# Issue tracker: Backlog.md\n", Read(run.Workspace, "targets/teensypilot/agents/issue-tracker.md"));
        Assert.DoesNotContain("tracker", Read(run.Workspace, "knowledge/repos/teensypilot.md").Split("---")[1]);
    }

    [Theory]
    [InlineData("no tracker trello; this toolkit has: backlog, github", "--tracker", "trello")]
    [InlineData("no tracker ../agents/domain; this toolkit has", "--tracker", "../agents/domain")]
    [InlineData("at footprint full the repo's own backlog/ owns status", "--tracker", "github", "--footprint", "full")]
    [InlineData("'github.com/a/b;id' cannot be the project", "--tracker", "github", "--tracker-project", "github.com/a/b;id")]
    [InlineData("cannot be the project", "--tracker", "github", "--tracker-project", "--web/a")]
    [InlineData("--tracker-project needs --tracker", "--tracker-project", "github.com/a/b")]
    public void A_tracker_it_cannot_use_is_refused_before_anything_is_written(string message, params string[] args)
    {
        if (Skip) return;
        var r = Register(null, ["--workspace", run.Workspace, .. args, repo]);

        Assert.Equal(1, r.ExitCode);
        Assert.Contains(message, r.Stderr);
        Assert.False(File.Exists(calls));
        Assert.False(Directory.Exists(Path.Combine(run.Workspace, "targets")));
    }

    [Fact]
    public void A_team_tracker_without_an_origin_asks_for_its_project()
    {
        if (Skip) return;
        Git(repo, "remote", "remove", "origin");

        var r = Register(null, "--workspace", run.Workspace, "--tracker", "github", repo);

        Assert.Equal(1, r.ExitCode);
        Assert.Contains("no project for the github issues; give --tracker-project", r.Stderr);
        Assert.False(File.Exists(calls));
    }

    /// <summary>The tracker doc names the task template, and its create command stands without the toolkit (change task-template).</summary>
    static void AssertTaskTemplate(string tracker)
    {
        Assert.Contains("the toolkit's `templates/task.md`", tracker);
        Assert.Contains("`backlog task create \"<title>\" -d \"<body>\" --plain`", tracker);
        Assert.Contains("Add `--ac \"<criterion>\"` once per acceptance criterion", tracker);
    }

    [Fact]
    public void A_stub_that_cannot_start_is_named()
    {
        if (OperatingSystem.IsWindows()) return;
        Directory.CreateDirectory(Path.Combine(run.Workspace, "backlog"));
        File.WriteAllText(Path.Combine(run.Workspace, "backlog", "config.yml"), "project_name: \"pf\"\ntask_prefix: \"pf\"\n");
        var stub = Path.Combine(bin, "backlog");
        File.SetUnixFileMode(stub, UnixFileMode.UserRead);

        var r = Register(null, "--workspace", run.Workspace, repo);

        Assert.NotEqual(0, r.ExitCode);
        Assert.Contains($"cannot start {stub}", r.Stdout + r.Stderr);
    }

    /// <summary>A registered repo with a board of <paramref name="prefix"/> in targets/, or none when null.</summary>
    void Registered(string id, string? prefix, string? origin = null)
    {
        run.Write($"knowledge/repos/{id}.md", FactoryRun.Doc("type: repo", $"title: {id}", "description: A repo.", "status: active", $"resource: {origin ?? $"https://example.com/acme/{id}.git"}", "footprint: none"));
        if (prefix is not null) Board(Path.Combine(run.Workspace, "targets", id), prefix);
    }

    static void Board(string dir, string prefix)
    {
        Directory.CreateDirectory(Path.Combine(dir, "backlog"));
        File.WriteAllText(Path.Combine(dir, "backlog", "config.yml"), $"task_prefix: \"{prefix}\"\n");
    }

    [Theory]
    [InlineData("none")]
    [InlineData("specs")]
    [InlineData("full")]
    public void Prefix_sets_the_short(string footprint)
    {
        if (Skip) return;
        var r = Register(null, "--workspace", run.Workspace, "--footprint", footprint, "--prefix", "teens", repo);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("(task IDs TEENS-1, -2, ...)", r.Stdout);
        Assert.Equal("task_prefix: \"teens\"\n", Read(footprint == "full" ? repo : Path.Combine(run.Workspace, "targets", "teensypilot"), "backlog/config.yml"));
    }

    [Theory]
    [InlineData("at most 5 letters", "TEENSY")]
    [InlineData("'T2' cannot be a short", "t2")]
    [InlineData("cannot be a short", "")]
    [InlineData("TASK is reserved", "task")]
    [InlineData("DOC is reserved", "Doc")]
    [InlineData("other has the short OTH; give teensypilot another with --prefix", "oth")]
    [InlineData("the workspace's board has the short WS", "ws")]
    public void A_short_that_is_not_allowed_or_taken_writes_nothing(string message, string prefix)
    {
        if (Skip) return;
        Registered("other", "oth");
        Board(run.Workspace, "ws");
        var before = Snapshot(run.Root);

        var r = Register(null, "--workspace", run.Workspace, "--prefix", prefix, repo);

        Assert.Equal((1, ""), (r.ExitCode, r.Stdout));
        Assert.Contains(message, r.Stderr);
        Assert.Contains("--prefix", r.Stderr);
        Assert.Equal(before, Snapshot(run.Root));
    }

    [Fact]
    public void A_default_short_that_is_taken_names_its_repo_and_the_option()
    {
        if (Skip) return;
        Registered("test-platform", "TP");
        var before = Snapshot(run.Root);

        var r = Register(null, "--workspace", run.Workspace, repo);

        Assert.Equal((1, ""), (r.ExitCode, r.Stdout));
        Assert.Equal("factory: register: test-platform has the short TP; give teensypilot one with --prefix, 1 to 5 letters\n", r.Stderr);
        Assert.Equal(before, Snapshot(run.Root));
    }

    [Fact]
    public void A_board_the_repo_has_keeps_its_prefix_whatever_its_length()
    {
        if (Skip) return;
        Board(run.Workspace, "ws");
        Board(repo, "PLATFORM");

        var refused = Register(null, "--workspace", run.Workspace, "--footprint", "full", "--prefix", "TP", repo);
        Assert.Equal(1, refused.ExitCode);
        Assert.Contains("keeps its prefix PLATFORM; leave --prefix out", refused.Stderr);

        var r = Register(null, "--workspace", run.Workspace, "--footprint", "full", repo);
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("product repo: backlog/ already there, kept (task IDs PLATFORM-1, -2, ...)", r.Stdout);
        var tracker = Read(repo, "docs/agents/issue-tracker.md");
        Assert.Contains("Accept `PLATFORM-7`, `platform-7` or `7`.", tracker);
        Assert.DoesNotContain("WS-", tracker);
    }

    [Fact]
    public void Prefix_gives_a_registered_repo_the_board_it_lacks_and_changes_nothing_else()
    {
        if (Skip) return;
        ListWorkspaces(run.Workspace);
        Registered("teensypilot", null, "git@example.com:acme/TeensyPilot.git");
        var before = Snapshot(run.Workspace);
        var repoBefore = Snapshot(repo);

        var r = Register(null, "--prefix", "API", repo);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("ok    targets/teensypilot/backlog/ (task IDs API-1, -2, ...)", r.Stdout);
        var board = Path.Combine(run.Workspace, "targets", "teensypilot");
        Assert.Equal("task_prefix: \"api\"\n", Read(board, "backlog/config.yml"));
        Assert.Equal(repoBefore, Snapshot(repo));

        var again = Register(null, "--prefix", "TP", repo);
        Assert.Equal(1, again.ExitCode);
        Assert.Contains("has a board", again.Stderr);
        Assert.Contains("which keeps its prefix API", again.Stderr);

        Directory.Delete(Path.Combine(run.Workspace, "targets"), true);
        Assert.Equal(before, Snapshot(run.Workspace));
    }

    [Theory]
    [InlineData("TeensyPilot", "TP")]
    [InlineData("test-platform", "TP")]
    [InlineData("firmware", "FIRMW")]
    [InlineData("api", "API")]
    [InlineData("web2app", "WA")]
    [InlineData("HTTPServer", "HTTPS")]
    [InlineData("a-b-c-d-e-f", "ABCDE")]
    [InlineData("42", "")]
    public void The_default_short_is_the_initials_or_the_first_letters(string name, string expected) => Assert.Equal(expected, Shorts.Default(name));

    [Fact]
    public void A_folder_that_is_not_a_git_repo_is_refused()
    {
        if (Skip) return;
        var r = Register(null, "--workspace", run.Workspace, run.Home);

        Assert.Equal(1, r.ExitCode);
        Assert.Contains("is not a git repository", r.Stderr);
    }

    // The register spec's "Reserved name".
    [Fact]
    public void The_name_global_is_refused_and_another_is_taken()
    {
        if (Skip) return;
        var folder = Path.Combine(run.Root, "Global");
        Directory.Move(repo, folder);
        var before = Snapshot(run.Root);

        var r = Register(null, "--workspace", run.Workspace, folder);
        Assert.Equal((1, ""), (r.ExitCode, r.Stdout));
        Assert.Equal("factory: register: the name global is reserved: it marks work that belongs to no repo; pass --name\n", r.Stderr);
        Assert.Equal(before, Snapshot(run.Root));
        Assert.Equal(1, Register(null, "--workspace", run.Workspace, "--name", "global", folder).ExitCode);

        Assert.Equal(0, Register(null, "--workspace", run.Workspace, "--name", "global-app", folder).ExitCode);
        Assert.True(File.Exists(Path.Combine(run.Workspace, "knowledge", "repos", "global-app.md")));
    }

    [Theory]
    [InlineData("TeensyPilot", "teensypilot")]
    [InlineData("My_Repo.v2", "my-repo-v2")]
    [InlineData("--odd--", "odd")]
    public void Slug_is_lowercase_kebab_case(string name, string slug) => Assert.Equal(slug, RegisterCommand.Slug(name));

    [Fact]
    public void AddStore_appends_to_an_existing_list()
    {
        var file = Path.Combine(run.Root, "factory.yml");
        File.WriteAllText(file, "kind: team\nstores:\n  - id: team\n    path: .   # own\ntoolkit: 0.1.1\n");

        RegisterCommand.AddStore(file, "api", "targets/api");

        Assert.Equal("kind: team\nstores:\n  - id: team\n    path: .   # own\n  - id: api\n    path: targets/api\ntoolkit: 0.1.1\n", File.ReadAllText(file));
    }
}
