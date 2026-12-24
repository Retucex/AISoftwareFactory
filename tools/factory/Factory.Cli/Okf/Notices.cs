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
/// <param name="UntilMissing">Whether its until has the right form but names no task or change; it then stays active.</param>
public sealed record Notice(string Id, string Title, string Body, string Until, string Expires,
    IReadOnlyList<string> Repos, string? Reason, bool UntilMissing = false)
{
    public bool Active => Reason is null;

    /// <summary>What ends an active notice: its until, its expires, both, or `none`.</summary>
    public string WaitsOn => string.Join(", ", new[] { Until, Expires }.Where(s => s.Length > 0)) is { Length: > 0 } s ? s : "none";

    /// <summary>Whether it applies in <paramref name="repo"/> (a repo doc's name); null is the workspace, where every notice does.</summary>
    public bool AppliesIn(string? repo) =>
        repo is null || Repos.Count == 0 || Repos.Contains(repo, StringComparer.OrdinalIgnoreCase);
}

/// <summary>What an until can name: the tasks on the board and the changes in the workspace's stores, and which of them have ended.</summary>
public sealed record NoticeTargets(IReadOnlySet<string> Tasks, IReadOnlySet<string> Done, IReadOnlySet<string> Changes, IReadOnlySet<string> Archived);

/// <summary>
/// Reads a workspace's notices with their effective status. Task statuses and
/// change folder names are read from disk (docs/conventions.md §5.2), because
/// this runs at every session start.
/// </summary>
public static partial class Notices
{
    public const string Folder = "knowledge/notices/";
    public const string ChangePrefix = "change:";

    /// <summary>Past these, index warns: every session loads every active notice.</summary>
    public const int MaxBody = 300, MaxActive = 10;

    /// <summary>Every notice in the workspace, by id.</summary>
    public static List<Notice> Load(string ws, DateOnly today)
    {
        var dir = Path.Combine(ws, Folder);
        if (!Directory.Exists(dir)) return [];
        var docs = Directory.EnumerateFiles(dir, "*.md", SearchOption.AllDirectories)
            .Select(f => (Id: Path.GetRelativePath(dir, f).Replace('\\', '/')[..^3], Text: File.ReadAllText(f)))
            .OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
        if (docs.Count == 0) return [];
        var targets = LoadTargets(ws);
        return docs.Select(d => Read(d.Id, d.Text, targets, today)).OfType<Notice>().ToList();
    }

    /// <summary>One notice from its file's text, or null when it is another type of doc.</summary>
    public static Notice? Read(string id, string text, NoticeTargets targets, DateOnly today)
    {
        var fm = Frontmatter.Parse(text);
        if (fm.Get("type") != "notice") return null;
        var until = Until(fm);
        var expires = fm.Get("expires");
        var title = fm.Get("title");
        var change = ChangeName(until);

        string? reason = null;
        if (fm.Get("status") != "active") reason = "switched off";
        else if (targets.Done.Contains(until)) reason = $"{until} done";
        else if (change is not null && targets.Archived.Contains(change)) reason = $"{until} archived";
        else if (Date(expires) is { } last && today > last) reason = $"expired {expires}";

        var missing = UntilForm().IsMatch(until) && !(change is null ? targets.Tasks.Contains(until) : targets.Changes.Contains(change));
        return new Notice(id, title.Length > 0 ? title : id, Body(text), until, expires, fm.GetList("repos"), reason, missing);
    }

    /// <summary>
    /// Index's checks: fails a notice whose until names nothing, and warns about
    /// long, too many and inactive ones. Returns the number of failures.
    /// </summary>
    public static int Run(string ws, Output output)
    {
        var notices = Load(ws, ResearchStatus.Today());
        foreach (var n in notices)
        {
            var path = $"{Folder}{n.Id}.md";
            if (n.UntilMissing)
                output.Bad($"{path}: {MissingMessage(n)}");
            if (!n.Active) output.Warn($"notices: {path}: inactive ({n.Reason}), safe to delete");
            else if (LengthWarning(n) is { } warning) output.Warn($"notices: {path}: {warning}");
        }
        var active = notices.Count(n => n.Active);
        if (active > MaxActive) output.Warn($"notices: {active} are active; keep to {MaxActive}, since every session loads them");
        return notices.Count(n => n.UntilMissing);
    }

