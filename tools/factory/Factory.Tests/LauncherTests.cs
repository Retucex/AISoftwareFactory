using Factory.Cli;

namespace Factory.Tests;

/// <summary>
/// The launcher script (Factory.Cli/launcher.sh) under the real /bin/sh, with stand-in releases
/// that print their version and arguments. MachineCommandTests and AdapterTests cover writing it.
/// </summary>
public sealed class LauncherTests : IDisposable
{
    readonly FactoryRun run = new();
    readonly string home, script;

    public LauncherTests()
    {
        home = Path.Combine(run.Root, "my data", "fh"); // a space, as a home folder may have
        script = Path.Combine(FactoryRun.ToolkitDir, "tools", "factory", "Factory.Cli", "launcher.sh");
    }

    public void Dispose() => run.Dispose();

    static bool Skip => !OperatingSystem.IsLinux();

    void Release(string version, int exit = 0)
    {
        var bin = Path.Combine(home, version, "bin", "factory");
        Directory.CreateDirectory(Path.GetDirectoryName(bin)!);
        File.WriteAllText(bin, $"#!/bin/sh\nprintf '%s' '{version}:'\nprintf '[%s]' \"$@\"\nexit {exit}\n");
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(bin, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }

    RunResult Launch(string dir, params string[] args) => run.Sh(script, dir, [("FACTORY_HOME", home)], args);

    string Workspace(string toolkit)
    {
        run.Write("factory.yml", $"kind: personal\n{toolkit}\n");
        run.Write("knowledge/ideas/x.md", "");
        return Path.Combine(run.Workspace, "knowledge", "ideas");
    }

    [Theory]
    [InlineData("toolkit: 0.5.0")]
    [InlineData("toolkit: 0.5.0          # toolkit release this workspace uses")]
    [InlineData("toolkit: \"0.5.0\"")]
    [InlineData("toolkit: '0.5.0' # pinned")]
    public void In_a_workspace_runs_the_release_it_names(string line)
    {
        if (Skip) return;
        Release("0.5.0", exit: 3);
        Release("0.10.0");
        var r = Launch(Workspace(line), "links", "a b", "--json");
        Assert.Equal("0.5.0:[links][a b][--json]", r.Stdout);
        Assert.Equal(3, r.ExitCode);
    }

    [Fact]
    public void Elsewhere_runs_the_newest_release_by_number()
    {
        if (Skip) return;
        foreach (var v in new[] { "0.5.0", "0.10.0", "0.9.9" }) Release(v);
        Release("stores");                                          // a clone's folder beside the releases
        Directory.CreateDirectory(Path.Combine(home, "0.11.0"));    // half an install: nothing to run
        Assert.Equal("0.10.0:[version]", Launch(run.Root, "version").Stdout);
        Assert.Equal("0.10.0:[version]", Launch("/", "version").Stdout);
        Assert.Equal("0.10.0:[next]", Launch(Workspace("stores: []"), "next").Stdout);
    }

    [Fact]
    public void A_version_not_installed_runs_nothing_and_says_how_to_install_it()
    {
        if (Skip) return;
        Release("0.5.0");
        var r = Launch(Workspace("toolkit: 0.11.0"), "next");
        Assert.Equal(1, r.ExitCode);
        Assert.Equal("", r.Stdout);
        Assert.Contains("names toolkit 0.11.0, which is not installed", r.Stderr);
        Assert.Contains("--branch v0.11.0 ", r.Stderr);
        Assert.Contains("tools/factory/bootstrap.sh", r.Stderr);

        r = Launch(Workspace("toolkit: ../../evil"), "next");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("not one: ../../evil", r.Stderr);
    }

    [Fact]
    public void Hooks_run_the_newest_release_and_stay_silent_with_none()
    {
        if (Skip) return;
        var r = Launch(run.Root, "hook", "guard");
        Assert.Equal((0, "", ""), (r.ExitCode, r.Stdout, r.Stderr));
        r = Launch(run.Root, "next");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("no toolkit release is installed", r.Stderr);

        Release("0.5.0");
        Release("0.6.0", exit: 2);
        r = Launch(Workspace("toolkit: 0.5.0"), "hook", "guard");
        Assert.Equal((2, "0.6.0:[hook][guard]"), (r.ExitCode, r.Stdout));
    }

    [Fact]
    public void Path_prints_where_a_toolkit_file_is()
    {
        var r = run.Run("path", "docs/workflow.md");
        Assert.Equal(0, r.ExitCode);
        Assert.Equal(Path.Combine(FactoryRun.ToolkitDir, "docs", "workflow.md"), r.Stdout.Trim());
        Assert.Equal(FactoryRun.ToolkitDir.TrimEnd('/'), run.Run("path").Stdout.Trim().TrimEnd('/'));
        r = run.Run("path", "docs/none.md");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("the toolkit has no docs/none.md", r.Stderr);
        Assert.Equal(1, run.Run("path", "--json").ExitCode);
    }
}
