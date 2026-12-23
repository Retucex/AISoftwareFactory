using Factory.Cli.Work;

namespace Factory.Cli.Tui;

/// <summary>
/// Where `g` in the view runs groma's own full-screen map (change groma-maps):
/// the map of the selected groma element link, else of the selected item's
/// repo, else of the repo chosen in the view, else the workspace's own. groma's terminal map opens on a whole map:
/// `groma view &lt;id&gt;` prints the element's Markdown and exits, so no target
/// is passed. Run in a workspace's targets/&lt;repo&gt;/, it shows the saved map
/// without scanning (there is no source there); in a repo it scans first.
/// </summary>
public static class GromaHandOff
{
    /// <summary>The folder to run `groma view` in, or the status line message saying why not.</summary>
    public sealed record Result(string? Cwd, string? Message);

    /// <param name="link">The link item selected in the links pane, if any.</param>
    /// <param name="repo">The repo the selected item belongs to, else the chosen one (<see cref="ViewModel.RepoForMap"/>); an element says its own.</param>
    /// <param name="mapFolder">The folder groma reads a repo's map from (null: the workspace's own), or null when there is no map.</param>
    public static Result For(WorkItem? selected, WorkItem? link, bool hasGroma, Func<string?, string?> mapFolder, string? repo = null)
    {
        var element = link?.Kind == ItemKind.Element ? link : selected?.Kind == ItemKind.Element ? selected : null;
        repo = element is not null ? element.Repo : selected?.Repo ?? repo;
        if (!hasGroma) return new(null, "groma is not installed; run: factory install");
        if (mapFolder(repo) is { } cwd) return new(cwd, null);
        return new(null, repo is null ? "The workspace has no groma map of its own." : $"{repo} has no groma map; run: factory map {repo}");
    }

    /// <summary>
    /// The map folder of <paramref name="repo"/> in workspace <paramref name="ws"/>: targets/&lt;repo&gt;/ when
    /// its map is there (footprint none), else the recorded checkout when the map is in the repo; the
    /// workspace root for its own map. Null when there is no map to open.
    /// </summary>
    public static string? MapFolder(string ws, string? repo)
    {
        var store = WorkLoader.StoreOf(ws, repo);
        if (GromaMap.Exists(Path.Combine(store, "groma"))) return store;
        if (repo is null || Repos.Registered(ws).FirstOrDefault(d => d.Id == repo) is not { } doc) return null;
        return Repos.Checkout(ws, doc) is { } top && GromaMap.Exists(Path.Combine(top, "groma")) ? top : null;
    }
}
