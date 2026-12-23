using System.Collections.Concurrent;
using Factory.Cli.Backlog;

namespace Factory.Cli.Work;

/// <summary>
/// Which elements the workspace's groma maps hold. `groma view &lt;id&gt; --plain`
/// answers for one element; a container's view lists all its children, so when many are
/// wanted (<see cref="Look"/>) a few views of systems and containers answer for nearly
/// all, and only an element they do not list is asked for on its own.
/// </summary>
/// <param name="storeOf">The folder that holds the map of a repo (null: the workspace's own).</param>
/// <param name="find">Where a tool is; by default as every command finds it.</param>
public sealed class MapElements(Func<string?, string> storeOf, ToolReads reads, Func<string, string?>? find = null)
{
    /// <summary>Up to this many elements of one map are asked for one by one.</summary>
    const int Few = 3;

    readonly Func<string, string?> find = find ?? LinkCheck.Find;

    // By store: the elements its systems and containers list.
    readonly ConcurrentDictionary<string, Lazy<Task<HashSet<string>>>> listed = new(StringComparer.Ordinal);

    /// <summary>Starts finding out about elements that <see cref="Status"/> will be asked for, without waiting.</summary>
    public void Look(IEnumerable<(string? Repo, string Id)> wanted)
    {
        if (find("groma") is not { } groma) return;
        foreach (var map in wanted.Distinct().GroupBy(w => storeOf(w.Repo), w => w.Id))
        {
            if (!WorkLoader.HasMap(map.Key)) continue;
            var ids = map.ToList();
            if (ids.Count <= Few) foreach (var id in ids) reads.Start(groma, map.Key, View(id));
            else _ = listed.GetOrAdd(map.Key, store => new(() => Task.Run(() => List(groma, store, ids)))).Value;
        }
    }

    /// <summary>
    /// "" when the map of <paramref name="repo"/> (null: the workspace's own) has element
    /// <paramref name="id"/>, else "not found", "no map" or "not checked" (groma is not installed).
    /// </summary>
    public string Status(string? repo, string id)
    {
        var store = storeOf(repo);
        if (!WorkLoader.HasMap(store)) return "no map";
        if (find("groma") is not { } groma) return "not checked";
        if (listed.TryGetValue(store, out var found) && found.Value.GetAwaiter().GetResult().Contains(id)) return "";
        return reads.Run(groma, store, View(id)).Code == 0 ? "" : "not found";
    }

    static string[] View(string id) => ["view", id, "--plain"];

    /// <summary>
    /// The ids the map's systems and containers list, read level by level until every wanted one
    /// is found, or until that would take more views than asking for each; the rest are then started.
    /// </summary>
    HashSet<string> List(string groma, string store, List<string> wanted)
    {
        const string all = "100000";
        var found = new HashSet<string>(StringComparer.Ordinal);
        var left = wanted.Count - 1;
        var top = reads.Run(groma, store, "view", "--plain", "--max-count", all);
        var level = top.Code == 0 ? Section(top.Stdout, "Systems").Select(e => e.Id).ToList() : [];
        found.UnionWith(level);
        while (level.Count > 0 && level.Count < left && !wanted.TrueForAll(found.Contains))
        {
            left -= level.Count;
            var views = level.Select(id => reads.Start(groma, store, "view", id, "--plain", "--max-count", all)).ToList();
            var children = views.Select(v => v.GetAwaiter().GetResult()).Where(v => v.Code == 0)
                .SelectMany(v => Section(v.Stdout, "Children")).Where(c => found.Add(c.Id)).ToList();
            // Only a system or a container has children.
            level = children.Where(c => c.Kind is "system" or "container").Select(c => c.Id).ToList();
        }
        foreach (var id in wanted.Where(id => !found.Contains(id))) reads.Start(groma, store, View(id));
        return found;
    }

    /// <summary>The elements under a heading of `groma view --plain`: each row's id and kind.</summary>
    internal static List<(string Id, string Kind)> Section(string plain, string heading)
    {
        var lines = plain.Replace("\r\n", "\n").Split('\n');
        var start = Array.FindIndex(lines, l => l.Trim() == heading);
        if (start < 0) return [];
        return lines.Skip(start + 2).TakeWhile(l => l.Trim().Length > 0)
            .Select(l => l.Trim().Split("  ", StringSplitOptions.RemoveEmptyEntries)).Where(p => p.Length > 1)
            .Select(p => (p[0].Trim(), p[1].Trim())).ToList();
    }
}
