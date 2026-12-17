namespace Factory.Cli;

/// <summary>
/// The health of each registered repo's groma map, for `factory index`
/// (change groma-maps): a repo with no map, and a scanner the map lists at a
/// version other than the lockfile's. Warnings only, never a --check failure:
/// a map is refreshed by `factory map`, not fixed by hand. A map records no
/// scan point, so staleness is not checked (TASK-105). The workspace's own map
/// is checked only when it exists: a workspace with no code has none (decision-16).
/// </summary>
public static class MapHealth
{
    /// <summary>The warnings for workspace <paramref name="ws"/>, as `&lt;repo&gt;: message`, by repo.</summary>
    public static List<string> Check(string ws, IReadOnlyList<LockScanner> pins, string? groma)
    {
        var warnings = new List<string>();
        foreach (var doc in Repos.Registered(ws))
        {
            // At none the map is in the workspace, and groma reads it from targets/<id>/;
            // otherwise it is in the repo, readable only where this machine has a checkout.
            // A repo doc at none with no targets/<id>/ is no registration register made.
            string cwd;
            if (doc.Footprint == "none") cwd = Path.Combine(ws, "targets", doc.Id);
            else if (Repos.Checkout(ws, doc) is { } top) cwd = top;
            else continue;
            if (!Directory.Exists(cwd)) continue;
            var fix = $"run: factory map {doc.Id}";
            if (!GromaMap.Exists(Path.Combine(cwd, "groma")))
            {
                warnings.Add($"{doc.Id}: no groma map; {fix}");
                continue;
            }
            if (groma is null || GromaMap.TryListed(groma, cwd) is not { } listed) continue;
            foreach (var (id, source) in listed.OrderBy(l => l.Key, StringComparer.Ordinal))
                if (pins.FirstOrDefault(p => p.Id == id) is { } pin && source != pin.Source)
                    warnings.Add($"{doc.Id}: map scanner {id} is {source}, not the lockfile's {pin.Source}; {fix}");
        }
        if (groma is not null && GromaMap.Exists(Path.Combine(ws, "groma")) && GromaMap.TryListed(groma, ws) is { } own)
            foreach (var (id, source) in own.OrderBy(l => l.Key, StringComparer.Ordinal))
                if (pins.FirstOrDefault(p => p.Id == id) is { } pin && source != pin.Source)
                    warnings.Add($"workspace: map scanner {id} is {source}, not the lockfile's {pin.Source}; run: factory map {ws}");
        return warnings;
    }

    /// <summary>Prints each warning; returns how many there were.</summary>
    public static int Run(string ws, Output output)
    {
        Toolkit toolkit;
        try { toolkit = Toolkit.Locate(); }
        catch (FactoryException) { return 0; }
        var warnings = Check(ws, toolkit.Lock().Scanners, Machine.Tool(toolkit, "groma"));
        foreach (var w in warnings) output.Warn("map: " + w);
        return warnings.Count;
    }
}
