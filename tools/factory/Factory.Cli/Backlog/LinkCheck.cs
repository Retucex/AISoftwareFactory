using System.Text.Json;
using System.Text.RegularExpressions;

namespace Factory.Cli.Backlog;

/// <summary>
/// Backlog.md tasks and OpenSpec changes are joined only by the change-name
/// label (workflow.md §2, §4). This reports two drifts between them, reading
/// both tools through their CLIs and changing nothing:
/// (1) a task label that names no change, active or archived, and is no other
/// known label (a typo or a renamed change); (2) an archived change with slice
/// tasks still open. It also reports (3) a spec or change that `openspec validate`
/// rejects, in any store, and warns about (4) open tasks with no acceptance
/// criteria, and (5) open tasks that say neither which repo they belong to nor that
/// they are global. Run by `factory index`.
/// </summary>
public static partial class LinkCheck
{
    /// <summary>Labels the workflow defines (workflow.md §3, §4), never change names.</summary>
    static readonly string[] WorkflowLabels =
        ["ready-for-agent", "ready-for-human", "needs-triage", "needs-info", "wontfix", "map", "research", "prototype", "grilling", "task", ItemOwners.GlobalLabel];

    /// <summary>Labels of tasks whose shape the tracker doc's wayfinding section sets, or that nobody has triaged yet: they need no criteria.</summary>
    static readonly string[] NoCriteriaLabels = ["map", "research", "prototype", "grilling", "task", "needs-triage"];

    /// <summary>One task as `backlog task list --json` gives it; Criteria is null when it gives no count.</summary>
    public sealed record TaskRow(string Id, string Status, IReadOnlyList<string> Labels, int? Criteria = null);

    /// <summary>One change as `openspec list --all --json` gives it, its date prefix removed when archived.</summary>
    public sealed record ChangeRow(string Name, bool Archived);

    /// <summary>One item `openspec validate --all --json` rejects: its type, id and ERROR messages.</summary>
    public sealed record InvalidItem(string Type, string Id, IReadOnlyList<string> Errors);

