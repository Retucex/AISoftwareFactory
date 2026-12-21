using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Factory.Cli;

/// <summary>
/// The launcher (decision-18): runs the release the nearest factory.yml names, so nothing else has
/// to name a release's folder. On Linux and macOS it is a small script, ~/.local/bin/factory
/// (launcher.sh). On Windows it is a copy of the factory binary, ~/.local/bin/factory.exe, which
/// acts as the launcher when it runs from there (decision-22); <see cref="Choose"/> picks the
/// release as launcher.sh does.
/// </summary>
public static partial class Launcher
{
    const string Mark = "# factory-launcher ";

    /// <summary>
    /// The Windows launcher's number, found in the copy's bytes, as the script's number is on its second
    /// line. Raise it when the launcher's behaviour changes, so install replaces older copies.
    /// </summary>
    const string ExeMark = "factory-launcher-exe:1;";

    public enum State { Missing, Older, Current, Newer, Foreign }

    public static bool Supported => true;

    static bool Exe => OperatingSystem.IsWindows();

    // .NET takes the Windows home folder from Windows itself; USERPROFILE first lets a test keep out of the real one.
    static string Home => OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("USERPROFILE") is { Length: > 0 } p
        ? p
        : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    static string Dir => Path.Combine(Home, ".local", "bin");

    public static string File => Path.Combine(Dir, Exe ? "factory.exe" : "factory");

    /// <summary>The line that puts <see cref="Dir"/> on PATH: for a shell profile, or for PowerShell on Windows (the user's PATH).</summary>
    public static string PathLine => Exe
        ? "[Environment]::SetEnvironmentVariable('Path', \"$HOME\\.local\\bin;\" + [Environment]::GetEnvironmentVariable('Path', 'User'), 'User')"
        : "export PATH=\"$HOME/.local/bin:$PATH\"";

    /// <summary>Where <see cref="PathLine"/> goes, worded for a fix line.</summary>
    public static string PathWhere => Exe ? "run in PowerShell, then open a new terminal" : "add to your shell profile";

    public static bool OnPath =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Any(d => string.Equals(d.TrimEnd('/', '\\'), Dir, Exe ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal));

    /// <summary>The launcher script this binary holds.</summary>
    static string Text
    {
        get
        {
            using var s = typeof(Launcher).Assembly.GetManifestResourceStream("launcher.sh")
                ?? throw new InvalidOperationException("launcher.sh is not embedded");
            using var r = new StreamReader(s, Output.Utf8);
            return r.ReadToEnd();
        }
    }

    /// <summary>The Windows launcher number this binary carries.</summary>
    internal static int OwnExeNumber => int.Parse(ExeMark[(ExeMark.IndexOf(':') + 1)..^1], CultureInfo.InvariantCulture);

    /// <summary>What is at <see cref="File"/>.</summary>
    public static State Now() => StateOf(File, Exe);

    /// <summary>
    /// What is at <paramref name="file"/>, a launcher script or (<paramref name="exe"/>) a binary's copy.
    /// A link counts as someone else's: writing through it would change its target.
    /// </summary>
    internal static State StateOf(string file, bool exe)
    {
        var info = new FileInfo(file);
        if (info.LinkTarget is not null || Directory.Exists(file)) return State.Foreign;
        if (!info.Exists) return State.Missing;
        var found = exe ? ExeNumber(file) : Number(Head(file));
        if (found is null) return State.Foreign;
        var own = exe ? OwnExeNumber : Number(Text) ?? 0;
        return found < own ? State.Older : found > own ? State.Newer : State.Current;
    }

    /// <summary>Whether a launcher of ours is there to run.</summary>
    public static bool Ready => Supported && Now() is State.Older or State.Current or State.Newer;

