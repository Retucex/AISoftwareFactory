namespace Factory.Cli;

/// <summary>File-system lookups the shell did with `pwd -P` and `command -v`.</summary>
public static class Paths
{
    /// <summary>
    /// The person's home folder. On Windows USERPROFILE comes first: .NET asks Windows itself, which would take
    /// a test, or a person who moved their profile, out of the home they set.
    /// </summary>
    public static string Home => OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("USERPROFILE") is { Length: > 0 } p
        ? p
        : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary><paramref name="path"/> made absolute with every symbolic link resolved, as `pwd -P` does.</summary>
    public static string Real(string path)
    {
        var full = Path.GetFullPath(path);
        var root = Path.GetPathRoot(full) ?? "/";
        var current = root;
        foreach (var part in full[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            var next = Path.Combine(current, part);
            var info = new FileInfo(next);
            current = info.LinkTarget is not null && info.ResolveLinkTarget(returnFinalTarget: true) is { } target
                ? Real(target.FullName)
                : next;
        }
        return current;
    }

    /// <summary>Whether <paramref name="path"/> is <paramref name="folder"/> or below it, links resolved as git does.</summary>
    public static bool Inside(string path, string folder)
    {
        var rel = Path.GetRelativePath(Real(folder), Real(path));
        return rel != ".." && !rel.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) && !Path.IsPathRooted(rel);
    }

    /// <summary>The program <paramref name="name"/> found on PATH, or null.</summary>
    public static string? Which(string name)
    {
        // On Windows only a name with a PATHEXT extension runs: node's folder holds a POSIX `npm` script beside npm.cmd.
        var exts = OperatingSystem.IsWindows() && !Path.HasExtension(name)
            ? (Environment.GetEnvironmentVariable("PATHEXT") ?? ".EXE;.CMD;.BAT").Split(';', StringSplitOptions.RemoveEmptyEntries)
            : [""];
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            foreach (var ext in exts)
            {
                var file = Path.Combine(dir, name + ext);
                if (File.Exists(file) && (OperatingSystem.IsWindows() || IsExecutable(file))) return file;
            }
        return null;
    }

    /// <summary>Whether <paramref name="file"/> exists and its owner may run it (always true for an existing file on Windows).</summary>
    public static bool IsExecutable(string file) =>
        File.Exists(file) && (OperatingSystem.IsWindows() || (File.GetUnixFileMode(file) & UnixFileMode.UserExecute) != 0);
}