    /// <summary>
    /// Checks the workspace's board, with its repos' boards in targets/, against its stores and prints what drifted.
    /// Returns the number of drifts; 0 when there is no board or a tool is missing.
    /// <paramref name="repo"/> is set when <paramref name="ws"/> is the checkout of a repo at
    /// footprint full, whose own board and store these are: each line then names it.
    /// </summary>
    public static int Run(string ws, Output output, bool strict, ToolReads reads, string? repo = null)
    {
        var of = repo is null ? "" : repo + ": ";
        if (!File.Exists(Path.Combine(ws, "backlog", "config.yml"))) return 0;
        if (Find("backlog") is not { } backlog)
        {
            output.Warn($"links: {of}not checked: {Missing("backlog")}");
            return 0;
        }
        var stores = Stores(ws);
        string? openspec = null;
        if (stores.Count > 0 && (openspec = Find("openspec")) is null)
        {
            output.Warn($"links: {of}not checked: {Missing("openspec")}");
            return 0;
        }

        // Side by side: none of these waits on another.
        List<(string? Repo, string Folder)> boards = [(null, ws), .. repo is null ? Cli.Repos.TargetBoards(ws).Select(b => ((string?)b.Id, b.Folder)) : []];
        foreach (var (_, folder) in boards)
        {
            reads.Start(backlog, folder, "task", "list", "--json");
            reads.Start(backlog, folder, "config", "get", "statuses");
            reads.Start(backlog, folder, "config", "get", "labels");
        }
        foreach (var s in stores)
        {
            reads.Start(openspec!, s, "list", "--all", "--json");
            reads.Start(openspec!, s, ValidateAll);
        }

        string DoneOn(string folder) => SplitList(reads.Call(backlog, folder, "config", "get", "statuses")) is { Count: > 0 } s ? s[^1] : "Done";
        var done = DoneOn(ws);
        var own = ParseTasks(reads.Call(backlog, ws, "task", "list", "--json"));
        // A task on a repo's board counts as labelled with the repo, and as done by the last status of its own board.
        var targets = boards.Skip(1).Select(b => (b.Repo, b.Folder, Done: DoneOn(b.Folder), Tasks: ParseTasks(reads.Call(backlog, b.Folder, "task", "list", "--json"))))
            .Select(b => (b.Repo, b.Folder, Tasks: b.Tasks.Select(t => t with { Labels = [.. t.Labels, b.Repo!], Status = Board.Is(t.Status, b.Done) ? done : t.Status }).ToList())).ToList();
        List<TaskRow> tasks = [.. own, .. targets.SelectMany(b => b.Tasks)];
        var configured = boards.SelectMany(b => SplitList(reads.Call(backlog, b.Folder, "config", "get", "labels"))).ToList();
        var changes = stores.SelectMany(s => ParseChanges(reads.Call(openspec!, s, "list", "--all", "--json"))).ToList();
        var repos = Repos(ws);

        var problems = Check(tasks, done, changes, configured, [.. repos.Select(r => r.Name), .. repo is null ? Array.Empty<string>() : [repo]],
            repos.Where(r => r.Footprint is "specs" or "full").Select(r => r.Name).ToList());
        foreach (var p in problems)
            if (strict) output.Bad($"links: {of}{p}"); else output.Warn($"links: {of}{p}");
        if (problems.Count == 0)
            output.Ok($"links: {of}{tasks.Count} task(s) and {changes.Count} change(s) agree");

        var invalid = stores.SelectMany(s => Invalid(repo is null ? StoreName(ws, s) : "its store", ParseValidation(Validate(openspec!, s, reads)))).ToList();
        foreach (var p in invalid)
            if (strict) output.Bad($"openspec: {of}{p}"); else output.Warn($"openspec: {of}{p}");
        if (stores.Count > 0 && invalid.Count == 0)
            output.Ok($"openspec: {of}{stores.Count} store(s) validate");

        // A change may wait for its release on purpose, so this never fails --check.
        foreach (var p in Finished(tasks, done, changes)) output.Warn($"openspec: {of}{p}{(repo is null ? "" : $" (in {ws})")}");
        // A warning even with --check, so a board with older tasks does not start failing CI.
        foreach (var p in NoCriteria(own, done)) output.Warn($"tasks: {of}{p}");
        foreach (var b in targets)
            foreach (var p in NoCriteria(b.Tasks, done)) output.Warn($"tasks: {b.Repo}: {p} (in {b.Folder})");
        // On a repo's own board every task is that repo's.
        if (repo is null)
            foreach (var p in Owners(own, done, repos.Select(r => r.Name).ToList()).Concat(OnWrongBoard(own, done, repos.Select(r => r.Name).ToList(), targets.ToDictionary(b => b.Repo!, b => b.Folder))))
                output.Warn($"tasks: {p}");
        return problems.Count + invalid.Count;
    }