    /// <summary>Whether this process is the Windows launcher: the binary run from <see cref="File"/>.</summary>
    public static bool IsThisProcess =>
        Environment.ProcessPath is { } exe
        && string.Equals(Path.GetFullPath(exe), File, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    /// <summary>The program the launcher runs in a release folder: bin/factory as launcher.sh does, the binary itself on Windows.</summary>
    internal static string Target(string release) =>
        Exe ? new Release(release).Binary : Path.Combine(release, "bin", "factory");

    static bool Runnable(string release) =>
        Exe ? System.IO.File.Exists(Target(release)) : Paths.IsExecutable(Target(release));

    /// <summary>The release the launcher runs where no workspace names one, chosen as launcher.sh does, or null.</summary>
    public static string? Newest(string? dataDir = null)
    {
        dataDir ??= Machine.DataDir;
        if (!Directory.Exists(dataDir)) return null;
        string? newest = null;
        foreach (var dir in Directory.EnumerateDirectories(dataDir))
        {
            var v = Path.GetFileName(dir);
            if (v.StartsWith('.') || !v.All(c => char.IsAsciiDigit(c) || c == '.') || !Runnable(dir)) continue;
            if (newest is null || Release.VersionAtLeast(v, newest)) newest = v;
        }
        return newest;
    }

    /// <summary>What the launcher does: the program to run, or the message to give and the exit code.</summary>
    public sealed record Choice(string? Program, string? Message, int Code);

    [GeneratedRegex("""^toolkit:[ \t]*["']?([^\s#"']*)""", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex ToolkitLine();

    [GeneratedRegex("^[0-9A-Za-z.+-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex VersionChars();

    /// <summary>
    /// The release launcher.sh would run from <paramref name="cwd"/>: the nearest factory.yml's toolkit:, else
    /// the newest installed; for a hook (<paramref name="hook"/>) always the newest, and nothing when none is.
    /// </summary>
    public static Choice Choose(string cwd, bool hook, string dataDir)
    {
        string? version = null, config = null;
        if (!hook && Toolkit.FindUp(cwd, Workspace.ConfigFile) is { } ws)
        {
            config = Path.Combine(ws, Workspace.ConfigFile);
            string text;
            try { text = System.IO.File.ReadAllText(config); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return new(null, $"cannot read {config}: {e.Message}", 1); }
            if (ToolkitLine().Match(text) is { Success: true } m && m.Groups[1].Value.Length > 0) version = m.Groups[1].Value;
        }

        if (version is not null)
        {
            if (version.StartsWith('.') || !VersionChars().IsMatch(version))
                return new(null, $"{config} names a toolkit version that is not one: {version}", 1);
            var release = Path.Combine(dataDir, version);
            if (Runnable(release)) return new(Target(release), null, 0);
            var checkout = $"factory-toolkit-{version}";
            return new(null, string.Join('\n',
                $"{config} names toolkit {version}, which is not installed. To install it:",
                $"  git clone --depth 1 --branch v{version} {Repo} {checkout}",
                $"  {Bootstrap(checkout)}"), 1);
        }

        if (Newest(dataDir) is { } newest) return new(Target(Path.Combine(dataDir, newest)), null, 0);
        return hook
            ? new(null, null, 0)
            : new(null, $"no toolkit release is installed in {dataDir}; install one with a toolkit checkout's {(Exe ? @"tools\factory\bootstrap.ps1" : "tools/factory/bootstrap.sh")}", 1);
    }

    const string Repo = "https://github.com/Retucex/AISoftwareFactory";

    static string Bootstrap(string checkout) => Exe
        ? $@"powershell -ExecutionPolicy Bypass -File {checkout}\tools\factory\bootstrap.ps1"
        : $"sh {checkout}/tools/factory/bootstrap.sh";

    /// <summary>Runs as the launcher: the chosen release's factory with every argument, as a child, and returns its exit code.</summary>
    public static int Run(string[] args)
    {
        var choice = Choose(Directory.GetCurrentDirectory(), args is ["hook", ..], Machine.DataDir);
        if (choice.Message is not null)
            foreach (var line in choice.Message.Split('\n')) Console.Error.WriteLine(line.StartsWith(' ') ? line : "factory: " + line);
        if (choice.Program is null) return choice.Code;

        var psi = new ProcessStartInfo(choice.Program) { UseShellExecute = false };
        foreach (var a in args) psi.ArgumentList.Add(a);
        // Ctrl+C reaches the child too: let it decide, and wait for its exit code.
        Console.CancelKeyPress += (_, e) => e.Cancel = true;
        try
        {
            using var p = Process.Start(psi) ?? throw new InvalidOperationException();
            p.WaitForExit();
            return p.ExitCode;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Console.Error.WriteLine($"factory: cannot run {choice.Program}: {e.Message}");
            return 1;
        }
    }

    /// <summary>Writes the launcher where there is none or an older one; says what it did or why not.</summary>
    /// <param name="binary">The release's factory binary, which the Windows launcher is a copy of.</param>
    public static void Write(Output output, string binary) => WriteTo(File, Exe, binary, output);

    internal static void WriteTo(string file, bool exe, string binary, Output output)
    {
        switch (StateOf(file, exe))
        {
            case State.Foreign:
                output.Warn($"{file} is not the factory's launcher; left as it is");
                return;
            case State.Current or State.Newer:
                output.Ok($"launcher {file} already there");
                return;
        }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            var tmp = file + ".new";
            if (exe)
            {
                if (ExeNumber(binary) is null) { output.Warn($"cannot write the launcher {file}: {binary} is not a factory binary that can be one"); return; }
                System.IO.File.Copy(binary, tmp, overwrite: true);
                MoveAside(file);
            }
            else
            {
                System.IO.File.WriteAllText(tmp, Text, Output.Utf8);
                if (!OperatingSystem.IsWindows())
                    System.IO.File.SetUnixFileMode(tmp, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
                        | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            }
            System.IO.File.Move(tmp, file, overwrite: true);
            output.Ok($"launcher {file}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            output.Warn($"cannot write the launcher {file}: {e.Message}");
        }
    }

    /// <summary>
    /// Windows will not overwrite a program that runs, as the launcher does when install was run through it,
    /// but will rename it: the old copy moves aside and is deleted now or at the next write.
    /// </summary>
    static void MoveAside(string file)
    {
        var dir = Path.GetDirectoryName(file)!;
        foreach (var old in Directory.EnumerateFiles(dir, Path.GetFileName(file) + ".old*"))
            try { System.IO.File.Delete(old); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        if (!System.IO.File.Exists(file)) return;
        var aside = file + ".old";
        for (var n = 2; System.IO.File.Exists(aside); n++) aside = $"{file}.old{n}";
        System.IO.File.Move(file, aside);
        try { System.IO.File.Delete(aside); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    // Another program here may be a large binary: its first bytes are enough.
    static string Head(string file)
    {
        using var s = System.IO.File.OpenRead(file);
        var buffer = new byte[256];
        return Output.Utf8.GetString(buffer, 0, s.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false));
    }

    static int? Number(string text) =>
        text.Split('\n').FirstOrDefault(l => l.StartsWith(Mark, StringComparison.Ordinal)) is { } line
        && int.TryParse(line[Mark.Length..].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : null;

    /// <summary>
    /// The launcher number a factory binary carries: <see cref="ExeMark"/>, stored as UTF-16 as .NET stores its
    /// strings, or null when the file has none. The trailing ';' keeps the digits clear of the string's end.
    /// </summary>
    internal static int? ExeNumber(string file)
    {
        byte[] bytes;
        try { bytes = System.IO.File.ReadAllBytes(file); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
        var prefix = Encoding.Unicode.GetBytes(ExeMark[..(ExeMark.IndexOf(':') + 1)]);
        var span = bytes.AsSpan();
        for (var at = span.IndexOf(prefix); at >= 0; )
        {
            var rest = span[(at + prefix.Length)..];
            var digits = 0;
            while (digits * 2 + 1 < rest.Length && rest[digits * 2] is >= (byte)'0' and <= (byte)'9' && rest[digits * 2 + 1] == 0) digits++;
            // Only the low byte of the closing ';': native AOT need not keep a string's last high byte.
            if (digits > 0 && digits < 9 && digits * 2 < rest.Length && rest[digits * 2] == (byte)';')
                return int.Parse(Encoding.Unicode.GetString(rest[..(digits * 2)]), CultureInfo.InvariantCulture);
            var next = rest.IndexOf(prefix);
            at = next < 0 ? -1 : at + prefix.Length + next;
        }
        return null;
    }
}
