namespace Factory.Tests;

/// <summary>
/// The PATH tests run programs with: the developer's, without any backlog, openspec, groma or
/// factory on it. The CLI looks for its tools on PATH first, so one installed on the machine
/// (an installed release after `factory env`, or a global npm install) would stand in for a test's stubs.
/// </summary>
static class ToolFreePath
{
    static readonly string[] Tools = ["backlog", "openspec", "groma", "factory"];

    static readonly Lazy<string> OfThisProcess = new(() =>
    {
        var mirrors = Directory.CreateTempSubdirectory("factory-test-path-").FullName;
        AppDomain.CurrentDomain.ProcessExit += (_, _) => FactoryRun.DeleteTree(mirrors);
        return Without(Environment.GetEnvironmentVariable("PATH") ?? "", mirrors);
    });

    public static string Value => OfThisProcess.Value;

    /// <summary><paramref name="first"/> (a folder of stubs), then <see cref="Value"/>.</summary>
    public static string After(string first) => first + Path.PathSeparator + Value;

    /// <summary>
    /// <paramref name="path"/> with each folder that holds a tool replaced by a folder of links, under
    /// <paramref name="mirrors"/>, to everything else in it: it may hold git or node too. Windows needs
    /// rights to make links, so there the folder is left out.
    /// </summary>
    public static string Without(string path, string mirrors)
    {
        var dirs = new List<string>();
        foreach (var dir in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).Distinct())
        {
            if (!Directory.Exists(dir)) continue;
            if (!Directory.EnumerateFileSystemEntries(dir).Any(IsTool)) { dirs.Add(dir); continue; }
            if (OperatingSystem.IsWindows()) continue;
            var mirror = Directory.CreateDirectory(Path.Combine(mirrors, dirs.Count.ToString())).FullName;
            foreach (var entry in Directory.EnumerateFileSystemEntries(dir).Where(e => !IsTool(e)))
                File.CreateSymbolicLink(Path.Combine(mirror, Path.GetFileName(entry)), Path.GetFullPath(entry));
            dirs.Add(mirror);
        }
        return string.Join(Path.PathSeparator, dirs);
    }

    static bool IsTool(string file) => Tools.Contains(
        OperatingSystem.IsWindows() ? Path.GetFileNameWithoutExtension(file).ToLowerInvariant() : Path.GetFileName(file));
}

public class ToolFreePathTests
{
    [Fact]
    public void Leaves_the_tools_out_and_keeps_what_shares_their_folder()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = new FactoryRun();
        foreach (var file in new[] { "shared/openspec", "shared/git", "clean/sh" }) f.Write(file, "");
        string In(string dir) => Path.Combine(f.Workspace, dir);

        var dirs = ToolFreePath.Without($"{In("shared")}:{In("missing")}:{In("clean")}", In("mirrors")).Split(':');

        Assert.Equal(2, dirs.Length);
        Assert.Equal(["git"], Directory.GetFileSystemEntries(dirs[0]).Select(Path.GetFileName));
        Assert.True(File.Exists(Path.Combine(dirs[0], "git")));
        Assert.Equal(In("clean"), dirs[1]);
    }
}
