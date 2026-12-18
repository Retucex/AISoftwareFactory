using System.Globalization;
using System.Text.RegularExpressions;
using Factory.Cli.Backlog;

namespace Factory.Cli.Okf;

/// <summary>
/// A notice (docs/conventions.md §4.3): a short, temporary instruction every
/// session loads until it is switched off or its end condition is met.
/// <see cref="Reason"/> says why it is inactive; null means it is active.
/// </summary>
/// <param name="Id">Its path under knowledge/notices/, without .md.</param>
/// <param name="Until">A task ID or `change:&lt;name&gt;`; "" when it has none.</param>
/// <param name="Expires">The last day it applies, as written; "" when it has none.</param>
/// <param name="Repos">The repo docs it is narrowed to; empty for all.</param>
public sealed record Notice(string Id, string Title, string Body, string Until, string Expires,
    IReadOnlyList<string> Repos, string? Reason)
{
    public bool Active => Reason is null;

    /// <summary>What ends an active notice: its until, its expires, both, or `none`.</summary>
    public string WaitsOn => string.Join(", ", new[] { Until, Expires }.Where(s => s.Length > 0)) is { Length: > 0 } s ? s : "none";

    /// <summary>Whether it applies in <paramref name="repo"/> (a repo doc's name); null is the workspace, where every notice does.</summary>
    public bool AppliesIn(string? repo) =>
        repo is null || Repos.Count == 0 || Repos.Contains(repo, StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// Reads a workspace's notices with their effective status. Task statuses and
/// change folder names are read from disk (docs/conventions.md §5.2), because
/// this runs at every session start.
/// </summary>
public static partial class Notices
{
    public const string Folder = "knowledge/notices/";
    public const string ChangePrefix = "change:";

    /// <summary>Every notice in the workspace, by id.</summary>
    public static List<Notice> Load(string ws, DateOnly today)
    {
        var dir = Path.Combine(ws, Folder);
        if (!Directory.Exists(dir)) return [];
        var docs = Directory.EnumerateFiles(dir, "*.md", SearchOption.AllDirectories)
            .Select(f => (Id: Path.GetRelativePath(dir, f).Replace('\\', '/')[..^3], Text: File.ReadAllText(f)))
            .OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
        if (docs.Count == 0) return [];
        var done = DoneTasks(ws);
        var archived = ArchivedChanges(ws);
        return docs.Select(d => Read(d.Id, d.Text, done, archived, today)).OfType<Notice>().ToList();
    }

    /// <summary>One notice from its file's text, or null when it is another type of doc.</summary>
    /// <param name="done">The IDs of the tasks that are Done.</param>
    /// <param name="archived">The names of the changes that are archived.</param>
    public static Notice? Read(string id, string text, IReadOnlySet<string> done, IReadOnlySet<string> archived, DateOnly today)
    {
        var fm = Frontmatter.Parse(text);
        if (fm.Get("type") != "notice") return null;
        var until = Until(fm);
        var expires = fm.Get("expires");
        var title = fm.Get("title");

        string? reason = null;
        if (fm.Get("status") != "active") reason = "switched off";
        else if (done.Contains(until)) reason = $"{until} done";
        else if (until.StartsWith(ChangePrefix, StringComparison.Ordinal) && archived.Contains(until[ChangePrefix.Length..])) reason = $"{until} archived";
        else if (Date(expires) is { } last && today > last) reason = $"expired {expires}";

        return new Notice(id, title.Length > 0 ? title : id, Body(text), until, expires, fm.GetList("repos"), reason);
    }

    /// <summary>What is wrong in a notice's own text, before its until is looked up.</summary>
    public static List<string> Errors(Frontmatter fm, string text)
    {
        var errors = new List<string>();
        if (fm.Get("title") == "") errors.Add("missing title");
        if (Body(text) == "") errors.Add("a notice needs a body: the instruction sessions load");
        var until = Until(fm);
        if (until != "" && !UntilForm().IsMatch(until)) errors.Add($"until must be one task ID or change:<name> (got {until})");
        var expires = fm.Get("expires");
        if (expires != "" && Date(expires) is null) errors.Add("expires must be a YYYY-MM-DD date");
        return errors;
    }

    /// <summary>The until value; several, which no notice may have, joined so the form check rejects them.</summary>
    static string Until(Frontmatter fm) => string.Join(", ", fm.GetList("until"));

    static DateOnly? Date(string s) =>
        DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    /// <summary>The text under the frontmatter.</summary>
    static string Body(string text) => FrontmatterBlock().Replace(text.Replace("\r\n", "\n"), "", 1).Trim();

    static HashSet<string> DoneTasks(string ws)
    {
        var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(Path.Combine(ws, "backlog", "config.yml"))) return done;
        var board = Board.Load(ws, "notices");
        done.UnionWith(board.Tasks.Where(t => Board.Is(t.Status, board.Done)).Select(t => t.Id));
        return done;
    }

    /// <summary>Changes archived in every store that has them; one still active under the same name is not archived.</summary>
    static HashSet<string> ArchivedChanges(string ws)
    {
        var archived = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var active = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var store in LinkCheck.Stores(ws))
        {
            var changes = Path.Combine(store, "openspec", "changes");
            active.UnionWith(Folders(changes).Where(n => n != "archive"));
            archived.UnionWith(Folders(Path.Combine(changes, "archive")).Select(n => DatePrefix().Replace(n, "")));
        }
        archived.ExceptWith(active);
        return archived;
    }

    static IEnumerable<string> Folders(string dir) =>
        Directory.Exists(dir) ? Directory.EnumerateDirectories(dir).Select(Path.GetFileName).OfType<string>() : [];

    // Loose on purpose: an ID with a typo (TASK-4l) has the form, and fails because it names nothing.
    [GeneratedRegex(@"^(change:[^\s,]+|(?!change:|decision-)[A-Za-z][A-Za-z0-9_]*-[^\s,:]+)\z", RegexOptions.IgnoreCase)] private static partial Regex UntilForm();
    [GeneratedRegex(@"\A---[ \t]*\n.*?^---[ \t]*(\n|\z)", RegexOptions.Singleline | RegexOptions.Multiline)] private static partial Regex FrontmatterBlock();
    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}-")] private static partial Regex DatePrefix();
}
