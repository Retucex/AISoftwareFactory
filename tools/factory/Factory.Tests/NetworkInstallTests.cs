using Factory.Cli;

namespace Factory.Tests;

/// <summary>
/// The real install: the lockfile's npm packages and skills, fetched into a throwaway HOME.
/// Needs network, node, npm and git, so it runs only with FACTORY_NETWORK_TESTS=1.
/// Bootstrap's own download of the release binary is checked by the bootstrap workflow.
/// </summary>
public class NetworkInstallTests
{
    static bool Skip => OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("FACTORY_NETWORK_TESTS") != "1";

    [Fact]
    public void Install_fetches_the_pinned_tools_and_doctor_passes()
    {
        if (Skip) return;
        // Install copies the binary into the release, so it must stand alone: the AOT publish.
        var aot = Environment.GetEnvironmentVariable("FACTORY_BIN") is { Length: > 0 } b ? b
            : Path.Combine(FactoryRun.ToolkitDir, "tools", "factory", ".build", "factory");
        Assert.True(File.Exists(aot), $"publish first: dotnet publish tools/factory/Factory.Cli ({aot} missing)");
        using var run = new FactoryRun();
        (string, string)[] env = [("FACTORY_BIN", aot), ("OPENSPEC_TELEMETRY", "0")];
        var rel = Path.Combine(run.Home, ".local", "share", "factory", Toolkit.Load(FactoryRun.ToolkitDir).Version);

        var r = run.RunDispatcherAt(FactoryRun.Dispatcher, env, "install");
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("  ok    mattpocock-skills", r.Stdout);
        r = run.RunDispatcherAt(FactoryRun.Dispatcher, env, "install");
        Assert.Matches(@"backlog .* already installed", r.Stdout);

        r = run.RunDispatcherAt(Path.Combine(rel, "bin", "factory"), [("FACTORY_BIN", "")], "doctor", "--check");
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("factory binary is a local build; sha256 not checked", r.Stdout);
        Assert.Matches(@"^\d+\.\d+", run.RunDispatcherAt(Path.Combine(rel, "bin", "factory"), [("FACTORY_BIN", "")], "version").Stdout);
    }

    [Fact]
    public void Bootstrap_refuses_a_download_with_the_wrong_sha256()
    {
        if (Skip) return;
        using var run = new FactoryRun();
        var c = Path.Combine(run.Root, "bad-lock");
        Directory.CreateDirectory(Path.Combine(c, "tools", "factory"));
        File.WriteAllText(Path.Combine(c, Toolkit.LockFile), System.Text.RegularExpressions.Regex.Replace(
            File.ReadAllText(Path.Combine(FactoryRun.ToolkitDir, Toolkit.LockFile)), @"(?m)^(    sha256: ).*$", "${1}" + new string('0', 64)));
        foreach (var f in new[] { "factory", "bootstrap.sh" })
            File.Copy(Path.Combine(FactoryRun.ToolkitDir, "tools", "factory", f), Path.Combine(c, "tools", "factory", f));
        var r = run.RunDispatcherAt(Path.Combine(c, "tools", "factory", "bootstrap.sh"), []);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("refusing the download", r.Stderr);
    }
}
