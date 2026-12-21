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
    // With links resolved, as the CLI sees its folder: macOS keeps its temp folder under a link.
    public string Root { get; } = Paths.Real(Directory.CreateTempSubdirectory("factory-test-").FullName);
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

    /// <summary>Runs the binary with <paramref name="args"/> in <paramref name="dir"/>.</summary>
    public RunResult RunIn(string dir, params string[] args) => Exec(Binary, args, dir);

    /// <summary>Writes a file under the workspace, creating its folders.</summary>
    public string Write(string path, string text)
    {
        var full = Path.Combine(Workspace, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
        return full;
    }

    /// <summary>
    /// Makes the script at <paramref name="path"/> one that can be run at once (nothing on Windows). Another program
    /// puts a copy in its place: a file this process wrote may still be open for writing in a child that another
    /// test is just starting, and Linux then refuses to run it ("Text file busy").
    /// </summary>
    public static void MakeExecutable(string path)
    {
        if (OperatingSystem.IsWindows()) return;
        using var p = Process.Start("/bin/sh", ["-c", "cp \"$1\" \"$1.new\" && chmod 755 \"$1.new\" && mv -f \"$1.new\" \"$1\"", "sh", path]);
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException($"cannot make {path} executable");
    }

    /// <summary>A doc with these frontmatter lines and a short body.</summary>
    public static string Doc(params string[] frontmatter) =>
        "---\n" + string.Concat(frontmatter.Select(l => l + "\n")) + "---\n\n## Body\n";

    /// <summary>Runs the checkout shim, pointed at the binary under test.</summary>
    public RunResult RunDispatcher(params string[] args) =>
        Exec("/bin/sh", [Dispatcher, .. args], null, ("FACTORY_BIN", Binary));

    /// <summary>Runs the executable at <paramref name="file"/> (such as a release's bin/factory) with extra environment.</summary>
    public RunResult RunAt(string file, (string Key, string Value)[] env, params string[] args) =>
        Exec(file, args, null, null, env);

    /// <summary>Runs the executable at <paramref name="file"/> in <paramref name="dir"/> with extra environment.</summary>
    public RunResult RunAtIn(string file, string dir, (string Key, string Value)[] env, params string[] args) =>
        Exec(file, args, dir, null, env);

    /// <summary>Runs the program <paramref name="file"/> in <paramref name="dir"/> with extra environment and <paramref name="stdin"/> as input.</summary>
    public RunResult RunProgram(string file, string dir, string? stdin, (string Key, string Value)[] env, params string[] args) =>
        Exec(file, args, dir, stdin, env);

    /// <summary>Whether <see cref="Binary"/> is the AOT build: one file that runs from anywhere.</summary>
    public static bool BinaryIsNative =>
        !File.Exists(Path.ChangeExtension(Binary, ".dll")) && !File.Exists(Binary + ".dll");

    /// <summary>Runs a copy of the shell dispatcher at <paramref name="dispatcher"/> with extra environment.</summary>
    public RunResult RunDispatcherAt(string dispatcher, (string Key, string Value)[] env, params string[] args) =>
        Exec("/bin/sh", [dispatcher, .. args], null, null, env);

    /// <summary>Runs the binary in <paramref name="cwd"/> with extra environment and <paramref name="stdin"/> as input.</summary>
    public RunResult RunWith(string cwd, string? stdin, (string Key, string Value)[] env, params string[] args) =>
        Exec(Binary, args, cwd, stdin, env);

    /// <summary>Runs a shell script in <paramref name="dir"/> with extra environment.</summary>
    public RunResult Sh(string script, string dir, (string Key, string Value)[] env, params string[] args) =>
        Exec("/bin/sh", [script, .. args], dir, null, env);

    const string ScriptTool = "/usr/bin/script";

    /// <summary>Whether util-linux's script is here to give a command a terminal.</summary>
    public static bool HasTerminal => OperatingSystem.IsLinux() && File.Exists(ScriptTool);

    /// <summary>Runs the CLI in a terminal of its own, typing <paramref name="typed"/>; line ends come back as \n.</summary>
    public RunResult RunInTerminal(string typed, (string Key, string Value)[] env, params string[] args)
    {
        var command = string.Join(' ', args.Prepend(Binary).Select(a => "'" + a.Replace("'", "'\\''") + "'"));
        var r = Exec(ScriptTool, ["-qec", command, "/dev/null"], null, typed, [("SHELL", "/bin/sh"), .. env]);
        return r with { Stdout = r.Stdout.Replace("\r\n", "\n") };
    }

    RunResult Exec(string file, string[] args, string? cwd = null, params (string Key, string Value)[] env) =>
        Exec(file, args, cwd, null, env);

    RunResult Exec(string file, string[] args, string? cwd, string? stdin, (string Key, string Value)[] env)
    {
        var psi = new ProcessStartInfo(file)
        {
            WorkingDirectory = cwd ?? Workspace,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            // The CLI writes UTF-8; Windows would otherwise decode with the console code page.
            StandardOutputEncoding = Output.Utf8,
            StandardErrorEncoding = Output.Utf8,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        psi.Environment["HOME"] = Home;
        psi.Environment["USERPROFILE"] = Home;
        // .NET takes the home folder from Windows, not from USERPROFILE, so there these keep a test out of the real one.
        psi.Environment["XDG_DATA_HOME"] = OperatingSystem.IsWindows() ? Path.Combine(Home, ".local", "share") : "";
        psi.Environment["XDG_CONFIG_HOME"] = OperatingSystem.IsWindows() ? Path.Combine(Home, ".config") : "";
        psi.Environment["PATH"] = ToolFreePath.Value; // never the developer's own backlog, openspec or groma
        psi.Environment.Remove("FACTORY_HOME");
        psi.Environment.Remove("CLAUDE_CONFIG_DIR"); // never the developer's own Claude Code settings
        psi.Environment.Remove("FACTORY_TOOLKIT_DIR");
        foreach (var (k, v) in env) psi.Environment[k] = v;

        using var p = Process.Start(psi) ?? throw new InvalidOperationException($"cannot start {file}");
        try
        {
            if (stdin is not null) p.StandardInput.Write(stdin);
            p.StandardInput.Close();
        }
        catch (IOException) { } // it exited without reading its input, as a hook may
        var stderr = p.StandardError.ReadToEndAsync();
        var stdout = p.StandardOutput.ReadToEnd();
        if (!p.WaitForExit(TimeSpan.FromSeconds(60)))
        {
            p.Kill(entireProcessTree: true);
            throw new TimeoutException($"{file} {string.Join(' ', args)} did not finish");
        }
        return new RunResult(p.ExitCode, stdout, stderr.Result);
    }

    public void Dispose() => DeleteTree(Root);

    /// <summary>Deletes <paramref name="dir"/> and all in it. Git writes its objects read-only, which Windows will not delete until cleared.</summary>
    public static void DeleteTree(string dir)
    {
        try
        {
            if (OperatingSystem.IsWindows())
                foreach (var f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                    File.SetAttributes(f, FileAttributes.Normal);
            Directory.Delete(dir, recursive: true);
        }
        catch (IOException) { }
    }
}
