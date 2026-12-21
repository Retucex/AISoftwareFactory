using Factory.Cli;

namespace Factory.Tests;

/// <summary>
/// A command that needs backlog or openspec, where neither is on PATH nor in the release: it names the
/// missing version and an install command that works as printed (TASK-171). The tools on PATH are none
/// (<see cref="ToolFreePath"/>), so only the release folder decides.
/// </summary>
public sealed class MissingReleaseTests : RepoTestBase
{
    readonly string version = Toolkit.Load(FactoryRun.ToolkitDir).Version;
    readonly string empty;

    /// <summary>The install command the messages name: the running toolkit's own, by full path.</summary>
    static string Install => Path.Combine(FactoryRun.ToolkitDir, "tools", "factory", "factory") + " install";

    public MissingReleaseTests()
    {
        empty = Directory.CreateDirectory(Path.Combine(run.Root, "empty-home")).FullName;
        Directory.CreateDirectory(Path.Combine(run.Workspace, "backlog"));
        File.WriteAllText(Path.Combine(run.Workspace, "backlog", "config.yml"), "project_name: t\n");
    }


    RunResult In(string home, params string[] args) =>
        run.RunWith(run.Workspace, null, [("FACTORY_HOME", home), ("CALLS", calls), ("FACTORY_TOOLKIT_DIR", FactoryRun.ToolkitDir)], args);

    void AssertNamesInstall(string text)
    {
        Assert.True(text.Contains($"toolkit {version} is not installed"), text);
        Assert.Contains($"toolkit {version} is not installed", text);
        Assert.Contains(Install, text);
        Assert.DoesNotContain("factory env", text);
    }

    [Theory]
    [InlineData("links", "TASK-1")]
    [InlineData("relink", "add-imu")]
    public void Commands_name_the_install_when_the_release_is_missing(params string[] args)
    {
        if (Skip) return;
        // relink needs backlog only once a task's documentation points at the archived change's old folder.
        Directory.CreateDirectory(Path.Combine(run.Workspace, "openspec", "changes", "archive", "2026-12-19-add-imu", "specs", "imu"));
        File.WriteAllText(Path.Combine(run.Workspace, "openspec", "changes", "archive", "2026-12-19-add-imu", "specs", "imu", "spec.md"), "x");
        Directory.CreateDirectory(Path.Combine(run.Workspace, "backlog", "tasks"));
        File.WriteAllText(Path.Combine(run.Workspace, "backlog", "tasks", "T-1 - a.md"),
            "---\nid: T-1\ntitle: a\nstatus: Done\nlabels: [add-imu]\ndependencies: []\ndocumentation:\n  - openspec/changes/add-imu/specs/imu/spec.md\n---\n");
        var r = In(empty, args);
        Assert.NotEqual(0, r.ExitCode);
        AssertNamesInstall(r.Stderr);
        Assert.Contains("backlog", r.Stderr);
    }

    // view refuses to start without a sized terminal, which no test has (ViewCommandTests); it loads its
    // board through WorkLoader.Load, as links does, so the links case above covers its message.

    [Fact]
    public void Index_warns_with_the_install_and_finishes()
    {
        if (Skip) return;
        var r = In(empty, "index");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("links: not checked: ", r.Stdout);
        AssertNamesInstall(r.Stdout);
        Assert.Contains("knowledge/index.md", r.Stdout); // its other checks still ran
    }

    [Fact]
    public void Index_names_openspec_when_only_it_is_missing_from_the_release()
    {
        if (Skip) return;
        File.Delete(Path.Combine(bin, "openspec"));
        Directory.CreateDirectory(Path.Combine(run.Workspace, "openspec"));
        File.WriteAllText(Path.Combine(run.Workspace, "factory.yml"), "kind: personal\ntoolkit: 0.1.1\nstores:\n  - id: ws\n    path: .\n");
        var r = In(factoryHome, "index");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"openspec is missing from toolkit {version}'s release ({bin}); repair the release with: {Install}", r.Stdout);
    }

    [Fact]
    public void Env_fails_on_a_missing_release_and_prints_nothing_to_eval()
    {
        if (Skip) return;
        var r = In(empty, "env");
        Assert.NotEqual(0, r.ExitCode);
        Assert.Equal("", r.Stdout);
        AssertNamesInstall(r.Stderr);
    }

    [Fact]
    public void Env_with_the_release_installed_is_unchanged()
    {
        if (Skip) return;
        var r = In(factoryHome, "env");
        Assert.Equal(0, r.ExitCode);
        var dir = Path.Combine(factoryHome, version);
        Assert.Equal($"export FACTORY_RELEASE=\"{dir}\"\nexport PATH=\"{Path.Combine(dir, "bin")}:$PATH\"\n", r.Stdout);
    }

    [Fact]
    public void Links_finds_backlog_in_the_release_without_env()
    {
        if (Skip) return;
        // PATH has no backlog (ToolFreePath) and factory env never ran: the release's copy answers.
        var r = In(factoryHome, "links", "TASK-1");
        Assert.DoesNotContain("not installed", r.Stderr);
        Assert.Contains("backlog task list --json", File.ReadAllText(calls));
    }
}
