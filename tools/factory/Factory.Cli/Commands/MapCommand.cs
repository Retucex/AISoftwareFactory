namespace Factory.Cli.Commands;

/// <summary>
/// `factory map [--workspace DIR] [&lt;repo&gt;]`: set up a registered repo's groma
/// map when it has none, keep its scanners at the lockfile's versions, and
/// rescan it (change groma-maps). &lt;repo&gt; is a repo name or the path of its
/// checkout; with none, every registered repo whose checkout this machine
/// knows. groma runs in the checkout, so a repo is found through the machine's
/// checkouts list, which register and a path given here fill. The workspace's
/// root as the path maps the workspace's own code, when it has some
/// (decision-16); with no repo, that map is rescanned too when it exists.
/// A repo whose doc says `map: none` (register --no-map) is skipped with no
/// repo given; named, it gets its map and the key goes.
/// </summary>
public static class MapCommand
{
    public static int Run(string[] args, string cwd, Output output)
    {
        string? workspace = null, repo = null;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--workspace":
                    workspace = i + 1 < args.Length ? args[++i] : throw new FactoryException("map: --workspace needs a value");
                    break;
                case var a when a.StartsWith('-'): throw new FactoryException($"map: unknown option {a}");
                default:
                    if (repo is not null) throw new FactoryException("map: one repo only");
                    repo = args[i];
                    break;
            }
        }

        var toolkit = Toolkit.Locate();
        var groma = Machine.Tool(toolkit, "groma") ?? throw new FactoryException("map: groma is not installed; run: factory install");
        // A checkout path given from inside the product repo names its workspace: the one that registered the repo.
        var path = repo is not null && (repo.Contains('/') || repo.Contains('\\') || repo == ".") ? Path.GetFullPath(repo, cwd) : null;
        var pins = toolkit.Lock().Scanners;
        // A workspace never registers itself: its root as the path is its own map.
        if (path is not null && File.Exists(Path.Combine(path, Workspace.ConfigFile)))
        {
            var root = Path.TrimEndingDirectorySeparator(path);
            if (workspace is not null && Path.GetFullPath(workspace, cwd) is var given && Path.TrimEndingDirectorySeparator(given) != root)
                throw new FactoryException($"map: {path} is a workspace, not {workspace}; run factory map {path} without --workspace");
            return MapWorkspace(groma, root, pins, setUp: true, output) ? 0 : 1;
        }
        if (path is not null)
        {
            if (!Directory.Exists(path) || Repos.Here(path) is not { } here) throw new FactoryException($"map: {path} is not a git checkout");
            // The workspace it is run in may not be listed on this machine.
            var given = workspace is not null ? Workspace.Resolve("map", workspace, cwd)
                : Repos.Find(here) is null ? Toolkit.FindUp(cwd, Workspace.ConfigFile) : null;
            var reg = Repos.Find(here, given is null ? null : [given])
                ?? throw new FactoryException(given is null ? Repos.NotRegistered("map", here)
                    : $"map: {here.Url ?? here.Top} is not registered in {given}; run: factory register {here.Top}{Repos.Hint(here)}");
            // With no origin it was found by its record, which stays on the main checkout when this is a worktree.
            if (here.Url is not null) Machine.RecordCheckout(reg.Workspace, reg.Id, here.Top);
            return Map(groma, reg.Workspace, Repos.Registered(reg.Workspace).First(d => d.Id == reg.Id), here.Top, pins, output) ? 0 : 1;
        }
        var ws = Workspace.Resolve("map", workspace, cwd);
        var docs = Repos.Registered(ws);
        if (repo is not null)
        {
            var doc = docs.FirstOrDefault(d => d.Id == repo)
                ?? throw new FactoryException($"map: no repo {repo} is registered in {ws} (knowledge/repos/{repo}.md)");
            var top = Found(ws, doc) ?? throw new FactoryException($"map: no checkout of {repo} is known on this machine; run {Repos.HowToRecord(doc)} once");
            return Map(groma, ws, doc, top, pins, output) ? 0 : 1;
        }

        var ok = true;
        if (docs.Count == 0) output.Say($"No repo is registered in {ws}.");
        foreach (var doc in docs)
        {
            if (GromaMap.LeftOut(ws, doc.Id)) output.Say($"{doc.Id}: skipped, registered with no map (map: none in its repo doc); to give it one, run: factory map {doc.Id}");
            else if (Found(ws, doc) is { } top) ok &= Map(groma, ws, doc, top, pins, output);
            else output.Say($"{doc.Id}: skipped, no checkout known on this machine (run {Repos.HowToRecord(doc)} once)");
        }
        if (GromaMap.Exists(Path.Combine(ws, "groma"))) ok &= MapWorkspace(groma, ws, pins, setUp: false, output);
        return ok ? 0 : 1;
    }

    /// <summary>
    /// The workspace's own map in groma/ at its root (decision-16): rescanned when
    /// it exists; otherwise set up when <paramref name="setUp"/> and groma
    /// recommends a scanner, and left unwritten when it recommends none.
    /// </summary>
    static bool MapWorkspace(string groma, string ws, IReadOnlyList<LockScanner> pins, bool setUp, Output output)
    {
        output.Say($"workspace ({ws})");
        var dir = Path.Combine(ws, "groma");
        var map = new GromaMap(groma, ws, dir, zeroFootprint: false, pins, output, ownMap: true);
        if (GromaMap.Exists(dir)) return map.Refresh();
        if (!setUp) return true;
        if (GromaMap.Discover(groma, ws, output) is not { } recommended) return false;
        if (recommended.Count == 0)
        {
            output.Say("The workspace has no code groma can scan (groma recommends no scanner), so it gets no map; nothing written.");
            return true;
        }
        return map.SetUp(Path.GetFileName(ws), boardInRepo: true, recommended);
    }

    static string? Found(string ws, Repos.RepoDoc doc) => Repos.Checkout(ws, doc);

    /// <summary>Maps one repo; once it has a map, its doc no longer says `map: none`.</summary>
    static bool Map(string groma, string ws, Repos.RepoDoc doc, string top, IReadOnlyList<LockScanner> pins, Output output)
    {
        var ok = SetUpOrRefresh(groma, ws, doc, top, pins, output);
        if (GromaMap.Exists(GromaMap.DirFor(ws, doc.Id, doc.Footprint, top)) && GromaMap.DropLeftOut(ws, doc.Id))
            output.Ok($"knowledge/repos/{doc.Id}.md: map: none removed, so factory map with no repo includes it; commit the workspace");
        return ok;
    }

    static bool SetUpOrRefresh(string groma, string ws, Repos.RepoDoc doc, string top, IReadOnlyList<LockScanner> pins, Output output)
    {
        output.Say($"{doc.Id} ({top}, footprint {doc.Footprint})");
        var none = doc.Footprint == "none";
        var dir = GromaMap.DirFor(ws, doc.Id, doc.Footprint, top);
        if (none) RegisterCommand.AddExclude(top, GromaMap.Link);
        var map = new GromaMap(groma, top, dir, none, pins, output);
        if (GromaMap.Exists(dir))
        {
            // At none the link may be missing on this machine (a fresh clone); SetUp would init again.
            if (none && !Path.Exists(Path.Combine(top, GromaMap.Link))) File.CreateSymbolicLink(Path.Combine(top, GromaMap.Link), dir);
            return map.Refresh();
        }
        return map.SetUp(doc.Title, boardInRepo: doc.Footprint == "full");
    }
}
