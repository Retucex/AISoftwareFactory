using System.Text.RegularExpressions;

namespace Factory.Cli.Backlog;

/// <summary>
/// A task's `documentation` paths: whether each names a file or folder, for
/// `factory index`, and where a path into an archived change moved to, for
/// `factory relink`. Read from the task files, since `backlog task list --json`
/// gives no documentation (docs/conventions.md §5.2). Changes nothing.
/// </summary>
public static partial class TaskDocs
{
    /// <summary>Prints a warning per documentation path on the workspace's board that names nothing; never a --check failure.
    /// With <paramref name="repo"/>, <paramref name="ws"/> is that repo's checkout (footprint full) and a path may also name a file of its <paramref name="workspace"/>.</summary>
    public static void Run(string ws, Output output, string? repo = null, string? workspace = null)
    {
        if (!File.Exists(Path.Combine(ws, "backlog", "config.yml"))) return;
        List<string> missing;
        try { missing = Missing(ws, Board.Load(ws, "index").Tasks, Repos.Registered(ws), r => Repos.Checkout(ws, r), workspace); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException("index: reading backlog/ failed");
        }
        foreach (var m in missing) output.Warn($"tasks: {(repo is null ? "" : repo + ": ")}{m}");
    }

    /// <summary>One message per documentation path that names nothing, in board order.</summary>
    public static List<string> Missing(string ws, IReadOnlyList<BacklogTask> tasks, IReadOnlyList<Repos.RepoDoc> repos, Func<Repos.RepoDoc, string?> checkout, string? workspace = null)
    {
        var messages = new List<string>();
        foreach (var t in tasks.Order(IdOrder.Instance))
        {
            List<string>? roots = null;
            foreach (var doc in t.Documentation ?? [])
            {
                if (LocalPath(doc) is not { } path || Exists(ws, path)) continue;
                if (roots is null)
                {
                    roots = workspace is null ? [ws] : [ws, workspace];
                    foreach (var r in repos.Where(r => t.Labels.Contains(r.Id, StringComparer.OrdinalIgnoreCase)))
                    {
                        roots.Add(Path.Combine(ws, "targets", r.Id));
                        // A checkout this machine does not have is null: the path may be there, so it is not reported.
                        roots.Add(checkout(r)!);
                    }
                }
                if (roots.Any(r => r is null || Exists(r, path))) continue;
                var change = ChangePath().Match(path) is { Success: true } m && roots.Any(r => ArchiveFolder(Path.Combine(r, m.Groups["store"].Value), m.Groups["change"].Value) is not null)
                    ? m.Groups["change"].Value : null;
                messages.Add($"{t.Id}'s documentation {doc} does not exist"
                    + (change is null ? "" : $": change {change} is archived, so run factory relink {change}"));
            }
        }
        return messages;
    }

    /// <summary>
    /// Where <paramref name="doc"/>, a path into active change <paramref name="change"/>, is once it is archived as
    /// <paramref name="folder"/>; null for any other path. <paramref name="repo"/> is the store's targets/ folder name, null for another store.
    /// A path that starts with targets/ must name that store.
    /// </summary>
    public static string? Moved(string doc, string change, string folder, string? repo)
    {
        if (LocalPath(doc) is null || ChangePath().Match(doc) is not { Success: true } m) return null;
        if (!string.Equals(m.Groups["change"].Value, change, StringComparison.Ordinal)) return null;
        var store = m.Groups["store"].Value;
        if (store.Length > 0 && store != $"targets/{repo}/") return null;
        var g = m.Groups["change"];
        return doc[..g.Index] + "archive/" + folder + doc[(g.Index + g.Length)..];
    }

    /// <summary>The newest folder of archived change <paramref name="change"/> in <paramref name="store"/> (`2026-12-19-add-imu`), or null.</summary>
    public static string? ArchiveFolder(string store, string change)
    {
        var dir = Path.Combine(store, "openspec", "changes", "archive");
        if (!Directory.Exists(dir)) return null;
        return Directory.EnumerateDirectories(dir).Select(Path.GetFileName).OfType<string>()
            .Where(n => Dated().Match(n) is { Success: true } d && d.Groups[1].Value == change)
            .Order(StringComparer.Ordinal).LastOrDefault();
    }

    /// <summary>A documentation entry as a relative path with no `#anchor`; null for a URL, an absolute path or nothing.</summary>
    static string? LocalPath(string doc)
    {
        var path = doc.Split('#')[0].Trim();
        return path.Length == 0 || path.Contains("://", StringComparison.Ordinal) || path.StartsWith('~') || Path.IsPathRooted(path) ? null : path;
    }

    static bool Exists(string root, string path) => Path.Exists(Path.Combine(root, path));

    [GeneratedRegex(@"^(?:\./)?(?<store>targets/[^/]+/)?openspec/changes/(?<change>(?!archive(?:/|$))[^/#]+)")] private static partial Regex ChangePath();
    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}-(.+)$")] private static partial Regex Dated();
}
