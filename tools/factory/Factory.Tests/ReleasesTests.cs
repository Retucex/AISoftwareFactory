using Factory.Cli;

namespace Factory.Tests;

/// <summary>
/// `factory releases [--remove]` end to end, with stand-in releases. Every run has FACTORY_HOME, HOME
/// and the toolkit inside the test's own temporary folder: this command deletes folders.
/// </summary>
public sealed class ReleasesTests : IDisposable
{
    const string Own = "0.9.0";
    readonly FactoryRun run = new();
    readonly string home, toolkit, outside;

    public ReleasesTests()
    {
        home = Path.Combine(run.Root, "my data", "fh"); // a space, as a home folder may have
        toolkit = Path.Combine(run.Root, "toolkit");
        outside = Path.Combine(run.Root, "outside");
        Directory.CreateDirectory(home);
        Directory.CreateDirectory(toolkit);
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "keep.txt"), new string('x', 5_000_000));
        File.WriteAllText(Path.Combine(toolkit, Toolkit.LockFile), $"toolkit: {Own}\n");
    }

    public void Dispose() => run.Dispose();

    static bool Skip => OperatingSystem.IsWindows();
    static bool SkipTerminal => Skip || !FactoryRun.HasTerminal;

    /// <summary>
    /// A release of 2 MB that the launcher can run, with a link out of it; one already there is kept, as where
    /// there is no terminal (macOS) a test's removals do not happen.
    /// </summary>
    string Release(string version)
    {
        var dir = Path.Combine(home, version);
        if (Directory.Exists(dir)) return dir;
        Directory.CreateDirectory(Path.Combine(dir, "bin"));
        Directory.CreateDirectory(Path.Combine(dir, "toolkit"));
        File.WriteAllText(Path.Combine(dir, "toolkit", Toolkit.LockFile), $"toolkit: {version}\n");
        File.WriteAllText(Path.Combine(dir, "toolkit", "data"), new string('x', 2_000_000));
        var bin = Path.Combine(dir, "bin", "factory");
        File.WriteAllText(bin, "#!/bin/sh\n");
        FactoryRun.MakeExecutable(bin);
        File.CreateSymbolicLink(Path.Combine(dir, "out"), outside);
        File.CreateSymbolicLink(Path.Combine(dir, "out.txt"), Path.Combine(outside, "keep.txt"));
        return dir;
    }

    string HomeFile(string path, string text)
    {
        var file = Path.Combine(run.Home, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
        return file;
    }

    string WorkspaceNaming(string name, string config)
    {
        var dir = Path.Combine(run.Root, name);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "factory.yml"), config);
        return dir;
    }

    string List(params string[] workspaces) => HomeFile(".config/factory/workspaces", string.Join('\n', workspaces) + "\n");

    (string, string)[] Env => [("FACTORY_HOME", home), ("FACTORY_TOOLKIT_DIR", toolkit)];

    RunResult Releases(params string[] args) => run.RunWith(run.Root, null, Env, ["releases", .. args]);

    RunResult Remove(string typed) => run.RunInTerminal(typed, Env, "releases", "--remove");

    /// <summary>The list's lines about one release: its own and the indented ones after it.</summary>
    static string Entry(RunResult r, string version)
    {
        var lines = r.Stdout.Split('\n');
        var at = Array.FindIndex(lines, l => l.StartsWith($"  {version} ", StringComparison.Ordinal));
        Assert.True(at >= 0, $"{version} is not listed:\n{r.Stdout}{r.Stderr}");
        return string.Join('\n', lines.Skip(at + 1).TakeWhile(l => l.StartsWith("     ", StringComparison.Ordinal)).Prepend(lines[at]));
    }

    void AssertInUse(string version, string why)
    {
        var r = Releases();
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("in use", Entry(r, version));
        Assert.Contains(why, Entry(r, version));
        if (!FactoryRun.HasTerminal) return;
        r = Remove("y\ny\ny\ny\n");
        Assert.DoesNotContain($"Remove {version}", r.Stdout);
        Assert.True(Directory.Exists(Path.Combine(home, version)));
        Assert.False(Directory.Exists(Path.Combine(home, "0.1.0"))); // the unused one beside it did go
    }

    [Fact]
    public void Lists_each_release_newest_first_with_its_size_and_workspaces()
    {
        if (Skip) return;
        foreach (var v in new[] { "0.4.0", Own, "0.10.0", "0.2.0" }) Release(v);
        Directory.CreateDirectory(Path.Combine(home, "stores", "acme"));
        var a = WorkspaceNaming("ws a", "toolkit: 0.4.0   # pinned\n");
        var b = WorkspaceNaming("ws-b", "toolkit: \"0.4.0\"\n");
        List(a, b);
        var r = Releases();
        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.Equal(["0.10.0", Own, "0.4.0", "0.2.0"],
            r.Stdout.Split('\n').Where(l => l.StartsWith("  ", StringComparison.Ordinal) && l.Length > 2 && char.IsAsciiDigit(l[2])).Select(l => l.Trim().Split(' ')[0]));
        Assert.Contains("2 MB", Entry(r, "0.4.0")); // not the 5 MB its links point at
        Assert.Contains($"workspace {a}", Entry(r, "0.4.0"));
        Assert.Contains($"workspace {b}", Entry(r, "0.4.0"));
        Assert.Contains("unused", Entry(r, "0.2.0"));
        Assert.DoesNotContain("stores", r.Stdout);
        Assert.Contains("factory releases --remove", r.Stdout);
        Assert.True(Directory.Exists(Path.Combine(home, "0.2.0")));
        Assert.Equal(1, Releases("--yes").ExitCode);
        Assert.Equal(1, Releases("--remove", "--yes").ExitCode);
    }

    [Fact]
    public void No_release_installed_is_no_error()
    {
        if (Skip) return;
        var r = Releases();
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("No toolkit release", r.Stdout);
        Directory.Delete(home);
        Assert.Equal(0, Releases().ExitCode);
    }

    [Fact]
    public void Removes_only_what_the_person_agrees_to_and_follows_no_link_out()
    {
        if (SkipTerminal) return;
        foreach (var v in new[] { Own, "0.3.0", "0.2.0", "0.1.0" }) Release(v);
        List(WorkspaceNaming("ws", $"toolkit: {Own}\n"));
        var r = Remove("n\ny\n"); // and no answer for 0.1.0
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("Remove 0.3.0 (2 MB)? [y/N]", r.Stdout);
        Assert.Contains("  ok    removed 0.2.0", r.Stdout);
        Assert.Contains("kept 0.3.0", r.Stdout);
        Assert.Equal(["0.1.0", "0.3.0", Own], Directory.EnumerateFileSystemEntries(home).Select(d => Path.GetFileName(d)).Order());
        Assert.Equal(5_000_000, new FileInfo(Path.Combine(outside, "keep.txt")).Length);
    }

    [Fact]
    public void Lists_pre_releases_beside_the_release_they_precede()
    {
        if (Skip) return;
        foreach (var v in new[] { "0.6.0-rc1", "0.6.0", "0.6.0-rc2", Own }) Release(v);
        Assert.Contains("unused", Entry(Releases(), "0.6.0"));
        Assert.Contains("unused", Entry(Releases(), "0.6.0-rc1")); // naming one does not keep the other
        List(WorkspaceNaming("ws", "toolkit: 0.6.0-rc1\n"));
        Assert.Contains("in use", Entry(Releases(), "0.6.0-rc1"));
        Assert.Contains("unused", Entry(Releases(), "0.6.0"));
    }

    [Fact]
    public void Checks_again_after_the_answer()
    {
        if (SkipTerminal) return;
        foreach (var v in new[] { Own, "0.3.0", "0.2.0" }) Release(v);
        List(WorkspaceNaming("ws", $"toolkit: {Own}\n"));
        // Once 0.3.0 is gone, and while the question about 0.2.0 waits, a workspace moves to 0.2.0.
        var typing = new Thread(() =>
        {
            for (var i = 0; i < 500 && Directory.Exists(Path.Combine(home, "0.3.0")); i++) Thread.Sleep(10);
            WorkspaceNaming("ws", "toolkit: 0.2.0\n");
        });
        typing.Start();
        var slow = Path.Combine(run.Root, "slow.sh");
        File.WriteAllText(slow, $"(echo y; sleep 3; echo y; sleep 1) | script -qec \"'{FactoryRun.Binary}' releases --remove\" /dev/null\n");
        var r = run.Sh(slow, run.Root, [.. Env, ("SHELL", "/bin/sh")]);
        typing.Join();
        Assert.False(Directory.Exists(Path.Combine(home, "0.3.0")), r.Stdout);
        Assert.Contains("0.2.0 changed or came into use meanwhile; kept", r.Stdout);
        Assert.True(Directory.Exists(Path.Combine(home, "0.2.0")));
    }

    [Fact]
    public void Without_a_terminal_removes_nothing()
    {
        if (Skip) return;
        Release(Own);
        Release("0.1.0");
        var r = run.RunWith(run.Root, "y\ny\n", Env, "releases", "--remove");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("terminal", r.Stderr);
        Assert.True(Directory.Exists(Path.Combine(home, "0.1.0")));
        // With nothing unused there is nothing to ask.
        Directory.Delete(Path.Combine(home, "0.1.0"), recursive: true);
        Assert.Equal(0, Releases("--remove").ExitCode);
    }

    [Fact]
    public void Offers_nothing_that_is_not_a_release_folder()
    {
        if (Skip) return;
        Release(Own);
        Directory.CreateDirectory(Path.Combine(home, "stores", "0.1.0"));
        Directory.CreateDirectory(Path.Combine(home, "notes"));
        Directory.CreateDirectory(Path.Combine(home, "0.3.0"));
        Directory.Move(Release("0.5.0"), Path.Combine(home, "0.4.0")); // its lockfile says 0.5.0
        File.WriteAllText(Path.Combine(home, "0.2.0"), "a file");
        var elsewhere = Path.Combine(run.Root, "elsewhere");
        Directory.Move(Release("0.1.0"), elsewhere);
        File.CreateSymbolicLink(Path.Combine(home, "0.1.0"), elsewhere);
        Directory.Move(Release("0.6.0"), Path.Combine(home, "backup-0.6.0"));
        var before = Directory.EnumerateFileSystemEntries(home, "*", SearchOption.AllDirectories).Count();

        var r = Releases();
        Assert.Equal(0, r.ExitCode);
        Assert.DoesNotContain("unused", r.Stdout);
        foreach (var v in new[] { "0.1.0", "0.2.0", "0.3.0", "0.4.0" }) Assert.Contains($"{Path.Combine(home, v)} left alone: ", r.Stdout);
        Assert.DoesNotContain("stores", r.Stdout);
        if (!FactoryRun.HasTerminal) return;
        r = Remove("y\ny\ny\ny\ny\ny\n");
        Assert.DoesNotContain("[y/N]", r.Stdout);
        Assert.Equal(before, Directory.EnumerateFileSystemEntries(home, "*", SearchOption.AllDirectories).Count());
    }

    [Fact]
    public void Keeps_what_a_workspace_names_listed_or_not()
    {
        if (Skip) return;
        foreach (var v in new[] { Own, "0.4.0", "0.1.0" }) Release(v);
        List(WorkspaceNaming("ws", "toolkit: 0.4.0\n"));
        AssertInUse("0.4.0", "workspace ");

        // Its CLAUDE.md, rendered before `factory path`, names a release folder too.
        Release("0.1.0");
        List(WorkspaceNaming("ws", $"toolkit: {Own}\n"));
        File.WriteAllText(Path.Combine(run.Root, "ws", "CLAUDE.md"), "Read [it](/home/x/.local/share/factory/0.4.0/toolkit/docs/workflow.md).\n");
        AssertInUse("0.4.0", "CLAUDE.md");

        // Not listed, but the one the command runs in.
        File.Delete(Path.Combine(run.Root, "ws", "CLAUDE.md"));
        var here = WorkspaceNaming("here", "toolkit: 0.4.0\n");
        Assert.Contains("in use", Entry(run.RunWith(here, null, Env, "releases"), "0.4.0"));
        Assert.Contains("unused", Entry(Releases(), "0.4.0"));
    }

    [Fact]
    public void Keeps_the_running_version_and_the_one_on_path()
    {
        if (Skip) return;
        foreach (var v in new[] { "1.0.0", Own, "0.4.0" }) Release(v);
        Release("0.1.0");
        AssertInUse(Own, "this factory");
        Release("0.4.0"); // unused, so just removed
        var path = ToolFreePath.Value + ":" + Path.Combine(home, "0.4.0", "bin");
        var r = run.RunWith(run.Root, null, [.. Env, ("PATH", path)], "releases");
        Assert.Contains("PATH", Entry(r, "0.4.0"));
        Assert.Contains("in use", Entry(r, "0.4.0"));
    }

    [Fact]
    public void Keeps_the_release_the_running_binary_is_in()
    {
        // Only the AOT build is one file that runs from anywhere.
        if (Skip || File.Exists(Path.ChangeExtension(FactoryRun.Binary, ".dll")) || File.Exists(FactoryRun.Binary + ".dll")) return;
        Release(Own);
        var bin = Path.Combine(Release("0.4.0"), "toolkit", "factory");
        File.Copy(FactoryRun.Binary, bin);
        var r = run.RunAt(bin, Env, "releases");
        Assert.Contains("in use", Entry(r, "0.4.0"));
    }

    [Theory]
    [InlineData("{\"hooks\":{\"SessionStart\":[{\"hooks\":[{\"type\":\"command\",\"command\":\"\\\"@/0.4.0/toolkit/tools/factory/.build/factory\\\" hook notices\"}]}]}}")]
    [InlineData("{\"extraKnownMarketplaces\":{\"factory\":{\"source\":{\"source\":\"directory\",\"path\":\"@/0.4.0/toolkit/skills\"}}},}")]
    [InlineData("{\"statusLine\":{\"command\":\"$HOME/fh/0.4.0/bin/factory\"}} // mine")]
    [InlineData("{\"statusLine\":{\"command\":\"~link/bin/factory next\"}}")]
    public void Keeps_what_the_ai_tools_settings_name(string settings)
    {
        if (Skip) return;
        foreach (var v in new[] { Own, "0.4.0", "0.1.0" }) Release(v);
        var link = Path.Combine(run.Root, "current");
        File.CreateSymbolicLink(link, Path.Combine(home, "0.4.0"));
        var file = HomeFile(".claude/settings.json", settings.Replace("@", home).Replace("~link", link));
        AssertInUse("0.4.0", file);
    }

    [Fact]
    public void Keeps_what_the_copilot_settings_name()
    {
        if (Skip) return;
        foreach (var v in new[] { Own, "0.4.0", "0.1.0" }) Release(v);
        AssertInUse("0.4.0", HomeFile(".copilot/settings.json", $"{{\"skillDirectories\":[\"{home}/0.4.0/toolkit/skills\"]}}"));
    }

    [Fact]
    public void Keeps_the_newest_and_what_the_launchers_path_or_a_link_names()
    {
        if (Skip) return;
        foreach (var v in new[] { "0.10.0", Own, "0.4.0", "0.1.0" }) Release(v);
        AssertInUse("0.10.0", "newest");

        foreach (var v in new[] { "0.4.0", "0.1.0" }) Release(v); // unused, so just removed
        var launcher = HomeFile(".local/bin/factory", $"#!/bin/sh\nexec '{home}/0.4.0/bin/factory' \"$@\"\n");
        AssertInUse("0.4.0", launcher);

        Release("0.1.0");
        File.Delete(launcher);
        File.CreateSymbolicLink(launcher, Path.Combine(home, "0.4.0", "bin", "factory"));
        AssertInUse("0.4.0", launcher);

        Release("0.1.0");
        File.Delete(launcher);
        File.CreateSymbolicLink(Path.Combine(home, "current"), "0.4.0");
        AssertInUse("0.4.0", Path.Combine(home, "current"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("kind: personal\n")]
    [InlineData("toolkit: [0.4\n")]
    public void Offers_nothing_while_a_listed_workspace_cannot_be_read(string? config)
    {
        if (Skip) return;
        foreach (var v in new[] { Own, "0.4.0" }) Release(v);
        var ws = Path.Combine(run.Root, "lost");
        if (config is not null) WorkspaceNaming("lost", config);
        var list = List(ws);
        AssertInDoubt(ws);
        if (config is null) Assert.Contains($"delete its line from {list}", Releases().Stdout);
    }

    [Fact]
    public void Offers_nothing_while_the_ai_tools_settings_cannot_be_read()
    {
        if (Skip) return;
        foreach (var v in new[] { Own, "0.4.0" }) Release(v);
        AssertInDoubt(HomeFile(".claude/settings.json", "{ \"hooks\": "));
        File.Delete(Path.Combine(run.Home, ".claude", "settings.json"));
        File.CreateSymbolicLink(Path.Combine(run.Home, ".claude", "settings.json"), Path.Combine(run.Root, "not mounted"));
        AssertInDoubt(Path.Combine(run.Home, ".claude", "settings.json"));
        File.Delete(Path.Combine(run.Home, ".claude", "settings.json"));
        AssertInDoubt(HomeFile(".copilot/settings.json", "{ \"hooks\": "));
    }

    void AssertInDoubt(string names)
    {
        var r = Releases();
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"  warn  {names}", r.Stdout);
        Assert.DoesNotContain("unused", Entry(r, "0.4.0"));
        if (!FactoryRun.HasTerminal) return;
        r = Remove("y\ny\n");
        Assert.Equal(1, r.ExitCode);
        Assert.DoesNotContain("[y/N]", r.Stdout);
        Assert.True(Directory.Exists(Path.Combine(home, "0.4.0")));
    }

    [Fact]
    public void A_removal_that_fails_partway_leaves_no_installed_release()
    {
        if (SkipTerminal || Environment.IsPrivilegedProcess || OperatingSystem.IsWindows()) return;
        Release(Own);
        var locked = Path.Combine(Release("0.1.0"), "locked");
        Directory.CreateDirectory(locked);
        File.WriteAllText(Path.Combine(locked, "f"), "");
        File.SetUnixFileMode(locked, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        var left = Path.Combine(home, ".0.1.0.removing");
        try
        {
            var r = Remove("y\n");
            Assert.Equal(1, r.ExitCode);
            Assert.Contains("  FAIL  ", r.Stdout);
            Assert.Contains(left, r.Stdout);
            Assert.False(Directory.Exists(Path.Combine(home, "0.1.0")));
            Assert.Contains(left, Releases().Stdout);
        }
        finally
        {
            foreach (var d in new[] { Path.Combine(left, "locked"), locked })
                if (Directory.Exists(d)) File.SetUnixFileMode(d, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }
}
