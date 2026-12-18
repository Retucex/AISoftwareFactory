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
    public void Answers_an_unknown_command_with_usage()
    {
        using var f = new FactoryRun();
        var r = f.Run("frobnicate");
        Assert.Equal((2, ""), (r.ExitCode, r.Stdout));
        Assert.StartsWith("factory: unknown command: frobnicate\n", r.Stderr);
        Assert.Contains("factory install", r.Stderr);
    }

    [Theory]
    [InlineData]
    [InlineData("help")]
    [InlineData("--help")]
    public void Help_lists_every_command(params string[] args)
    {
        using var f = new FactoryRun();
        var r = f.Run(args);
        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        foreach (var cmd in new[] { "install", "doctor", "index", "init", "register", "map", "refresh", "adapter", "hook",
                     "links", "next", "notices", "tasks-md", "usage", "view", "env", "version", "help" })
            Assert.Contains($"  factory {cmd}", r.Stdout);
    }

    [Fact]
    public void A_planned_command_says_it_is_not_built()
    {
        using var f = new FactoryRun();
        var r = f.Run("footprint");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("footprint is planned but not built yet", r.Stderr);
    }

    [Fact]
    public void Dispatcher_sends_every_command_to_the_binary()
    {
        if (OperatingSystem.IsWindows()) return; // the checkout shim is POSIX only
        using var f = new FactoryRun();
        var r = f.RunDispatcher("version");
        Assert.Equal((0, Expected + "\n"), (r.ExitCode, r.Stdout));
        r = f.RunDispatcher();
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  factory install", r.Stdout);
    }
}
