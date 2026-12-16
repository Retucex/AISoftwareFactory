using System.Diagnostics;

namespace Factory.Cli;

/// <summary>
/// This machine: its list of workspaces, the installed release's tools, and
/// running them. Paths match the shell's (FACTORY_HOME, XDG_CONFIG_HOME).
/// </summary>
public static class Machine
{
    static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    static string? Env(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } v ? v : null;

    /// <summary>The machine list, one workspace path per line; the first is the default workspace.</summary>
    public static string WorkspacesFile =>
        Path.Combine(Env("XDG_CONFIG_HOME") ?? Path.Combine(Home, ".config"), "factory", "workspaces");

    /// <summary>The workspaces listed on this machine, in order, blank lines skipped.</summary>
    public static IReadOnlyList<string> Workspaces() =>
        File.Exists(WorkspacesFile)
            ? File.ReadAllLines(WorkspacesFile).Select(l => l.Trim()).Where(l => l.Length > 0).Distinct().ToList()
            : [];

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

    /// <summary>Runs a program and returns its exit code and combined output.</summary>
    public static (int Code, string Output) Run(string file, string cwd, params string[] args)
    {
        var (code, stdout, stderr) = RunSplit(file, cwd, args);
        return (code, (stdout + stderr).Trim());
    }

    /// <summary>Runs a program and returns its exit code, standard output and standard error apart.</summary>
    public static (int Code, string Stdout, string Stderr) RunSplit(string file, string cwd, params string[] args)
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
        foreach (var a in args) psi.ArgumentList.Add(a);
        Process p;
        try { p = Process.Start(psi) ?? throw new FactoryException($"cannot start {file}"); }
        catch (System.ComponentModel.Win32Exception) { throw new FactoryException($"cannot start {file}"); }
        using (p)
        {
            p.StandardInput.Close();
            var err = p.StandardError.ReadToEndAsync();
            var output = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            return (p.ExitCode, output, err.Result);
        }
    }
}
