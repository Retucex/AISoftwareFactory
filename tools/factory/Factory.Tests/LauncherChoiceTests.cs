using System.Text;
using Factory.Cli;

namespace Factory.Tests;

/// <summary>
/// The launcher's choice of release in C# (Launcher.Choose), which the Windows launcher runs (decision-22),
/// held to the same cases as launcher.sh in LauncherTests; and the Windows launcher's copy and number.
/// These run in this process, on every OS.
/// </summary>
public sealed class LauncherChoiceTests : IDisposable
{
    readonly FactoryRun run = new();
    readonly string home;

    public LauncherChoiceTests() => home = Path.Combine(run.Root, "my data", "fh");

    public void Dispose() => run.Dispose();

    /// <summary>A stand-in release with the program the launcher runs on this OS.</summary>
    void Release(string version)
    {
        var target = Launcher.Target(Path.Combine(home, version));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllText(target, "#!/bin/sh\n");
        FactoryRun.MakeExecutable(target);
    }

    string Workspace(string toolkit)
    {
        run.Write("factory.yml", $"kind: personal\n{toolkit}\n");
        run.Write("knowledge/ideas/x.md", "");
        return Path.Combine(run.Workspace, "knowledge", "ideas");
    }

    string Program(string version) => Launcher.Target(Path.Combine(home, version));

    [Theory]
    [InlineData("toolkit: 0.5.0")]
    [InlineData("toolkit: 0.5.0          # toolkit release this workspace uses")]
    [InlineData("toolkit: \"0.5.0\"")]
    [InlineData("toolkit: '0.5.0' # pinned")]
    public void In_a_workspace_it_runs_the_release_named(string line)
    {
        Release("0.5.0");
        Release("0.10.0");
        Assert.Equal(new Launcher.Choice(Program("0.5.0"), null, 0), Launcher.Choose(Workspace(line), hook: false, home));
    }

    [Fact]
    public void Elsewhere_it_runs_the_newest_release_by_number()
    {
        foreach (var v in new[] { "0.5.0", "0.10.0", "0.9.9" }) Release(v);
        Release("stores");                                          // a clone's folder beside the releases
        Directory.CreateDirectory(Path.Combine(home, "0.11.0"));    // half an install: nothing to run
        var newest = new Launcher.Choice(Program("0.10.0"), null, 0);
        Assert.Equal(newest, Launcher.Choose(run.Root, hook: false, home));
        Assert.Equal(newest, Launcher.Choose(Workspace("stores: []"), hook: false, home));
    }

    [Fact]
    public void A_version_not_installed_runs_nothing_and_says_how_to_install_it()
    {
        Release("0.5.0");
        var c = Launcher.Choose(Workspace("toolkit: 0.11.0"), hook: false, home);
        Assert.Null(c.Program);
        Assert.Equal(1, c.Code);
        Assert.Contains("names toolkit 0.11.0, which is not installed", c.Message);
        Assert.Contains("--branch v0.11.0 ", c.Message);
        Assert.Contains(OperatingSystem.IsWindows() ? @"tools\factory\bootstrap.ps1" : "tools/factory/bootstrap.sh", c.Message);

        c = Launcher.Choose(Workspace("toolkit: ../../evil"), hook: false, home);
        Assert.Equal((null, 1), (c.Program, c.Code));
        Assert.Contains("names a toolkit version that is not one: ../../evil", c.Message);
    }

    [Fact]
    public void A_hook_runs_the_newest_release_and_nothing_when_none_is_installed()
    {
        Assert.Equal(new Launcher.Choice(null, null, 0), Launcher.Choose(Workspace("toolkit: 0.5.0"), hook: true, home));
        Assert.Equal(1, Launcher.Choose(run.Root, hook: false, home).Code);
        Release("0.5.0");
        Release("0.10.0");
        Assert.Equal(new Launcher.Choice(Program("0.10.0"), null, 0), Launcher.Choose(Workspace("toolkit: 0.5.0"), hook: true, home));
    }

    // The Windows launcher: a copy of a factory binary, which carries its launcher number as a UTF-16 string.

    string Binary(string name, string? mark) =>
        WriteBytes(Path.Combine(run.Root, name), [.. "MZ junk"u8, .. mark is null ? [] : Encoding.Unicode.GetBytes(mark), .. "tail"u8]);

    static string WriteBytes(string file, byte[] bytes)
    {
        File.WriteAllBytes(file, bytes);
        return file;
    }

    static string Mark(int n) => $"factory-launcher-exe:{n};";

    [Fact]
    public void The_number_is_read_from_the_copy()
    {
        Assert.Equal(7, Launcher.ExeNumber(Binary("a", Mark(7))));
        Assert.Null(Launcher.ExeNumber(Binary("b", null)));
        Assert.Null(Launcher.ExeNumber(Binary("c", "factory-launcher-exe:;")));
        // The prefix on its own, then the whole mark further on.
        Assert.Equal(3, Launcher.ExeNumber(WriteBytes(Path.Combine(run.Root, "d"),
            [.. Encoding.Unicode.GetBytes("factory-launcher-exe:x"), 0, 0, .. Encoding.Unicode.GetBytes(Mark(3))])));
    }

    [Fact]
    public void The_copy_is_written_when_missing_or_older_and_left_otherwise()
    {
        var own = Launcher.OwnExeNumber;
        var file = Path.Combine(run.Home, ".local", "bin", "factory.exe");
        var output = new Output(new StringWriter());
        var current = Binary("current", Mark(own));

        Assert.Equal(Launcher.State.Missing, Launcher.StateOf(file, exe: true));
        Launcher.WriteTo(file, exe: true, current, output);
        Assert.Equal(Launcher.State.Current, Launcher.StateOf(file, exe: true));
        Assert.Equal(File.ReadAllBytes(current), File.ReadAllBytes(file));

        File.Copy(Binary("older", Mark(own - 1)), file, overwrite: true);
        Assert.Equal(Launcher.State.Older, Launcher.StateOf(file, exe: true));
        Launcher.WriteTo(file, exe: true, current, output);
        Assert.Equal(File.ReadAllBytes(current), File.ReadAllBytes(file));
        Assert.Equal(["factory.exe"], Directory.EnumerateFiles(Path.GetDirectoryName(file)!).Select(Path.GetFileName)); // nothing left aside

        var newer = File.ReadAllBytes(Binary("newer", Mark(own + 1)));
        File.WriteAllBytes(file, newer);
        Launcher.WriteTo(file, exe: true, current, output);
        Assert.Equal(newer, File.ReadAllBytes(file));

        var mine = File.ReadAllBytes(Binary("mine", null));
        File.WriteAllBytes(file, mine);
        Assert.Equal(Launcher.State.Foreign, Launcher.StateOf(file, exe: true));
        Launcher.WriteTo(file, exe: true, current, output);
        Assert.Equal(mine, File.ReadAllBytes(file));
    }

    [Fact]
    public void A_binary_with_no_number_is_not_copied()
    {
        var file = Path.Combine(run.Home, ".local", "bin", "factory.exe");
        var text = new StringWriter();
        Launcher.WriteTo(file, exe: true, Binary("old", null), new Output(text));
        Assert.False(File.Exists(file));
        Assert.Contains("is not a factory binary that can be one", text.ToString());
    }
}
