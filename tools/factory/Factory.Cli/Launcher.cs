using System.Globalization;

namespace Factory.Cli;

/// <summary>
/// The launcher, ~/.local/bin/factory (decision-18): a small script that runs the release the
/// nearest factory.yml names, so nothing else has to name a release's folder. Linux and macOS; Windows until TASK-182.
/// </summary>
public static class Launcher
{
    const string Mark = "# factory-launcher ";

    public enum State { Missing, Older, Current, Newer, Foreign }

    public static bool Supported => !OperatingSystem.IsWindows();

    static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin");

    public static string File => Path.Combine(Dir, "factory");

    /// <summary>The line a shell profile needs when <see cref="Dir"/> is not on PATH.</summary>
    public const string PathLine = "export PATH=\"$HOME/.local/bin:$PATH\"";

    public static bool OnPath =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Any(d => d.TrimEnd('/') == Dir);

    /// <summary>The launcher this binary holds.</summary>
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

    /// <summary>What is at <see cref="File"/>. A link counts as someone else's: writing through it would change its target.</summary>
    public static State Now()
    {
        var info = new FileInfo(File);
        if (info.LinkTarget is not null || Directory.Exists(File)) return State.Foreign;
        if (!info.Exists) return State.Missing;
        if (Number(Head(File)) is not { } found) return State.Foreign;
        var own = Number(Text) ?? 0;
        return found < own ? State.Older : found > own ? State.Newer : State.Current;
    }

    /// <summary>Whether a launcher of ours is there to run.</summary>
    public static bool Ready => Supported && Now() is State.Older or State.Current or State.Newer;

    /// <summary>The release the launcher runs where no workspace names one, chosen as launcher.sh does, or null.</summary>
    public static string? Newest()
    {
        if (!Directory.Exists(Machine.DataDir)) return null;
        string? newest = null;
        foreach (var dir in Directory.EnumerateDirectories(Machine.DataDir))
        {
            var v = Path.GetFileName(dir);
            if (v.StartsWith('.') || !v.All(c => char.IsAsciiDigit(c) || c == '.') || !Paths.IsExecutable(Path.Combine(dir, "bin", "factory"))) continue;
            if (newest is null || Release.VersionAtLeast(v, newest)) newest = v;
        }
        return newest;
    }

    /// <summary>Writes the launcher where there is none or an older one; says what it did or why not.</summary>
    public static void Write(Output output)
    {
        switch (Now())
        {
            case State.Foreign:
                output.Warn($"{File} is not the factory's launcher; left as it is");
                return;
            case State.Current or State.Newer:
                output.Ok($"launcher {File} already there");
                return;
        }
        try
        {
            Directory.CreateDirectory(Dir);
            var tmp = File + ".new";
            System.IO.File.WriteAllText(tmp, Text, Output.Utf8);
            if (!OperatingSystem.IsWindows())
                System.IO.File.SetUnixFileMode(tmp, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
                    | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            System.IO.File.Move(tmp, File, overwrite: true);
            output.Ok($"launcher {File}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            output.Warn($"cannot write the launcher {File}: {e.Message}");
        }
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
}