    /// <summary>The change an until names, or null when it names a task.</summary>
    public static string? ChangeName(string until) =>
        until.StartsWith(ChangePrefix, StringComparison.OrdinalIgnoreCase) ? until[ChangePrefix.Length..] : null;

    /// <summary>What to say of a notice whose until names nothing.</summary>
    public static string MissingMessage(Notice n) =>
        $"until names {n.Until}, which is {(ChangeName(n.Until) is not null ? "no change in the workspace's stores" : "no task on the board")}";

    /// <summary>What to say of a body over <see cref="MaxBody"/>, or null.</summary>
    public static string? LengthWarning(Notice n) => n.Body.EnumerateRunes().Count() is var length && length > MaxBody
        ? $"its body is {length} characters; keep it to {MaxBody}, since every session loads it" : null;

    /// <summary>The doc's text with its frontmatter status set, and nothing else changed.</summary>
    public static string WithStatus(string text, string status)
    {
        var lines = text.Split('\n');
        var end = Array.FindIndex(lines, 1, l => l.TrimEnd() == "---");
        var found = false;
        for (var i = 1; i < end; i++)
        {
            if (!lines[i].StartsWith("status:", StringComparison.Ordinal)) continue;
            lines[i] = StatusValue().Replace(lines[i], $"status: {status}", 1);
            found = true;
        }
        if (!found) lines[0] += $"\nstatus: {status}{(lines[0].EndsWith('\r') ? "\r" : "")}";
        return string.Join('\n', lines);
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

    public static NoticeTargets LoadTargets(string ws)
    {
        HashSet<string> Set() => new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> tasks = Set(), done = Set(), active = Set(), archived = Set();
        if (File.Exists(Path.Combine(ws, "backlog", "config.yml")))
        {
            Add(Board.Load(ws, "notices"));
            foreach (var (_, folder) in Repos.TargetBoards(ws)) Add(Board.Load(folder, "notices"));
        }
        void Add(Board board)
        {
            // An ID the workspace's board has means that task, which was read first.
            var added = board.Tasks.Where(t => !tasks.Contains(t.Id)).ToList();
            tasks.UnionWith(added.Select(t => t.Id));
            done.UnionWith(added.Where(t => Board.Is(t.Status, board.Done)).Select(t => t.Id));
        }
        foreach (var store in LinkCheck.Stores(ws))
        {
            active.UnionWith(LinkCheck.ActiveChanges(store));
            archived.UnionWith(Folders(Path.Combine(store, "openspec", "changes", "archive")).Select(n => DatePrefix().Replace(n, "")));
        }
        // Archived once and open again under the same name: not archived.
        archived.ExceptWith(active);
        active.UnionWith(archived);
        return new NoticeTargets(tasks, done, active, archived);
    }

    static IEnumerable<string> Folders(string dir) =>
        Directory.Exists(dir) ? Directory.EnumerateDirectories(dir).Select(Path.GetFileName).OfType<string>() : [];

    // Loose on purpose: an ID with a typo (TASK-4l) has the form, and fails because it names nothing.
    [GeneratedRegex(@"^(change:[^\s,]+|(?!change:|decision-)[A-Za-z][A-Za-z0-9_]*-[^\s,:]+)\z", RegexOptions.IgnoreCase)] private static partial Regex UntilForm();
    [GeneratedRegex(@"\A---[ \t]*\n.*?^---[ \t]*(\n|\z)", RegexOptions.Singleline | RegexOptions.Multiline)] private static partial Regex FrontmatterBlock();
    [GeneratedRegex(@"^status:[ \t]*[^\s#]*")] private static partial Regex StatusValue();
    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}-")] private static partial Regex DatePrefix();
}
