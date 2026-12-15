using Factory.Cli;

namespace Factory.Tests;

public class VersionTests
{
    static readonly string Expected = Toolkit.Load(FactoryRun.ToolkitDir).Version;

    [Fact]
    public void Prints_the_lockfile_version()
    {
        using var f = new FactoryRun();
        var r = f.Run("version");
        Assert.Equal((0, Expected + "\n", ""), (r.ExitCode, r.Stdout, r.Stderr));
    }

    [Fact]
    public void Rejects_an_unported_command()
    {
        using var f = new FactoryRun();
        var r = f.Run("frobnicate");
        Assert.Equal(2, r.ExitCode);
        Assert.Contains("not a ported command", r.Stderr);
    }

    [Fact]
    public void Dispatcher_sends_a_ported_command_to_the_binary()
    {
        if (OperatingSystem.IsWindows()) return; // the shell dispatcher is POSIX only
        using var f = new FactoryRun();
        var r = f.RunDispatcher("version");
        Assert.Equal((0, Expected + "\n"), (r.ExitCode, r.Stdout));
    }

    [Fact]
    public void Dispatcher_runs_an_unported_command_in_shell()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = new FactoryRun();
        var r = f.RunDispatcher("footprint");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("not built yet", r.Stderr);
    }

    [Fact]
    public void Dispatcher_answers_an_unknown_command_with_usage()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = new FactoryRun();
        var r = f.RunDispatcher("frobnicate");
        Assert.Equal(2, r.ExitCode);
        Assert.Contains("factory install", r.Stderr);
    }

    [Fact]
    public void Dispatcher_prints_env_in_shell_when_no_binary_can()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = new FactoryRun();
        var r = f.RunDispatcherAt(FactoryRun.Dispatcher, [("FACTORY_BIN", Path.Combine(f.Root, "missing"))], "env");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"export PATH=\"{f.Home}/.local/share/factory/{Expected}/bin:$PATH\"", r.Stdout);
    }
}
