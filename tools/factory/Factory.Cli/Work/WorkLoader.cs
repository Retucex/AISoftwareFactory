using System.Text.Json;
using System.Text.RegularExpressions;
using Factory.Cli.Backlog;
using Factory.Cli.Okf;

namespace Factory.Cli.Work;

/// <summary>
/// Loads a <see cref="WorkGraph"/> for a workspace. Backlog.md and OpenSpec are
/// read only through their JSON commands, and groma through `groma view`, never
/// their files, with two read-only exceptions: decisions' text and an archived
/// change's specs/ folder names (docs/conventions.md §5.2). Knowledge docs are the factory's
/// own and are read from disk.
/// </summary>
public static partial class WorkLoader
{
    /// <param name="statuses">Also read each board's status order (the work view sorts and filters by it).</param>
    /// <param name="elsewhere">Also read tasks from other worktrees and branches (<see cref="Elsewhere"/>; the work view only).</param>
    /// <param name="reads">The command's reads so far; a new set by default.</param>
    /// <param name="find">Where a tool is; by default as every command finds it.</param>
    public static WorkGraph Load(string ws, string command, bool statuses = false, bool elsewhere = false, ToolReads? reads = null, Func<string, string?>? find = null)
    {
        reads ??= new ToolReads();
        find ??= LinkCheck.Find;
        List<(string Folder, string? Repo)> folders = File.Exists(Path.Combine(ws, "backlog", "config.yml")) ? [(ws, null)] : [];
        folders.AddRange(Repos.TargetBoards(ws).Select(b => (b.Folder, (string?)b.Id)));
        Start(ws, folders, statuses, reads, find);
        var backlog = folders.Count == 0 ? "" : find("backlog") ?? throw new FactoryException($"{command}: {LinkCheck.Missing("backlog")}");
        var boards = folders.Select(b => ReadBoard(backlog, b.Folder, b.Repo, statuses, elsewhere, reads)).ToList();
        var texts = boards.SelectMany(b => b.Texts.Select(t => ((b.Repo, Id: t.Key.ToLowerInvariant()), t.Value))).ToDictionary();

        var map = new MapElements(repo => StoreOf(ws, repo), reads, find);
        // The view asks for a task's elements as it is selected; have the answers by then.
        if (elsewhere) map.Look(boards.SelectMany(b => b.Tasks).SelectMany(WorkGraph.ElementsOf));

        List<WorkChange> changes = [];
        List<WorkSpec> specs = [], proposed = [];
        var stores = LinkCheck.Stores(ws);
        string? openspec = null;
        if (stores.Count > 0)
        {
            openspec = find("openspec")
                ?? throw new FactoryException($"{command}: {LinkCheck.Missing("openspec")}");
            foreach (var store in stores)
            {
                var repo = RepoOf(ws, store);
                var ownChanges = ParseChanges(reads.Call(openspec, store, "list", "--all", "--json"), repo);
                var ownSpecs = ParseSpecs(reads.Call(openspec, store, "list", "--specs", "--json"), repo);
                changes.AddRange(ownChanges);
                specs.AddRange(ownSpecs);
                proposed.AddRange(ProposedSpecs(store, ownChanges, ownSpecs));
            }
        }

        string DecisionText(WorkDecision d) => texts.TryGetValue((d.Repo, d.Id.ToLowerInvariant()), out var t) ? t
            : texts[(d.Repo, d.Id.ToLowerInvariant())] = ParseDecisionContent(reads.Call(backlog, StoreOf(ws, d.Repo), "decision", "view", d.Id, "--json"));

        var found = boards.Select(b => (b.Repo, Found: b.Elsewhere?.GetAwaiter().GetResult())).Where(b => b.Found is not null).ToList();
        return new WorkGraph
        {
            Tasks = [.. boards.SelectMany(b => b.Tasks.Concat((b.Elsewhere?.Result.Only ?? []).Select(t => t with { Repo = b.Repo })))],
            Elsewhere = [.. found.SelectMany(b => b.Found!.States.Select(e => e with { Repo = b.Repo }))],
            ElsewhereText = found.SelectMany(b => b.Found!.Texts.Select(t => ((b.Repo, t.Key), t.Value))).ToDictionary(),
            Decisions = [.. boards.SelectMany(b => b.Decisions)],
            Changes = changes,
            Specs = specs,
            ProposedSpecs = proposed,
            Docs = LoadDocs(ws),
            TaskStatuses = boards.Find(b => b.Repo is null)?.Statuses ?? [],
            RepoStatuses = boards.Where(b => b.Repo is not null).ToDictionary(b => b.Repo!, b => (IReadOnlyList<string>)b.Statuses, StringComparer.OrdinalIgnoreCase),
            TargetBoards = boards.Select(b => b.Repo).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase),
            DeltaSpecs = c => ParseDeltaSpecs(reads.Call(openspec!, StoreOf(ws, c.Repo),
                "show", c.Name, "--type", "change", "--json", "--deltas-only")),
            ArchivedSpecs = c => ArchivedSpecs(StoreOf(ws, c.Repo), c.Folder ?? c.Name),
            DecisionRelated = d => ParseRelated(DecisionText(d)),
            ElementStatus = map.Status,
            LookForElements = map.Look,
        };
    }

    /// <summary>One board as read: the workspace's (<paramref name="Repo"/> is null) or a repo's in targets/.</summary>
    sealed record BoardRead(string? Repo, List<WorkTask> Tasks, List<WorkDecision> Decisions, Dictionary<string, string> Texts, List<string> Statuses, Task<Elsewhere.Found>? Elsewhere);

    static BoardRead ReadBoard(string backlog, string folder, string? repo, bool statuses, bool elsewhere, ToolReads reads)
    {
        var tasks = ParseTasks(reads.Call(backlog, folder, "task", "list", "--json"));
        var decisions = ParseDecisions(reads.Call(backlog, folder, "decision", "list", "--json"));
        // Links read every decision's Related list: from its file, or side by side from Backlog.md for any file it cannot read.
        var texts = DecisionTexts(folder);
        foreach (var d in decisions.Where(d => !texts.ContainsKey(d.Id))) reads.Start(backlog, folder, "decision", "view", d.Id, "--json");
        return new(repo, [.. tasks.Select(t => t with { Repo = repo })], [.. decisions.Select(d => d with { Repo = repo })], texts,
            statuses ? LinkCheck.SplitList(reads.Call(backlog, folder, "config", "get", "statuses")) : [],
            elsewhere ? Task.Run(() => Elsewhere.Load(folder, tasks)) : null);
    }

    /// <summary>Starts the reads a load always makes, so they run side by side. A missing tool is <see cref="Load"/>'s to report.</summary>
    static void Start(string ws, List<(string Folder, string? Repo)> boards, bool statuses, ToolReads reads, Func<string, string?> find)
    {
        if (boards.Count > 0)
        {
            if (find("backlog") is not { } backlog) return;
            foreach (var (folder, _) in boards)
            {
                reads.Start(backlog, folder, "task", "list", "--json");
                reads.Start(backlog, folder, "decision", "list", "--json");
                if (statuses) reads.Start(backlog, folder, "config", "get", "statuses");
            }
        }
        if (LinkCheck.Stores(ws) is not { Count: > 0 } stores || find("openspec") is not { } openspec) return;
        foreach (var store in stores)
        {
            reads.Start(openspec, store, "list", "--all", "--json");
            reads.Start(openspec, store, "list", "--specs", "--json");
        }
    }

    /// <summary>The folder a repo's stores live in: targets/&lt;repo&gt;/, or the workspace root when null.</summary>
    public static string StoreOf(string ws, string? repo) => repo is null ? ws : Path.Combine(ws, "targets", repo);

    /// <summary>
    /// The spec names under an archived change's specs/ folder. OpenSpec's
    /// commands do not show archived changes, so this one read goes to the files
    /// (docs/conventions.md §5.2); nothing here writes.
    /// </summary>
    public static List<string> ArchivedSpecs(string store, string folder) => SpecFolders(Path.Combine(store, "openspec", "changes", "archive", folder, "specs"));

    /// <summary>
    /// The specs the active ones of <paramref name="changes"/> add to <paramref name="store"/>, each once, by name.
    /// From the folder names too: `openspec show` takes a call per change, and the view's first list waits for this.
    /// </summary>
    public static List<WorkSpec> ProposedSpecs(string store, IEnumerable<WorkChange> changes, IReadOnlyList<WorkSpec> living) =>
        changes.Where(c => !c.Archived)
            .SelectMany(c => SpecFolders(Path.Combine(store, "openspec", "changes", c.Name, "specs")).Select(id => new WorkSpec(id, c.Repo, c.Name)))
            .Where(s => !living.Any(l => l.Id.Equals(s.Id, StringComparison.OrdinalIgnoreCase)))
            .DistinctBy(s => s.Id, StringComparer.OrdinalIgnoreCase).OrderBy(s => s.Id, StringComparer.Ordinal).ToList();

    static List<string> SpecFolders(string dir)
    {
        return Directory.Exists(dir)
            ? Directory.EnumerateDirectories(dir).Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal).ToList()
            : [];
    }

    /// <summary>Whether <paramref name="store"/> has a groma map folder (groma/ or .groma/).</summary>
    public static bool HasMap(string store) =>
        Directory.Exists(Path.Combine(store, "groma")) || Directory.Exists(Path.Combine(store, ".groma"));

    /// <summary>
    /// Each decision's body by ID, read from backlog/decisions/: `backlog decision view` gives one
    /// at a time, and starting it for each took most of a load (docs/conventions.md §5.2). Only a file
    /// in the shape Backlog.md writes counts, its name and frontmatter giving the same ID; any other
    /// is left out, for the command to answer.
    /// </summary>
    public static Dictionary<string, string> DecisionTexts(string ws)
    {
        var texts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var dir = Path.Combine(ws, "backlog", "decisions");
        if (!Directory.Exists(dir)) return texts;
        var twice = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Directory.EnumerateFiles(dir, "*.md"))
        {
            if (DecisionFile().Match(Path.GetFileName(file)) is not { Success: true } name) continue;
            string text;
            try { text = File.ReadAllText(file).Replace("\r\n", "\n"); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { continue; }
            var id = name.Groups[1].Value;
            if (FrontmatterBlock().Match(text) is not { Success: true } front
                || !string.Equals(Frontmatter.Parse(text).Get("id"), id, StringComparison.OrdinalIgnoreCase)) continue;
            if (!texts.TryAdd(id, text[front.Length..].Trim())) twice.Add(id);
        }
        // Two files with one ID: Backlog.md decides which it shows.
        foreach (var id in twice) texts.Remove(id);
        return texts;
    }

    /// <summary>The body of `backlog decision view --json`.</summary>
    public static string ParseDecisionContent(string json) => Parse(json, "backlog decision view --json", root =>
        Str(root.GetProperty("decision"), "content"));

    /// <summary>
    /// The entries of a decision's Related list: the bullets under the first
    /// heading named Related, at any level, up to the next heading or Backlog.md
    /// section marker. An entry is a Markdown link (its text names the item) or
    /// starts with the item as `factory links` takes it; the rest of the line is
    /// a note. A `no change: &lt;why&gt;` bullet says no change builds the decision.
    /// </summary>
    public static List<RelatedEntry> ParseRelated(string content)
    {
        var entries = new List<RelatedEntry>();
        var inside = false;
        foreach (var raw in content.Split('\n'))
        {
            var line = raw.Trim();
            if (RelatedHeading().IsMatch(line)) { if (inside) break; inside = true; continue; }
            if (!inside) continue;
            if (line.StartsWith('#') || line.StartsWith("<!-- SECTION:", StringComparison.Ordinal)) break;
            if (!(line.StartsWith("- ") || line.StartsWith("* "))) continue;
            var item = line[2..].Trim();
            if (NoChange().IsMatch(item)) entries.Add(new("no change", null, NoChange: true));
            else if (ParseEntry(item) is { } entry) entries.Add(entry);
        }
        return entries;
    }

    /// <summary>The item a bullet's text starts with, as a Markdown link or as its first word; the rest is a note. Null when empty.</summary>
    public static RelatedEntry? ParseEntry(string item)
    {
        if (MarkdownLink().Match(item) is { Success: true } m)
        {
            var target = Uri.UnescapeDataString(m.Groups[2].Value.Trim().Trim('<', '>'));
            while (target.StartsWith("../", StringComparison.Ordinal)) target = target[3..];
            return new(m.Groups[1].Value.Trim().Trim('`'), target);
        }
        return item.Split(' ', 2)[0].TrimEnd(',', ';', '.', ':').Trim('`') is { Length: > 0 } name ? new(name) : null;
    }

    /// <summary>The repo a store belongs to: its targets/&lt;repo&gt;/ folder name, or null for the workspace's own.</summary>
    static string? RepoOf(string ws, string store) =>
        Path.GetFullPath(store) == Path.GetFullPath(ws) ? null : Path.GetFileName(store);

    /// <summary>Every .md under knowledge/ but the index, with the frontmatter keys links use.</summary>
    public static List<WorkDoc> LoadDocs(string ws)
    {
        var root = Path.Combine(ws, "knowledge");
        if (!Directory.Exists(root)) return [];
        var docs = new List<WorkDoc>();
        var notices = Notices.Load(ws, ResearchStatus.Today()).ToDictionary(n => "notices/" + n.Id, StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(root, "*.md", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var id = Path.GetRelativePath(root, file).Replace('\\', '/')[..^3];
            if (id == "index") continue;
            var text = File.ReadAllText(file);
            var fm = Frontmatter.Parse(text);
            var title = fm.Get("title");
            docs.Add(new WorkDoc(id, fm.Get("type"), title.Length > 0 ? title : Path.GetFileName(id), fm.Get("status"),
                fm.GetList("tasks"), fm.Get("change"), fm.GetList("repos"), notices.GetValueOrDefault(id),
                fm.Keys.ToDictionary(k => k, k => string.Join(", ", fm.GetList(k))),
                fm.Get("type") == "retrospective" ? Retrospective.Parse(text) : null, fm.SourceResources));
        }
        return docs;
    }

    public static List<WorkTask> ParseTasks(string json) => Parse(json, "backlog task list --json", root =>
        root.GetProperty("tasks").EnumerateArray()
            .Where(t => !(t.TryGetProperty("archived", out var a) && a.ValueKind == JsonValueKind.True))
            .Select(t => new WorkTask(Str(t, "id"), Str(t, "title"), Str(t, "status"), Strs(t, "labels"),
                Str(t, "parentTaskId") is { Length: > 0 } p ? p : null, Strs(t, "dependencies"), Strs(t, "references"),
                Str(t, "priority"), Str(t, "updatedAt"), Strs(t, "assignees")))
            .ToList());

    public static List<WorkDecision> ParseDecisions(string json) => Parse(json, "backlog decision list --json", root =>
        root.GetProperty("decisions").EnumerateArray()
            .Select(d => new WorkDecision(Str(d, "id"), Str(d, "title"), Str(d, "status")))
            .ToList());

    public static List<WorkChange> ParseChanges(string json, string? repo) => Parse(json, "openspec list --all --json", root =>
        root.GetProperty("changes").EnumerateArray().Select(c =>
        {
            var archived = c.TryGetProperty("archived", out var a) && a.ValueKind == JsonValueKind.True;
            var name = Str(c, "name");
            return new WorkChange(archived ? DatePrefix().Replace(name, "") : name, Str(c, "status"), archived, repo,
                archived ? name : null);
        }).ToList());

    public static List<WorkSpec> ParseSpecs(string json, string? repo) => Parse(json, "openspec list --specs --json", root =>
        root.GetProperty("specs").EnumerateArray().Select(s => new WorkSpec(Str(s, "id"), repo)).ToList());

    public static List<string> ParseDeltaSpecs(string json) => Parse(json, "openspec show --json --deltas-only", root =>
        root.GetProperty("deltas").EnumerateArray().Select(d => Str(d, "spec")).Where(s => s.Length > 0)
            .Distinct(StringComparer.Ordinal).ToList());

    static T Parse<T>(string json, string what, Func<JsonElement, T> read)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            return read(doc.RootElement);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FactoryException($"links: {what} gave output this toolkit cannot read");
        }
    }

    static string Str(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    static List<string> Strs(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Array
            ? v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? "").Where(x => x.Length > 0).ToList()
            : [];

    [GeneratedRegex(@"^(decision-\d+)(?![\w.-]).*\.md$", RegexOptions.IgnoreCase)] private static partial Regex DecisionFile();
    [GeneratedRegex(@"\A---\n(?:.*\n)*?---(?:\n|\z)")] private static partial Regex FrontmatterBlock();
    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}-")] private static partial Regex DatePrefix();
    [GeneratedRegex(@"^#{1,6}\s+Related\s*$", RegexOptions.IgnoreCase)] private static partial Regex RelatedHeading();
    [GeneratedRegex(@"^\[([^\]]+)\]\(([^)]+)\)")] private static partial Regex MarkdownLink();
    [GeneratedRegex(@"^no change:", RegexOptions.IgnoreCase)] private static partial Regex NoChange();
}
