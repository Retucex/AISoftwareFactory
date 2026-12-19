using Factory.Cli.Work;

namespace Factory.Cli.Backlog;

/// <summary>
/// What `factory index` checks in the registered repos' own checkouts: the board
/// and store of each repo at footprint full, which the workspace holds no copy
/// of, and that a doc's `change:` names a change somewhere. Changes nothing.
/// </summary>
public static class RepoBoards
{
    /// <summary>
    /// Runs the checks for workspace <paramref name="ws"/> and returns the number of drifts.
    /// <paramref name="here"/> is the repo checkout index was run from, used when none is recorded.
    /// </summary>
    public static int Run(string ws, string? here, Output output, bool strict, ToolReads reads)
    {
        var repos = Repos.Registered(ws).Where(r => r.Footprint is "specs" or "full")
            .Select(r => (Doc: r, Top: Repos.Checkout(ws, r) ?? (here is not null && SameOrigin(here, r) ? here : null))).ToList();
        var drift = 0;
        foreach (var (doc, top) in repos.Where(r => r.Doc.Footprint == "full"))
        {
            if (top is null)
            {
                output.Warn($"links: {doc.Id}: skipped, this machine has no checkout of it recorded; run: factory map <path to its checkout>");
                continue;
            }
            drift += LinkCheck.Run(top, output, strict, reads, doc.Id);
            TaskDocs.Run(top, output, doc.Id, ws);
        }
        return drift + Changes(ws, repos, output, strict, reads);
    }

    static bool SameOrigin(string top, Repos.RepoDoc doc) =>
        Repos.Origin(top) is { } o && Repos.NormalizeUrl(o.Url) == Repos.NormalizeUrl(doc.Url);

    /// <summary>Docs whose `change:` names no change the workspace or its repos hold.</summary>
    static int Changes(string ws, List<(Repos.RepoDoc Doc, string? Top)> repos, Output output, bool strict, ToolReads reads)
    {
        var docs = WorkLoader.LoadDocs(ws).Where(d => d.Change.Length > 0).ToList();
        if (docs.Count == 0) return 0;
        var stores = LinkCheck.Stores(ws).Concat(repos.Select(r => r.Top).OfType<string>().SelectMany(LinkCheck.Stores)).Distinct().ToList();
        // With no openspec, the board's check has already said that links are not checked.
        if (stores.Count > 0 && LinkCheck.Find("openspec") is null) return 0;
        foreach (var s in stores) reads.Start(LinkCheck.Find("openspec")!, s, "list", "--all", "--json");
        var names = stores.SelectMany(s => LinkCheck.ParseChanges(reads.Call(LinkCheck.Find("openspec")!, s, "list", "--all", "--json")))
            .Select(c => c.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = Missing(docs, names, repos.Where(r => r.Top is null).Select(r => r.Doc.Id).ToList());
        foreach (var m in missing)
            if (strict) output.Bad("links: " + m); else output.Warn("links: " + m);
        return missing.Count;
    }

    /// <summary>
    /// One message per doc whose `change:` is not in <paramref name="changes"/>, but for a doc that may mean
    /// a repo in <paramref name="unreachable"/>: one it lists in `repos:`, or any when it lists none.
    /// </summary>
    public static List<string> Missing(IReadOnlyList<WorkDoc> docs, IReadOnlySet<string> changes, IReadOnlyList<string> unreachable) =>
        docs.Where(d => !changes.Contains(d.Change)
                && !(d.Repos.Count == 0 ? unreachable.Count > 0 : d.Repos.Any(r => unreachable.Contains(r, StringComparer.OrdinalIgnoreCase))))
            .Select(d => $"knowledge/{d.Id}.md has change: {d.Change}, which names no change, active or archived")
            .ToList();
}
