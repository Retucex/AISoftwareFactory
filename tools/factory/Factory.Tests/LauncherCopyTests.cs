using Factory.Cli;

namespace Factory.Tests;

/// <summary>
/// The factory binary copied to the launcher's path acts as the launcher (decision-22), as install makes it on
/// Windows. Only the AOT build is one file that can be copied (FACTORY_BIN), so the tests skip otherwise.
/// Stand-in releases are copies of the same binary; `factory path` tells which one ran.
/// </summary>
public sealed class LauncherCopyTests : IDisposable
{
    readonly FactoryRun run = new();
    readonly string home, launcher;

    public LauncherCopyTests()
    {
        home = Path.Combine(run.Root, "my data", "fh");
        launcher = Path.Combine(run.Home, ".local", "bin", OperatingSystem.IsWindows() ? "factory.exe" : "factory");
    }

    public void Dispose() => run.Dispose();

    static bool Skip => !FactoryRun.BinaryIsNative;

    (string, string)[] Env => [("FACTORY_HOME", home)];

    string Release(string version)
    {
        var dir = Path.Combine(home, version);
        var rel = new Release(dir);
        Directory.CreateDirectory(Path.GetDirectoryName(rel.Binary)!);
        File.Copy(FactoryRun.Binary, rel.Binary);
        FactoryRun.MakeExecutable(rel.Binary);
        File.WriteAllText(Path.Combine(rel.ToolkitCopy, Toolkit.LockFile), $"toolkit: {version}\n");
        if (!OperatingSystem.IsWindows()) rel.Link("factory", rel.Binary);
        return rel.ToolkitCopy;
    }

    void Launcher()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(launcher)!);
        File.Copy(FactoryRun.Binary, launcher);
        FactoryRun.MakeExecutable(launcher);
    }

    [Fact]
    public void The_binary_carries_this_launcher_number()
    {
        if (Skip) return;
        Assert.Equal(Factory.Cli.Launcher.OwnExeNumber, Factory.Cli.Launcher.ExeNumber(FactoryRun.Binary));
    }

    [Fact]
    public void The_copy_runs_the_release_the_workspace_names_else_the_newest()
    {
        if (Skip) return;
        var old = Release("0.5.0");
        var newest = Release("0.10.0");
        Launcher();
        run.Write("factory.yml", "kind: personal\ntoolkit: 0.5.0\n");
        var sub = Path.GetDirectoryName(run.Write("knowledge/ideas/x.md", ""))!;

        var r = run.RunAtIn(launcher, sub, Env, "path");
        Assert.Equal((0, old), (r.ExitCode, r.Stdout.Trim()));
        r = run.RunAtIn(launcher, run.Root, Env, "path", "docs/x y.md");   // an argument with a space, and the exit code
        Assert.NotEqual(0, r.ExitCode);
        Assert.Contains($"path: the toolkit has no docs/x y.md ({Path.Combine(newest, "docs", "x y.md")})", r.Stderr);
        Assert.Equal(newest, run.RunAtIn(launcher, run.Root, Env, "path").Stdout.Trim());

        run.Write("factory.yml", "kind: personal\ntoolkit: 0.11.0\n");
        r = run.RunAtIn(launcher, sub, Env, "path");
        Assert.Equal((1, ""), (r.ExitCode, r.Stdout));
        Assert.Contains("names toolkit 0.11.0, which is not installed", r.Stderr);
    }
}
