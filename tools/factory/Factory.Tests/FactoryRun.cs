using System.Diagnostics;
using Factory.Cli;

namespace Factory.Tests;

/// <summary>What one run of the CLI returned.</summary>
public sealed record RunResult(int ExitCode, string Stdout, string Stderr);

/// <summary>
/// Runs the real factory binary in a throwaway HOME and workspace, for
/// end-to-end tests. The binary is FACTORY_BIN when set (CI points it at the
/// AOT publish), else the build next to these tests. Dispose deletes the folders.
/// </summary>
public sealed class FactoryRun : IDisposable
{
    public string Root { get; } = Directory.CreateTempSubdirectory("factory-test-").FullName;
    public string Home => Path.Combine(Root, "home");
    public string Workspace => Path.Combine(Root, "ws");

    /// <summary>The toolkit checkout these tests run from.</summary>
    public static string ToolkitDir { get; } =
        Toolkit.FindUp(AppContext.BaseDirectory, Toolkit.LockFile)
        ?? throw new InvalidOperationException("tests must run inside a toolkit checkout");

    /// <summary>The shell dispatcher, tools/factory/factory.</summary>
    public static string Dispatcher => Path.Combine(ToolkitDir, "tools", "factory", "factory");

    public static string Binary
    {
        get
        {
            var env = Environment.GetEnvironmentVariable("FACTORY_BIN");
            if (!string.IsNullOrEmpty(env)) return env;
            var exe = OperatingSystem.IsWindows() ? "factory.exe" : "factory";
            return Path.Combine(AppContext.BaseDirectory, exe);
        }
    }

    public FactoryRun()
    {
        Directory.CreateDirectory(Home);
        Directory.CreateDirectory(Workspace);
    }

    /// <summary>Runs the binary with <paramref name="args"/> in the workspace.</summary>
    public RunResult Run(params string[] args) => Exec(Binary, args);

    /// <summary>Runs the shell dispatcher, pointed at the binary under test.</summary>
    public RunResult RunDispatcher(params string[] args) =>
        Exec("/bin/sh", [Dispatcher, .. args], ("FACTORY_BIN", Binary));

    RunResult Exec(string file, string[] args, params (string Key, string Value)[] env)
    {
        var psi = new ProcessStartInfo(file)
        {
            WorkingDirectory = Workspace,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        psi.Environment["HOME"] = Home;
        psi.Environment["USERPROFILE"] = Home;
        psi.Environment["XDG_DATA_HOME"] = "";
        psi.Environment["XDG_CONFIG_HOME"] = "";
        psi.Environment.Remove("FACTORY_HOME");
        psi.Environment.Remove("FACTORY_TOOLKIT_DIR");
        foreach (var (k, v) in env) psi.Environment[k] = v;

        using var p = Process.Start(psi) ?? throw new InvalidOperationException($"cannot start {file}");
        var stderr = p.StandardError.ReadToEndAsync();
        var stdout = p.StandardOutput.ReadToEnd();
        if (!p.WaitForExit(TimeSpan.FromSeconds(60)))
        {
            p.Kill(entireProcessTree: true);
            throw new TimeoutException($"{file} {string.Join(' ', args)} did not finish");
        }
        return new RunResult(p.ExitCode, stdout, stderr.Result);
    }

    public void Dispose()
    {
        try { Directory.Delete(Root, recursive: true); } catch (IOException) { }
    }
}
