using System.Text.RegularExpressions;
using Factory.Cli.Commands;

namespace Factory.Cli;

/// <summary>An installed release and what uses it, each worded for the person.</summary>
public sealed record InstalledRelease(string Version, string Dir, IReadOnlyList<string> Users);

/// <summary>
/// The releases in the factory data folder and what uses each (decision-18). `factory releases`
/// deletes by this, so it counts a release as used on any mention, and collects in
/// <see cref="Doubts"/> whatever it could not read: while there is one, no release is unused.
/// </summary>
public sealed partial record Releases(
    string Dir, IReadOnlyList<InstalledRelease> Installed, IReadOnlyList<string> LeftAlone, IReadOnlyList<string> Doubts)
{
    const string Removing = ".removing";

    /// <summary>The releases nothing uses; none while there is a doubt.</summary>
    public IReadOnlyList<InstalledRelease> Unused => Doubts.Count > 0 ? [] : Installed.Where(r => r.Users.Count == 0).ToList();

    [GeneratedRegex(@"^[0-9]+\.[0-9]+\.[0-9]+([-+][0-9A-Za-z.+-]+)?$", RegexOptions.CultureInvariant)]
    private static partial Regex VersionName();

    public static Releases Survey(Toolkit toolkit, string cwd)
    {
        var dir = Path.GetFullPath(Machine.DataDir);
        var leftAlone = new List<string>();
        var doubts = new List<string>();
        var found = new List<string>();
        // Where each user is, and the texts of it that may name a release's folder.
        var texts = new List<(string Who, IEnumerable<string> Texts)>();
        var named = new List<(string Who, string Version)>();

        if (Directory.Exists(dir))
            foreach (var entry in new DirectoryInfo(dir).EnumerateFileSystemInfos().OrderBy(e => e.Name, StringComparer.Ordinal))
            {
                if (entry.LinkTarget is not null) texts.Add(($"the link {entry.FullName}", [entry.FullName]));
                if (entry.Name.StartsWith('.') && entry.Name.Contains(Removing, StringComparison.Ordinal))
                    leftAlone.Add($"{entry.FullName} left alone: a removal that did not finish; delete it by hand");
                else if (!VersionName().IsMatch(entry.Name)) continue;
                else if (WhyNotRelease(entry) is { } why) leftAlone.Add($"{entry.FullName} left alone: {why}");
                else found.Add(entry.Name);
            }

        named.Add(("this factory's version", toolkit.Version));
        if (Environment.ProcessPath is { } exe) texts.Add(("this factory runs from it", [exe]));
        if (Launcher.Newest() is { } newest) named.Add(("the newest, which the launcher runs outside a workspace", newest));
        texts.Add(("this shell's PATH", (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)));

        foreach (var ws in WorkspacePaths(cwd, doubts))
        {
            if (ToolkitOf(ws, doubts) is { } version) named.Add(($"workspace {ws}", version));
            var claude = Path.Combine(ws, "CLAUDE.md");
            if (Read(claude, doubts) is { } text) texts.Add(($"workspace {ws}: its CLAUDE.md names this folder (factory refresh updates it)", [text]));
        }
        foreach (var (file, strings) in AdapterCommand.SettingsTexts(doubts))
            texts.Add(($"{file} names its folder", strings));
        // Our launcher names no release; another program or link there may.
        if (Launcher.Now() == Launcher.State.Foreign && !Directory.Exists(Launcher.File) && Read(Launcher.File, doubts) is { } launcher)
            texts.Add(($"{Launcher.File} runs it", [Launcher.File, launcher]));

        var resolved = texts.Select(t => (t.Who, Texts: t.Texts.SelectMany(WithTargets).ToList())).ToList();
        var installed = found.Select(v =>
        {
            return new InstalledRelease(v, Path.Combine(dir, v),
                named.Where(n => n.Version == v).Select(n => n.Who)
                    .Concat(resolved.Where(t => t.Texts.Any(s => Names(s, v))).Select(t => t.Who)).Distinct().ToList());
        }).ToList();
        installed.Sort((a, b) => (Release.VersionAtLeast(a.Version, b.Version), Release.VersionAtLeast(b.Version, a.Version)) switch
        {
            (true, true) => string.CompareOrdinal(a.Version, b.Version), // 0.6.0 and 0.6.0-rc1
            (true, _) => -1,
            _ => 1,
        });
        return new Releases(dir, installed, leftAlone, doubts);
    }

    /// <summary>Why a version-named entry is no release folder, or null when it is one.</summary>
    static string? WhyNotRelease(FileSystemInfo entry)
    {
        if (entry.LinkTarget is not null) return "it is a link";
        if (entry is not DirectoryInfo) return "it is not a folder";
        try
        {
            var says = Toolkit.Load(Path.Combine(entry.FullName, "toolkit")).Version;
            return says == entry.Name ? null : $"its lockfile says toolkit {says}";
        }
        catch (Exception e) when (e is FactoryException or IOException or UnauthorizedAccessException)
        {
            return "not a complete release (no readable toolkit/factory.lock.yml)";
        }
    }

    /// <summary>The listed workspaces, and the one <paramref name="cwd"/> is in.</summary>
    static List<string> WorkspacePaths(string cwd, List<string> doubts)
    {
        var paths = Read(Machine.WorkspacesFile, doubts) is null ? [] : Machine.Workspaces().ToList();
        if (Toolkit.FindUp(cwd, Workspace.ConfigFile) is { } here && !paths.Contains(here)) paths.Add(here);
        return paths;
    }

    static string? ToolkitOf(string ws, List<string> doubts)
    {
        var file = Path.Combine(ws, Workspace.ConfigFile);
        var fix = $"restore it or, if the workspace is gone, delete its line from {Machine.WorkspacesFile}";
        try
        {
            if (Yaml.Load(file).Scalar("toolkit") is { } version) return version;
            doubts.Add($"{ws}: its factory.yml names no toolkit version; add a toolkit: line");
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { doubts.Add($"{ws} has no factory.yml; {fix}"); }
        catch (Exception e) when (e is FactoryException or IOException or UnauthorizedAccessException) { doubts.Add($"{ws}: cannot read its factory.yml ({e.Message}); {fix}"); }
        return null;
    }

    /// <summary>A file's text; null when there is none, and when it cannot be read, which adds a doubt.</summary>
    internal static string? Read(string file, List<string> doubts)
    {
        try { return File.ReadAllText(file); }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException && new FileInfo(file).LinkTarget is null) { return null; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            doubts.Add($"{file} cannot be read: {e.Message}");
            return null;
        }
    }

    /// <summary>A text, and where each path in it that exists really leads, so a link to a release counts too.</summary>
    static IEnumerable<string> WithTargets(string text)
    {
        yield return text;
        if (text.Length > 4096) yield break; // a whole file, not a setting
        foreach (var path in text.Split(['"', '\'', ' ', '\n', '=', ';', '(', ')']).Append(text).Where(p => Path.IsPathFullyQualified(p) && Path.Exists(p)))
        {
            string real;
            try { real = Paths.Real(path); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { continue; }
            yield return real;
        }
    }

    /// <summary>
    /// Whether <paramref name="text"/> holds a path with a folder named <paramref name="version"/>, after a / or,
    /// as Windows writes paths, a \. It does not look at what comes before, since a setting may spell the data
    /// folder with ~, $HOME or a link.
    /// </summary>
    static bool Names(string text, string version) => Names(text, version, '/') || Names(text, version, '\\');

    static bool Names(string text, string version, char separator)
    {
        var name = separator + version;
        for (var at = text.IndexOf(name, StringComparison.Ordinal); at >= 0; at = text.IndexOf(name, at + 1, StringComparison.Ordinal))
        {
            var end = at + 1 + version.Length;
            bool Word(int i) => i < text.Length && (char.IsAsciiLetterOrDigit(text[i]) || text[i] is '-' or '+');
            if (!Word(end) && !(end < text.Length && text[end] == '.' && Word(end + 1))) return true;
        }
        return false;
    }

    /// <summary>The bytes in a folder's files, links left out.</summary>
    public static long Size(string dir)
    {
        long total = 0;
        try
        {
            foreach (var e in new DirectoryInfo(dir).EnumerateFileSystemInfos())
                if (e.LinkTarget is null) total += e is FileInfo f ? f.Length : Size(e.FullName);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return total;
    }

    /// <summary>
    /// Clears the read-only mark of each file in a folder, as git sets on its objects, which Windows will not delete
    /// with it. It does not go through links, so nothing outside changes.
    /// </summary>
    static void ClearReadOnly(string dir)
    {
        if (!OperatingSystem.IsWindows()) return; // elsewhere the folder's own rights decide
        foreach (var e in new DirectoryInfo(dir).EnumerateFileSystemInfos())
        {
            if (e.LinkTarget is not null) continue;
            if (e is DirectoryInfo) ClearReadOnly(e.FullName);
            else if (e.Attributes.HasFlag(FileAttributes.ReadOnly)) e.Attributes &= ~FileAttributes.ReadOnly;
        }
    }

    /// <summary>
    /// Deletes a release's folder, links in it but not what they point at. It is renamed first, so one
    /// only partly deleted is not taken for an installed release. Throws with what is left.
    /// </summary>
    public static void Remove(InstalledRelease release)
    {
        var parent = Path.GetDirectoryName(release.Dir)!;
        var doomed = Path.Combine(parent, $".{release.Version}{Removing}");
        for (var n = 2; Path.Exists(doomed); n++) doomed = Path.Combine(parent, $".{release.Version}{Removing}-{n}");
        try { Directory.Move(release.Dir, doomed); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException($"{release.Version}: cannot remove {release.Dir}: {e.Message}");
        }
        try
        {
            ClearReadOnly(doomed);
            Directory.Delete(doomed, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException($"{release.Version}: no longer installed, but part of it is left; delete {doomed} by hand ({e.Message})");
        }
    }
}
