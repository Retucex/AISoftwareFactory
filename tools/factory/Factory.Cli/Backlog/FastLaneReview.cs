using System.Text.Json;
using System.Text.RegularExpressions;
using Factory.Cli.Work;

namespace Factory.Cli.Backlog;

/// <summary>
/// Review candidate 6 (change link-review): a Done task with no change label
/// whose `TASK-&lt;n&gt;` commits touch a capability's code, a fast-lane test
/// after the fact. A living spec names its code as `groma:` elements in its
/// Purpose (conventions §5.1); review reads each spec's Purpose through
/// `openspec show`, each element's files through `groma view`, and the commits
/// through `git log`. Reads only.
/// </summary>
public static partial class LinkReview
{
    /// <summary>A commit of a codebase (<see cref="Repo"/>: a target repo, null for the workspace): short hash, message, files touched, commit time (Unix seconds).</summary>
    public sealed record Commit(string Hash, string Message, IReadOnlyList<string> Files, string? Repo = null, long Time = 0);

    /// <summary>
    /// A Done task (<paramref name="done"/>) with no label naming one of <paramref name="changes"/>,
    /// whose commits (by its ID in their message) touch a file in <paramref name="owners"/>:
    /// (repo, file) to the specs, as `factory links` takes them, whose elements hold it.
    /// A commit counts for a spec only after the spec was added (<paramref name="since"/>,
    /// Unix seconds; a spec not in it always counts): before that, there was no
    /// requirement for a change to update.
    /// </summary>
    public static IEnumerable<Candidate> FastLaneCode(IReadOnlyList<WorkTask> tasks, string done, IReadOnlyCollection<string> changes,
        IReadOnlyList<Commit> commits, IReadOnlyDictionary<(string? Repo, string File), IReadOnlyList<string>> owners,
        IReadOnlyDictionary<string, long>? since = null)
    {
        bool After(Commit c, string spec) => since is null || !since.TryGetValue(spec, out var t) || c.Time > t;
        var fast = FastLaneTasks(tasks, done, changes);
        var found = new Dictionary<string, (List<string> Hashes, SortedSet<string> Specs, SortedSet<string> Files)>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in commits)
            foreach (var id in TaskMention().Matches(c.Message).Select(m => m.Value).Where(fast.ContainsKey).Select(m => fast[m]).Distinct())
            {
                var touched = c.Files.Where(f => owners.TryGetValue((c.Repo, f), out var s) && s.Any(x => After(c, x))).ToList();
                if (touched.Count == 0) continue;
                if (!found.TryGetValue(id, out var hit)) found[id] = hit = ([], new(StringComparer.Ordinal), new(StringComparer.Ordinal));
                if (!hit.Hashes.Contains(c.Hash)) hit.Hashes.Add(c.Hash);
                foreach (var f in touched)
                {
                    hit.Files.Add(c.Repo is null ? f : $"{c.Repo}:{f}");
                    foreach (var s in owners[(c.Repo, f)].Where(x => After(c, x))) hit.Specs.Add(s);
                }
            }
        return found.OrderBy(kv => kv.Key, Comparer<string>.Create(IdOrder.Compare)).Select(kv =>
        {
            var (hashes, specs, files) = kv.Value;
            var shown = string.Join(", ", files.Take(3)) + (files.Count > 3 ? $" and {files.Count - 3} more" : "");
            return new Candidate("fast-lane-code-change", [kv.Key, .. specs],
                $"{done} with no change label, and its commits ({string.Join(", ", hashes.Take(5))}) touch {shown}, code of {string.Join(", ", specs)}: if it changed what the spec requires, update the spec through a change; if it kept or restored specified behaviour, leave it");
        });
    }

    /// <summary>The Done tasks on the board with no change label, by ID (any case) to their ID.</summary>
    static Dictionary<string, string> FastLaneTasks(IReadOnlyList<WorkTask> tasks, string done, IReadOnlyCollection<string> changes)
    {
        var names = changes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return tasks.Where(t => t.OnlyIn is null && string.Equals(t.Status, done, StringComparison.OrdinalIgnoreCase) && !t.Labels.Any(names.Contains))
            .ToDictionary(t => t.Id, t => t.Id, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The elements a spec's Purpose names, as (repo, element id): `groma:&lt;id&gt;`
    /// in the map of the spec's own store (<paramref name="repo"/>), or
    /// `groma:&lt;repo&gt;/&lt;id&gt;` in that repo's map.
    /// </summary>
    public static IEnumerable<(string? Repo, string Id)> SpecElements(string purpose, string? repo) =>
        GromaMention().Matches(purpose).Select(m => WorkGraph.GromaRef(m.Value)).OfType<(string? Repo, string Id)>()
            .Select(r => (r.Repo ?? repo, r.Id)).Distinct();

    /// <summary>The code files in an element's markdown (`groma view &lt;id&gt;`): each `file:` entry of its frontmatter.</summary>
    public static IEnumerable<string> ElementFiles(string markdown)
    {
        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        if (lines.Length == 0 || lines[0].Trim() != "---") yield break;
        foreach (var line in lines.Skip(1).TakeWhile(l => l.Trim() != "---"))
            if (CodeFile().Match(line) is { Success: true } m) yield return m.Groups[1].Value.Trim().Trim('"', '\'');
    }

    /// <summary>The ids under Children in `groma view &lt;id&gt; --plain`.</summary>
    public static IEnumerable<string> ElementChildren(string plain)
    {
        var lines = plain.Replace("\r\n", "\n").Split('\n');
        var start = Array.FindIndex(lines, l => l.Trim() == "Children");
        if (start < 0) yield break;
        foreach (var line in lines.Skip(start + 2).TakeWhile(l => l.Trim().Length > 0))
            if (line.Trim() != "none") yield return line.Trim().Split(' ', 2)[0];
    }

    /// <summary>The git log format <see cref="ParseLog"/> reads, with --name-only.</summary>
    public const string LogFormat = "--format=%x1e%h%x1f%ct%x1f%B%x1f";

    /// <summary>`git log` output in <see cref="LogFormat"/> with --name-only, as commits of <paramref name="repo"/>.</summary>
    public static IEnumerable<Commit> ParseLog(string log, string? repo = null) =>
        log.Split('\x1e', StringSplitOptions.RemoveEmptyEntries).Select(r => r.Split('\x1f')).Where(p => p.Length == 4)
            .Select(p => new Commit(p[0].Trim(), p[2], p[3].Split('\n').Select(f => f.Trim()).Where(f => f.Length > 0).ToList(), repo,
                long.TryParse(p[1].Trim(), out var t) ? t : 0));

    /// <summary>
    /// Candidate 6 on workspace <paramref name="ws"/>: commits of the workspace
    /// and of each target repo with a store and a recorded checkout; specs and
    /// elements read only when a commit names a fast-lane task. Needs git,
    /// openspec and groma; skips what it cannot read.
    /// </summary>
    static IEnumerable<Candidate> FastLaneCode(string ws, WorkGraph g, string done)
    {
        var changes = g.Changes.Select(c => c.Name).ToList();
        var fast = FastLaneTasks(g.Tasks, done, changes);
        if (fast.Count == 0) return [];

        var codebases = new List<(string? Repo, string Dir)> { (null, ws) };
        var docs = Repos.Registered(ws);
        foreach (var store in LinkCheck.Stores(ws).Where(s => s != ws))
        {
            var id = Path.GetFileName(store);
            if (docs.FirstOrDefault(d => d.Id == id) is { } doc && Repos.Checkout(ws, doc) is { } top) codebases.Add((id, top));
        }
        var commits = codebases.SelectMany(c => Log(c.Dir, c.Repo))
            .Where(c => TaskMention().Matches(c.Message).Any(m => fast.ContainsKey(m.Value))).ToList();
        if (commits.Count == 0) return [];

        // Only the specs some commit came after: a spec added later had no requirement for it to change.
        var newest = commits.Max(c => c.Time);
        var live = g.Specs.Select(s => (Spec: s, Item: s.Repo is null ? $"spec:{s.Id}" : $"--repo {s.Repo} spec:{s.Id}", Added: Added(ws, s)))
            .Where(s => s.Added is null || s.Added < newest).ToList();
        if (live.Count == 0 || LinkCheck.Find("openspec") is not { } openspec || LinkCheck.Find("groma") is not { } groma) return [];

        var owners = new Dictionary<(string? Repo, string File), IReadOnlyList<string>>();
        var since = live.Where(s => s.Added is not null).ToDictionary(s => s.Item, s => s.Added!.Value);
        var specs = live.AsParallel().AsOrdered().Select(s => (s.Spec, s.Item, Purpose: Purpose(openspec, WorkLoader.StoreOf(ws, s.Spec.Repo), s.Spec.Id))).ToList();
        var named = specs.Select(s => (s.Item, Elements: SpecElements(s.Purpose, s.Spec.Repo).ToList())).ToList();
        var files = named.SelectMany(n => n.Elements).Distinct().AsParallel().WithDegreeOfParallelism(8)
            .Select(e => (Element: e, Paths: Files(groma, WorkLoader.StoreOf(ws, e.Repo), e.Id, [])))
            .ToDictionary(x => x.Element, x => x.Paths);
        foreach (var (item, elements) in named)
            foreach (var e in elements)
                foreach (var path in files[e])
                {
                    var key = (e.Repo, path);
                    var list = owners.TryGetValue(key, out var l) ? (List<string>)l : [];
                    if (!list.Contains(item)) list.Add(item);
                    owners[key] = list;
                }
        return FastLaneCode(g.Tasks, done, changes, commits, owners, since);
    }

    /// <summary>When the workspace's git first added a living spec's file (Unix seconds), or null.</summary>
    static long? Added(string ws, WorkSpec spec)
    {
        var file = (spec.Repo is null ? "" : $"targets/{spec.Repo}/") + $"openspec/specs/{spec.Id}/spec.md";
        var (code, stdout, _) = Machine.RunSplit("git", ws, "log", "--diff-filter=A", "--format=%ct", "--", file);
        return code == 0 && stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() is { } t && long.TryParse(t.Trim(), out var s) ? s : null;
    }

    /// <summary>The commits of the git checkout <paramref name="dir"/>, paths relative to it; none when git cannot read it.</summary>
    static IEnumerable<Commit> Log(string dir, string? repo)
    {
        var (code, stdout, _) = Machine.RunSplit("git", dir, "log", "--no-merges", "--relative", LogFormat, "--name-only");
        return code == 0 ? ParseLog(stdout, repo).ToList() : [];
    }

    /// <summary>A living spec's Purpose, from `openspec show --json`; empty when openspec cannot show it.</summary>
    static string Purpose(string openspec, string store, string id)
    {
        var (code, stdout, _) = Machine.RunSplit(openspec, store, "show", id, "--type", "spec", "--json", "--no-interactive");
        if (code != 0) return "";
        try
        {
            using var doc = JsonDocument.Parse(stdout);
            return doc.RootElement.TryGetProperty("overview", out var o) && o.ValueKind == JsonValueKind.String ? o.GetString() ?? "" : "";
        }
        catch (JsonException) { return ""; }
    }

    /// <summary>The code files of an element and its descendants, from the map groma finds in <paramref name="cwd"/>; none when groma does not know it.</summary>
    static List<string> Files(string groma, string cwd, string id, HashSet<string> seen)
    {
        if (!seen.Add(id)) return [];
        var (code, markdown, _) = Machine.RunSplit(groma, cwd, "view", id);
        if (code != 0) return [];
        var files = ElementFiles(markdown).ToList();
        var (c, plain, _) = Machine.RunSplit(groma, cwd, "view", id, "--plain", "--max-count", "1000");
        if (c == 0) foreach (var child in ElementChildren(plain)) files.AddRange(Files(groma, cwd, child, seen));
        return files;
    }

    [GeneratedRegex(@"groma:[A-Za-z0-9_-]+(?:/[A-Za-z0-9_.-]*[A-Za-z0-9_-])?")] private static partial Regex GromaMention();
    [GeneratedRegex(@"^\s*-?\s*file:\s*(.+)$")] private static partial Regex CodeFile();
}
