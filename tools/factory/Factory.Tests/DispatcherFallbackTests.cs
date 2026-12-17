namespace Factory.Tests;

/// <summary>
/// The dispatcher in a checkout with no local build borrows the installed
/// release's binary, and still prefers and staleness-checks a local build.
/// </summary>
public class DispatcherFallbackTests
{
    /// <summary>A fake checkout: the real dispatcher and lockfile, a project file, no build.</summary>
    sealed class Checkout
    {
        public FactoryRun Run { get; } = new();
        public string Dispatcher { get; }
        public string Tools { get; }
        public string FactoryHome => Path.Combine(Run.Root, "factory-home");
        public string ReleaseDir => Path.Combine(FactoryHome, Version);

        static readonly string Version =
            Factory.Cli.Toolkit.Load(FactoryRun.ToolkitDir).Version;

        public Checkout()
        {
            var root = Path.Combine(Run.Root, "checkout");
            Tools = Path.Combine(root, "tools", "factory");
            Directory.CreateDirectory(Path.Combine(Tools, "Factory.Cli"));
            File.Copy(Path.Combine(FactoryRun.ToolkitDir, "factory.lock.yml"), Path.Combine(root, "factory.lock.yml"));
            Dispatcher = Path.Combine(Tools, "factory");
            File.Copy(FactoryRun.Dispatcher, Dispatcher);
            File.WriteAllText(Path.Combine(Tools, "Factory.Cli", "Factory.Cli.csproj"), "<Project />\n");
            File.WriteAllText(Path.Combine(Tools, "Directory.Build.props"), "<Project />\n");
        }

        /// <summary>Writes an executable stub that prints <paramref name="name"/> and its arguments.</summary>
        public static void Stub(string path, string name)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, $"#!/bin/sh\necho {name} \"$@\"\n");
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        /// <summary>
        /// Writes a release at <paramref name="dir"/> whose binary is a stub. With <paramref name="ported"/>,
        /// it is a release from before TASK-40, whose shell dispatcher lists the commands its binary has.
        /// </summary>
        public static void Release(string dir, string name, string? ported = null)
        {
            var tools = Path.Combine(dir, "toolkit", "tools", "factory");
            Stub(Path.Combine(tools, ".build", "factory"), name);
            if (ported is not null) File.WriteAllText(Path.Combine(tools, "factory"), $"#!/bin/sh\nported=\"{ported}\"\n");
        }

        public string LocalBuild => Path.Combine(Tools, ".build", "factory");

        public RunResult Next(string release = "") => Command("next", release);

        public RunResult Command(string cmd, string release = "") => Run.RunDispatcherAt(Dispatcher,
            [("FACTORY_BIN", ""), ("FACTORY_RELEASE", release), ("FACTORY_HOME", FactoryHome)], cmd);
    }

    [Fact]
    public void No_local_build_uses_the_installed_release_and_says_so()
    {
        if (OperatingSystem.IsWindows()) return;
        var c = new Checkout();
        using var _ = c.Run;
        Checkout.Release(c.ReleaseDir, "release");
        var r = c.Next();
        Assert.Equal((0, "release next\n"), (r.ExitCode, r.Stdout));
        Assert.Contains("no local build; using the installed release", r.Stderr);
    }

    [Fact]
    public void FACTORY_RELEASE_names_the_release_to_borrow_from()
    {
        if (OperatingSystem.IsWindows()) return;
        var c = new Checkout();
        using var _ = c.Run;
        var other = Path.Combine(c.Run.Root, "other-release");
        Checkout.Release(other, "other");
        var r = c.Next(release: other);
        Assert.Equal((0, "other next\n"), (r.ExitCode, r.Stdout));
    }

    [Fact]
    public void A_local_build_is_preferred()
    {
        if (OperatingSystem.IsWindows()) return;
        var c = new Checkout();
        using var _ = c.Run;
        Checkout.Release(c.ReleaseDir, "release");
        Checkout.Stub(c.LocalBuild, "local");
        var r = c.Next();
        Assert.Equal((0, "local next\n", ""), (r.ExitCode, r.Stdout, r.Stderr));
    }

    [Fact]
    public void A_stale_local_build_is_still_refused()
    {
        if (OperatingSystem.IsWindows()) return;
        var c = new Checkout();
        using var _ = c.Run;
        Checkout.Release(c.ReleaseDir, "release");
        Checkout.Stub(c.LocalBuild, "local");
        File.SetLastWriteTimeUtc(c.LocalBuild, DateTime.UtcNow.AddHours(-1));
        var r = c.Next();
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("older than its sources", r.Stderr);
    }

    [Fact]
    public void A_stale_local_build_still_runs_env()
    {
        if (OperatingSystem.IsWindows()) return;
        var c = new Checkout();
        using var _ = c.Run;
        Checkout.Stub(c.LocalBuild, "local");
        File.SetLastWriteTimeUtc(c.LocalBuild, DateTime.UtcNow.AddHours(-1));
        var r = c.Command("env");
        Assert.Equal((0, "local env\n"), (r.ExitCode, r.Stdout));
    }

    [Fact]
    public void An_older_release_that_has_the_command_is_used()
    {
        if (OperatingSystem.IsWindows()) return;
        var c = new Checkout();
        using var _ = c.Run;
        Checkout.Release(c.ReleaseDir, "release", ported: " next version ");
        var r = c.Next();
        Assert.Equal((0, "release next\n"), (r.ExitCode, r.Stdout));
    }

    [Fact]
    public void No_build_anywhere_says_how_to_build()
    {
        if (OperatingSystem.IsWindows()) return;
        var c = new Checkout();
        using var _ = c.Run;
        var r = c.Next();
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("not built and no installed release has a binary", r.Stderr);
    }

    [Fact]
    public void An_installed_release_that_predates_the_command_says_to_build()
    {
        if (OperatingSystem.IsWindows()) return;
        var c = new Checkout();
        using var _ = c.Run;
        Checkout.Release(c.ReleaseDir, "release", ported: " index version ");
        var r = c.Next();
        Assert.Equal((1, ""), (r.ExitCode, r.Stdout));
        Assert.Contains("predates next", r.Stderr);
    }
}