    /// <summary>
    /// Active changes with at least one slice task, every one of them done: ready
    /// for release (workflow.md §2.6). One message each, by name.
    /// </summary>
    public static List<string> Finished(IReadOnlyList<TaskRow> tasks, string done, IReadOnlyList<ChangeRow> changes) =>
        changes.Where(c => !c.Archived).Select(c => c.Name).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal)
            .Select(c => (Name: c, Slices: SliceStatuses(c, tasks.Select(t => (t.Status, t.Labels)))))
            .Where(c => AllDone(c.Slices, done))
            .Select(c => $"change {c.Name} has all {c.Slices.Count} slice(s) {done}: release it with factory tasks-md {c.Name}, openspec archive {c.Name}, then factory relink {c.Name}")
            .ToList();

    /// <summary>The status of each slice task of a change: the tasks labelled with its name.</summary>
    internal static List<string> SliceStatuses(string change, IEnumerable<(string Status, IReadOnlyList<string> Labels)> tasks) =>
        tasks.Where(t => t.Labels.Contains(change, StringComparer.OrdinalIgnoreCase)).Select(t => t.Status).ToList();

    /// <summary>The finished-change rule: at least one slice, and every one done.</summary>
    internal static bool AllDone(IReadOnlyList<string> slices, string done) =>
        slices.Count > 0 && slices.All(s => string.Equals(s, done, StringComparison.OrdinalIgnoreCase));

    /// <summary>Open tasks with no acceptance criteria (templates/task.md), one message each, in board order.</summary>
    public static List<string> NoCriteria(IReadOnlyList<TaskRow> tasks, string done)
    {
        var cmp = StringComparer.OrdinalIgnoreCase;
        return tasks.Where(t => t.Criteria == 0 && !cmp.Equals(t.Status, done) && !t.Labels.Any(l => NoCriteriaLabels.Contains(l, cmp)))
            .Select(t => t.Id).Order(Comparer<string>.Create((a, b) => IdOrder.Compare(a, b)))
            .Select(id => $"{id} has no acceptance criteria; add one with backlog task edit {id} --ac \"<criterion>\"")
            .ToList();
    }

    /// <summary>
    /// Open tasks of a workspace's board that name no repo and are not global, or are both, one message each, in
    /// board order; none when it registers no repo.
    /// </summary>
    public static List<string> Owners(IReadOnlyList<TaskRow> tasks, string done, IReadOnlyList<string> repos)
    {
        if (repos.Count == 0) return [];
        const string global = ItemOwners.GlobalLabel;
        var cmp = StringComparer.OrdinalIgnoreCase;
        var owners = new ItemOwners(repos);
        return tasks.Where(t => !cmp.Equals(t.Status, done)).OrderBy(t => t.Id, Comparer<string>.Create((a, b) => IdOrder.Compare(a, b)))
            .Select(t => (t.Id, Owner: owners.OfTask(t.Labels), Marked: t.Labels.Contains(global, cmp)))
            .Where(t => t.Owner.Unassigned || (t.Marked && !t.Owner.Global))
            .Select(t => t.Owner.Unassigned
                ? $"{t.Id} names no repo and is not {global}; add its repo's name, or {global} when it belongs to none, with backlog task edit {t.Id} --add-label <label>"
                : $"{t.Id} is labelled {global} and {string.Join(", ", t.Owner.Repos)}, which do not combine; remove {global}, or the repo when it belongs to none, with backlog task edit {t.Id} --remove-label <label>")
            .ToList();
    }

    /// <summary>
    /// Open tasks of the workspace's board that belong to one repo, whose own board <paramref name="boards"/> gives by
    /// name with its folder: one message each, in board order.
    /// </summary>
    public static List<string> OnWrongBoard(IReadOnlyList<TaskRow> tasks, string done, IReadOnlyList<string> repos, IReadOnlyDictionary<string, string> boards)
    {
        var owners = new ItemOwners(repos);
        return tasks.Where(t => !Board.Is(t.Status, done)).OrderBy(t => t.Id, Comparer<string>.Create((a, b) => IdOrder.Compare(a, b)))
            .Select(t => (t.Id, owners.OfTask(t.Labels).Repos))
            .Where(t => t.Repos is [var one] && boards.ContainsKey(one))
            .Select(t => $"{t.Id} is labelled {t.Repos[0]}, which has its own board in {boards[t.Repos[0]]}: create it there and archive this one, or finish it here")
            .ToList();
    }

    /// <summary>One message per rejected item: `spec motor in targets/pilot does not validate: &lt;first error&gt;`.</summary>
    public static IEnumerable<string> Invalid(string store, IReadOnlyList<InvalidItem> items) =>
        items.OrderBy(i => i.Type, StringComparer.Ordinal).ThenBy(i => i.Id, StringComparer.Ordinal).Select(i =>
            $"{i.Type} {i.Id} in {store} does not validate: {(i.Errors.Count > 0 ? i.Errors[0] : "no error given")}"
            + (i.Errors.Count > 1 ? $" (and {i.Errors.Count - 1} more error(s); run openspec validate {i.Id} --type {i.Type} there)" : ""));

    /// <summary>`targets/pilot`, or `the workspace store` for the workspace's own.</summary>
    static string StoreName(string ws, string store) =>
        Path.GetFullPath(store) == Path.GetFullPath(ws) ? "the workspace store" : Path.GetRelativePath(ws, store).Replace('\\', '/');

    static readonly string[] ValidateAll = ["validate", "--all", "--json", "--no-interactive"];

    /// <summary>openspec validate exits 1 when an item fails, so its JSON is read whatever the exit code.</summary>
    static string Validate(string openspec, string store, ToolReads reads)
    {
        var (code, stdout, stderr) = reads.Run(openspec, store, ValidateAll);
        if (code is 0 or 1 && stdout.TrimStart().StartsWith('{')) return stdout;
        throw new FactoryException($"openspec: openspec validate --all failed in {store}: {(stdout + stderr).Trim()}");
    }

    public static List<InvalidItem> ParseValidation(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.GetProperty("items").EnumerateArray()
                .Where(i => !(i.TryGetProperty("valid", out var v) && v.ValueKind == JsonValueKind.True))
                .Select(i => new InvalidItem(
                    i.TryGetProperty("type", out var t) ? t.GetString() ?? "item" : "item",
                    i.GetProperty("id").GetString() ?? "",
                    i.TryGetProperty("issues", out var issues) && issues.ValueKind == JsonValueKind.Array
                        ? issues.EnumerateArray()
                            .Where(x => x.TryGetProperty("level", out var l) && l.GetString() == "ERROR")
                            .Select(x => x.TryGetProperty("message", out var m) ? m.GetString() ?? "" : "")
                            .Where(m => m.Length > 0).ToList()
                        : []))
                .ToList();
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FactoryException("openspec: openspec validate --all --json gave output this toolkit cannot read");
        }
    }

    /// <summary>The drifts, as messages, in a stable order.</summary>
    public static List<string> Check(IReadOnlyList<TaskRow> tasks, string done, IReadOnlyList<ChangeRow> changes,
        IReadOnlyList<string> configured, IReadOnlyList<string> repos, IReadOnlyList<string> unreachableRepos)
    {
        var cmp = StringComparer.OrdinalIgnoreCase;
        var active = changes.Where(c => !c.Archived).Select(c => c.Name).ToHashSet(cmp);
        var archived = changes.Where(c => c.Archived && !active.Contains(c.Name)).Select(c => c.Name).ToHashSet(cmp);
        var known = WorkflowLabels.Concat(configured).Concat(repos).Concat(active).Concat(archived).ToHashSet(cmp);
        var problems = new List<string>();

        // One line per unknown label, naming the tasks that carry it.
        var unknown = tasks
            // Its change may live in a repo at footprint specs or full, whose store this board's check does not read.
            .Where(t => !t.Labels.Any(l => unreachableRepos.Contains(l, cmp)))
            .SelectMany(t => t.Labels.Where(l => !known.Contains(l)).Select(l => (Label: l, t.Id)))
            .GroupBy(x => x.Label, cmp).OrderBy(g => g.Key, StringComparer.Ordinal);
        foreach (var g in unknown)
        {
            var near = active.Concat(archived).Where(c => Distance(c.ToLowerInvariant(), g.Key.ToLowerInvariant()) <= Math.Max(2, c.Length / 4))
                .Order(StringComparer.Ordinal).FirstOrDefault();
            problems.Add($"label {g.Key} on {Ids(g.Select(x => x.Id))} names no OpenSpec change, repo or configured label"
                + (near is null ? "" : $" (did you mean {near}?)"));
        }
        foreach (var c in archived.Order(StringComparer.Ordinal))
        {
            var open = tasks.Where(t => t.Labels.Contains(c, cmp) && !string.Equals(t.Status, done, StringComparison.OrdinalIgnoreCase))
                .Select(t => t.Id).ToList();
            if (open.Count > 0) problems.Add($"change {c} is archived but {Ids(open)} labelled with it {(open.Count == 1 ? "is" : "are")} not {done}");
        }
        return problems;
    }

    /// <summary>`T-1, T-2, T-3 and 4 more`: IDs in board order, at most five.</summary>
    static string Ids(IEnumerable<string> ids)
    {
        var all = ids.Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(Comparer<string>.Create((a, b) => IdOrder.Compare(a, b))).ToList();
        return string.Join(", ", all.Take(5)) + (all.Count > 5 ? $" and {all.Count - 5} more" : "");
    }

    /// <summary>The workspace's own store and each targets/&lt;repo&gt;/ store: folders with openspec/.</summary>
    internal static List<string> Stores(string ws)
    {
        var stores = new List<string>();
        if (Directory.Exists(Path.Combine(ws, "openspec"))) stores.Add(ws);
        var targets = Path.Combine(ws, "targets");
        if (Directory.Exists(targets))
            stores.AddRange(Directory.EnumerateDirectories(targets).Where(d => Directory.Exists(Path.Combine(d, "openspec"))).Order(StringComparer.Ordinal));
        return stores;
    }

    /// <summary>
    /// A store's active changes, by name: the folders under openspec/changes/ but
    /// archive/, as `openspec list` finds them, read with no Node start-up.
    /// </summary>
    internal static List<string> ActiveChanges(string store)
    {
        var dir = Path.Combine(store, "openspec", "changes");
        if (!Directory.Exists(dir)) return [];
        return Directory.EnumerateDirectories(dir).Select(Path.GetFileName).OfType<string>()
            .Where(n => n != "archive").Order(StringComparer.Ordinal).ToList();
    }

    /// <summary>Registered repos: knowledge/repos/&lt;name&gt;.md and its footprint.</summary>
    static List<(string Name, string Footprint)> Repos(string ws)
    {
        var dir = Path.Combine(ws, "knowledge", "repos");
        if (!Directory.Exists(dir)) return [];
        return Directory.EnumerateFiles(dir, "*.md")
            .Select(f => (Path.GetFileNameWithoutExtension(f), FlatYaml.GetScalar(File.ReadAllText(f), "footprint") ?? "none"))
            .ToList();
    }

    public static List<TaskRow> ParseTasks(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.GetProperty("tasks").EnumerateArray()
                .Where(t => !(t.TryGetProperty("archived", out var a) && a.ValueKind == JsonValueKind.True))
                .Select(t => new TaskRow(
                    t.GetProperty("id").GetString() ?? "",
                    t.TryGetProperty("status", out var s) ? s.GetString() ?? "" : "",
                    t.TryGetProperty("labels", out var l) && l.ValueKind == JsonValueKind.Array
                        ? l.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x.Length > 0).ToList() : [],
                    t.TryGetProperty("acceptanceCriteriaCount", out var n) && n.ValueKind == JsonValueKind.Number ? n.GetInt32() : null))
                .ToList();
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FactoryException("links: backlog task list --json gave output this toolkit cannot read");
        }
    }

    public static List<ChangeRow> ParseChanges(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.GetProperty("changes").EnumerateArray().Select(c =>
            {
                var name = c.GetProperty("name").GetString() ?? "";
                var archived = c.TryGetProperty("archived", out var a) && a.ValueKind == JsonValueKind.True;
                return new ChangeRow(archived ? DatePrefix().Replace(name, "") : name, archived);
            }).ToList();
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FactoryException("links: openspec list --all --json gave output this toolkit cannot read");
        }
    }

    /// <summary>`a, b, c` as backlog config get prints a list; empty for nothing.</summary>
    internal static List<string> SplitList(string s) =>
        s.Trim().Trim('[', ']').Split(',').Select(x => x.Trim().Trim('"', '\'')).Where(x => x.Length > 0).ToList();

    internal static string Call(string tool, string cwd, params string[] args) =>
        ToolReads.Output(Machine.RunSplit(tool, cwd, args), tool, cwd, args);

    /// <summary>A program on PATH (as `factory env` sets it), else in the installed release.</summary>
    /// <summary>
    /// Why <paramref name="name"/> (a pinned tool) was found neither on PATH nor in the release, and the
    /// command that fixes it, by full path so it works where no bare factory is on PATH (TASK-171).
    /// </summary>
    internal static string Missing(string name)
    {
        Toolkit toolkit;
        try { toolkit = Toolkit.Locate(); }
        catch (FactoryException e) { return $"{name} is not on PATH, and this factory's toolkit cannot be found ({e.Message})"; }
        var install = InstallCommand(toolkit);
        var rel = toolkit.Release;
        return Directory.Exists(rel.Dir)
            ? $"{name} is missing from toolkit {toolkit.Version}'s release ({rel.Bin}); repair the release with: {install}"
            : $"toolkit {toolkit.Version} is not installed ({rel.Dir} is missing), so {name} is not found; install it with: {install}";
    }

    /// <summary>The running toolkit's install command, by full path, quoted for a shell when it needs it.</summary>
    internal static string InstallCommand(Toolkit toolkit)
    {
        if (OperatingSystem.IsWindows()) return Release.BootstrapCommand(toolkit.Dir); // the shim is a POSIX script
        var shim = Path.Combine(toolkit.Dir, "tools", "factory", "factory");
        var quoted = shim.All(c => char.IsLetterOrDigit(c) || "-_./@:,+~".Contains(c)) ? shim : "'" + shim.Replace("'", "'\\''") + "'";
        return quoted + " install";
    }

    internal static string? Find(string name)
    {
        var exts = OperatingSystem.IsWindows() ? new[] { ".cmd", ".exe", "" } : [""];
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            foreach (var ext in exts)
                if (File.Exists(Path.Combine(dir, name + ext))) return Path.Combine(dir, name + ext);
        try { return Machine.Tool(Toolkit.Locate(), name); }
        catch (FactoryException) { return null; }
    }

    static int Distance(string a, string b)
    {
        var d = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) d[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            var prev = d[0];
            d[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var tmp = d[j];
                d[j] = Math.Min(Math.Min(d[j] + 1, d[j - 1] + 1), prev + (a[i - 1] == b[j - 1] ? 0 : 1));
                prev = tmp;
            }
        }
        return d[b.Length];
    }

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}-")] private static partial Regex DatePrefix();
}
