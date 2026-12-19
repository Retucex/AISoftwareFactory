using System.Text.Json;
using System.Text.RegularExpressions;
using Factory.Cli.Work;

namespace Factory.Cli.Backlog;

/// <summary>
/// The code a living spec names: the `groma:` elements on the `Code:` line of
/// its Purpose (conventions §5.1). `factory index` warns about each one its map
/// does not hold (change spec-code-on-map), never a --check failure: a map
/// behind the code is refreshed by `factory map`. <see cref="LinkReview"/>
/// reads the same line to find a spec's code. Reads only.
/// </summary>
public static partial class SpecCode
{
    /// <summary>
    /// The elements a spec's Purpose names on its `Code:` line (up to the next blank
    /// line, should it wrap), as (repo, element id): `groma:&lt;id&gt;` in the map of the
    /// spec's own store (<paramref name="repo"/>), or `groma:&lt;repo&gt;/&lt;id&gt;` in that repo's map.
    /// </summary>
    public static IEnumerable<(string? Repo, string Id)> Elements(string purpose, string? repo) =>
        GromaMention().Matches(CodeLine().Match(purpose).Value).Select(m => WorkGraph.GromaRef(m.Value)).OfType<(string? Repo, string Id)>()
            .Select(r => (r.Repo ?? repo, r.Id)).Distinct();

    /// <summary>Each spec with the elements its Purpose names, in the order given.</summary>
    internal static List<(WorkSpec Spec, List<(string? Repo, string Id)> Elements)> Named(string openspec, string ws, IReadOnlyList<WorkSpec> specs, ToolReads reads)
    {
        foreach (var s in specs) reads.Start(openspec, WorkLoader.StoreOf(ws, s.Repo), Show(s.Id));
        return specs.Select(s => (s, Elements(Purpose(openspec, WorkLoader.StoreOf(ws, s.Repo), s.Id, reads), s.Repo).ToList())).ToList();
    }

    /// <summary>
    /// One message per element a spec names that its map does not hold, by spec.
    /// <paramref name="status"/> is <see cref="WorkGraph.ElementStatus"/>; an element whose
    /// map is missing or cannot be checked is left out.
    /// </summary>
    public static List<string> Check(IEnumerable<(WorkSpec Spec, List<(string? Repo, string Id)> Elements)> named, Func<string?, string, string> status)
    {
        var specs = named.OrderBy(n => n.Spec.Repo, StringComparer.Ordinal).ThenBy(n => n.Spec.Id, StringComparer.Ordinal).ToList();
        var missing = specs.SelectMany(n => n.Elements).Distinct().AsParallel().WithDegreeOfParallelism(8)
            .Where(e => status(e.Repo, e.Id) == "not found").ToHashSet();
        return specs.SelectMany(n => n.Elements.Where(missing.Contains).Select(e =>
            $"spec:{n.Spec.Id}{(n.Spec.Repo is null ? "" : $" (repo {n.Spec.Repo})")} names groma:{(e.Repo is null ? "" : e.Repo + "/")}{e.Id} on its Code: line, which is not on the map; run factory map {e.Repo ?? "."}, or correct the line"))
            .ToList();
    }

    /// <summary>Checks the workspace's specs and prints each warning. Reads no spec when no store has a map.</summary>
    public static void Run(string ws, WorkGraph graph, Output output, ToolReads reads)
    {
        if (graph.Specs.Count == 0 || !LinkCheck.Stores(ws).Append(ws).Any(WorkLoader.HasMap)) return;
        if (LinkCheck.Find("openspec") is not { } openspec || LinkCheck.Find("groma") is null) return;
        var named = Named(openspec, ws, graph.Specs, reads);
        graph.LookForElements(named.SelectMany(n => n.Elements));
        foreach (var w in Check(named, graph.ElementStatus)) output.Warn("map: " + w);
    }

    /// <summary>A living spec's Purpose, from `openspec show --json`; empty when openspec cannot show it.</summary>
    static string Purpose(string openspec, string store, string id, ToolReads reads)
    {
        var (code, stdout, _) = reads.Run(openspec, store, Show(id));
        if (code != 0) return "";
        try
        {
            using var doc = JsonDocument.Parse(stdout);
            return doc.RootElement.TryGetProperty("overview", out var o) && o.ValueKind == JsonValueKind.String ? o.GetString() ?? "" : "";
        }
        catch (JsonException) { return ""; }
    }

    static string[] Show(string id) => ["show", id, "--type", "spec", "--json", "--no-interactive"];

    [GeneratedRegex(@"^Code:(?:.*\S.*(?:\n|$))+", RegexOptions.Multiline)] private static partial Regex CodeLine();
    [GeneratedRegex(@"groma:[A-Za-z0-9_-]+(?:/[A-Za-z0-9_.-]*[A-Za-z0-9_-])?")] private static partial Regex GromaMention();
}
