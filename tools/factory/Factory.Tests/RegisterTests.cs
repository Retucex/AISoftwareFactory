using System.Diagnostics;
using Factory.Cli;
using Factory.Cli.Commands;

namespace Factory.Tests;

/// <summary>
/// `factory register` end to end, against stub openspec and backlog scripts in
/// a throwaway release folder (FACTORY_HOME), so no network and no real store.
/// </summary>
public sealed class RegisterTests : IDisposable
{
    readonly FactoryRun run = new();
    readonly string ws2, repo, factoryHome, calls;

    public RegisterTests()
    {
        ws2 = Path.Combine(run.Root, "ws2");
        repo = Path.Combine(run.Root, "TeensyPilot");
        factoryHome = Path.Combine(run.Root, "fh");
        calls = Path.Combine(run.Root, "calls.log");
        foreach (var ws in new[] { run.Workspace, ws2 }) MakeWorkspace(ws);
        Directory.CreateDirectory(repo);
        Git(repo, "init", "-q");
        Git(repo, "remote", "add", "origin", "https://example.com/acme/TeensyPilot.git");

        var bin = Path.Combine(factoryHome, Toolkit.Load(FactoryRun.ToolkitDir).Version, "bin");
        Directory.CreateDirectory(bin);
        // openspec store setup <id> --path <p>: make the store folders; openspec init: make openspec/;
        // the list and validate commands answer an empty board, for the index's link check.
        Stub(Path.Combine(bin, "openspec"), """
            echo "openspec $*" >> "$CALLS"
            if [ "$1 $2" = "list --specs" ]; then echo '{"specs":[]}'; exit 0; fi
            if [ "$1" = list ]; then echo '{"changes":[]}'; exit 0; fi
            if [ "$1" = validate ]; then echo '{"items":[]}'; exit 0; fi
            if [ "$1" = store ]; then mkdir -p "$5/openspec" "$5/.openspec-store"; else mkdir -p openspec; fi
            """);
        Stub(Path.Combine(bin, "backlog"), """
            echo "backlog $*" >> "$CALLS"
            if [ "$1 $2" = "task list" ]; then echo '{"tasks":[]}'; exit 0; fi
            if [ "$1 $2" = "decision list" ]; then echo '{"decisions":[]}'; exit 0; fi
            mkdir -p backlog
            """);
    }

    public void Dispose() => run.Dispose();

    void MakeWorkspace(string ws)
    {
        Directory.CreateDirectory(Path.Combine(ws, "knowledge", "repos"));
        File.WriteAllText(Path.Combine(ws, "factory.yml"), "kind: personal\ntoolkit: 0.1.1\nstores: []   # stores\n");
        Git(ws, "init", "-q");
    }

    void ListWorkspaces(params string[] list)
    {
        var file = Path.Combine(run.Home, ".config", "factory", "workspaces");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllLines(file, list);
    }

    static void Stub(string path, string body)
    {
        File.WriteAllText(path, "#!/bin/sh\n" + body + "\n");
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }

    static string Git(string dir, params string[] args)
    {
        var psi = new ProcessStartInfo("git") { WorkingDirectory = dir, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var stdout = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return stdout;
    }

    // The stub tools are shell scripts, so the end-to-end tests skip on Windows.
    static bool Skip => OperatingSystem.IsWindows();

    RunResult Register(string? stdin, params string[] args) =>
        run.RunWith(run.Root, stdin, [("FACTORY_HOME", factoryHome), ("CALLS", calls)], ["register", .. args]);

    string Read(string root, string rel) => File.ReadAllText(Path.Combine(root, rel));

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
    }

    [Fact]
    public void The_tracker_doc_uses_the_workspace_task_prefix()
    {
        if (Skip) return;
        Directory.CreateDirectory(Path.Combine(run.Workspace, "backlog"));
        File.WriteAllText(Path.Combine(run.Workspace, "backlog", "config.yml"), "project_name: \"pf\"\ntask_prefix: \"pf\"\n");

        var r = Register(null, "--workspace", run.Workspace, repo);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        var tracker = Read(run.Workspace, "targets/teensypilot/agents/issue-tracker.md");
        Assert.Contains("The new ID (`PF-<n>`)", tracker);
        Assert.Contains("Accept `PF-7`, `pf-7` or `7`.", tracker);
        Assert.DoesNotContain("TASK-", tracker);
        Assert.DoesNotContain("<PREFIX>", tracker);
        Assert.DoesNotContain("<prefix>", tracker);
    }

    [Fact]
    public void Full_uses_the_repo_board_prefix_or_the_default()
    {
        if (Skip) return;
        // The workspace's prefix must not leak into a repo with its own board.
        Directory.CreateDirectory(Path.Combine(run.Workspace, "backlog"));
        File.WriteAllText(Path.Combine(run.Workspace, "backlog", "config.yml"), "task_prefix: \"pf\"\n");

        var r = Register(null, "--workspace", run.Workspace, "--footprint", "full", repo);

        Assert.Equal(0, r.ExitCode);
        var tracker = Read(repo, "docs/agents/issue-tracker.md");
        Assert.Contains("Accept `TASK-7`, `task-7` or `7`.", tracker);
        Assert.DoesNotContain("PF-", tracker);
    }

    [Fact]
    public void A_folder_that_is_not_a_git_repo_is_refused()
    {
        if (Skip) return;
        var r = Register(null, "--workspace", run.Workspace, run.Home);

        Assert.Equal(1, r.ExitCode);
        Assert.Contains("is not a git repository", r.Stderr);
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
