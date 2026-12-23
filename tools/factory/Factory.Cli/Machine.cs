using System.Diagnostics;

namespace Factory.Cli;

/// <summary>
/// This machine: its list of workspaces, the installed release's tools, and
/// running them. Paths match the shell's (FACTORY_HOME, XDG_CONFIG_HOME).
/// </summary>
public static class Machine
{
    static string Home => Paths.Home;

    static string? Env(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } v ? v : null;

    /// <summary>The machine list, one workspace path per line; the first is the default workspace.</summary>
    public static string WorkspacesFile =>
        Path.Combine(Env("XDG_CONFIG_HOME") ?? Path.Combine(Home, ".config"), "factory", "workspaces");

    /// <summary>The workspaces listed on this machine, in order, blank lines skipped.</summary>
    public static IReadOnlyList<string> Workspaces() =>
        File.Exists(WorkspacesFile)
            ? File.ReadAllLines(WorkspacesFile).Select(l => l.Trim()).Where(l => l.Length > 0).Distinct().ToList()
            : [];

    /// <summary>
    /// Where registered repos are checked out on this machine: one line per repo,
    /// workspace, repo id and checkout path, tab separated. Paths differ per
    /// machine, so they live here and never in a workspace.
    /// </summary>
    public static string CheckoutsFile =>
        Path.Combine(Env("XDG_CONFIG_HOME") ?? Path.Combine(Home, ".config"), "factory", "checkouts");

    /// <summary>The recorded checkout of repo <paramref name="id"/> of workspace <paramref name="ws"/>, or null.</summary>
    public static string? Checkout(string ws, string id) =>
        Checkouts().FirstOrDefault(c => c.Id == id && SameFolder(c.Workspace, ws)).Path;

    /// <summary>Every line of the checkout list as it stands: <see cref="Repos.Recorded"/> gives those that count.</summary>
    public static IEnumerable<(string Workspace, string Id, string Path)> Checkouts() =>
        File.Exists(CheckoutsFile)
            ? File.ReadAllLines(CheckoutsFile).Select(l => l.Split('\t')).Where(f => f.Length == 3).Select(f => (f[0], f[1], f[2]))
            : [];

    /// <summary>Records (or moves) the checkout of repo <paramref name="id"/> of workspace <paramref name="ws"/>.</summary>
    public static void RecordCheckout(string ws, string id, string path)
    {
        var lines = Checkouts().Where(c => !(c.Id == id && SameFolder(c.Workspace, ws)))
            .Append((ws, id, path)).Select(c => $"{c.Item1}\t{c.Item2}\t{c.Item3}");
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(CheckoutsFile)!);
        File.WriteAllLines(CheckoutsFile, lines);
    }

    // The list may hold a workspace under another spelling, such as through a link.
    static bool SameFolder(string a, string b) => a == b || (a.Length > 0 && Paths.Real(a) == Paths.Real(b));

    /// <summary>The factory's data folder: FACTORY_HOME, else XDG_DATA_HOME/factory, else ~/.local/share/factory.</summary>
    public static string DataDir =>
        Env("FACTORY_HOME") ?? Path.Combine(Env("XDG_DATA_HOME") ?? Path.Combine(Home, ".local", "share"), "factory");

    /// <summary>The release folder of <paramref name="version"/>, where `factory install` puts the tools.</summary>
    public static string ReleaseDir(string version) => Path.Combine(DataDir, version);

    /// <summary>Where doctor clones a referenced store (decision-14): one folder per store id.</summary>
    public static string StoreDir(string id) => Path.Combine(DataDir, "stores", id);

    /// <summary>The path of a pinned tool (backlog, openspec) in the release, or null when not installed.</summary>
    public static string? Tool(Toolkit toolkit, string name)
    {
        var bin = Path.Combine(ReleaseDir(toolkit.Version), "bin");
        foreach (var file in OperatingSystem.IsWindows() ? [name + ".cmd", name + ".exe", name] : new[] { name })
            if (File.Exists(Path.Combine(bin, file))) return Path.Combine(bin, file);
        return null;
    }

    /// <summary>Runs a program on this terminal (its input and output not redirected) and returns its exit code.</summary>
    public static int RunAttached(string file, string cwd, params string[] args)
    {
        var psi = new ProcessStartInfo(file) { WorkingDirectory = cwd, UseShellExecute = false };
        foreach (var a in args) psi.ArgumentList.Add(a);
        try
        {
            using var p = Process.Start(psi) ?? throw new FactoryException($"cannot start {file}");
            p.WaitForExit();
            return p.ExitCode;
        }
        catch (System.ComponentModel.Win32Exception) { throw new FactoryException($"cannot start {file}"); }
    }

    /// <summary>Runs a program and returns its exit code and combined output.</summary>
    public static (int Code, string Output) Run(string file, string cwd, params string[] args)
    {
        var (code, stdout, stderr) = RunSplit(file, cwd, args);
        return (code, (stdout + stderr).Trim());
    }

    /// <summary>Runs a program and returns its exit code, standard output and standard error apart.</summary>
    public static (int Code, string Stdout, string Stderr) RunSplit(string file, string cwd, params string[] args) =>
        Captured(file, cwd, null, null, args);

    /// <summary><see cref="RunSplit(string, string, string[])"/>, stopped with an error when it takes longer than <paramref name="limit"/>.</summary>
    public static (int Code, string Stdout, string Stderr) RunSplit(TimeSpan limit, string file, string cwd, params string[] args) =>
        Captured(file, cwd, null, limit, args);

    /// <summary>
    /// <see cref="RunSplit"/> for a release's tool (<see cref="Tool"/>) that starts other tools itself: its own
    /// folder comes first on its PATH, so it finds the release's pinned ones whatever the caller's shell has.
    /// </summary>
    public static (int Code, string Stdout, string Stderr) RunTool(string tool, string cwd, params string[] args) =>
        Captured(tool, cwd, Path.GetDirectoryName(tool), null, args);

    static (int Code, string Stdout, string Stderr) Captured(string file, string cwd, string? pathFirst, TimeSpan? limit, string[] args)
    {
        var psi = new ProcessStartInfo(file)
        {
            WorkingDirectory = cwd,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            StandardOutputEncoding = Output.Utf8,
            StandardErrorEncoding = Output.Utf8,
        };
        // openspec reports each run to its makers and waits for the network before it exits, which takes longer
        // than the rest of the call. A person's own openspec runs, and a value they set, are left alone.
        psi.Environment.TryAdd("OPENSPEC_TELEMETRY", "0");
        if (!string.IsNullOrEmpty(pathFirst))
            psi.Environment["PATH"] = pathFirst + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");
        foreach (var a in args) psi.ArgumentList.Add(a);
        Process p;
        try { p = Process.Start(psi) ?? throw new FactoryException($"cannot start {file}"); }
        catch (System.ComponentModel.Win32Exception) { throw new FactoryException($"cannot start {file}"); }
        using (p)
        {
            p.StandardInput.Close();
            var stopped = false;
            using var timer = limit is null ? null : new Timer(_ =>
            {
                stopped = true;
                try { p.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { stopped = false; } // it ended by itself just then
            }, null, limit.Value, Timeout.InfiniteTimeSpan);
            var err = p.StandardError.ReadToEndAsync();
            var output = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            if (stopped) throw new FactoryException($"{Path.GetFileName(file)} did not answer within {limit!.Value.TotalSeconds} seconds");
            return (p.ExitCode, output, err.Result);
        }
    }
}
