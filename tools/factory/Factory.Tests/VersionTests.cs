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
}
