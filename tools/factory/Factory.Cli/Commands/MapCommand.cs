namespace Factory.Cli.Commands;

/// <summary>
/// `factory map [--workspace DIR] [&lt;repo&gt;]`: set up a registered repo's groma
/// map when it has none, keep its scanners at the lockfile's versions, and
/// rescan it (change groma-maps). &lt;repo&gt; is a repo name or the path of its
/// checkout; with none, every registered repo whose checkout this machine
/// knows. groma runs in the checkout, so a repo is found through the machine's
/// checkouts list, which register and a path given here fill.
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
        // A checkout path given from inside the product repo names its workspace by its origin.
        var path = repo is not null && (repo.Contains('/') || repo.Contains('\\') || repo == ".") ? Path.GetFullPath(repo, cwd) : null;
        var ws = workspace is null && path is not null && Repos.Origin(path) is { } o && Repos.Find(o.Url) is { } reg
            ? reg.Workspace
            : Workspace.Resolve("map", workspace, cwd);
        var docs = Registered(ws);
        var pins = toolkit.Lock().Scanners;

        if (path is not null)
        {
            var (top, url) = Repos.Origin(path) ?? throw new FactoryException($"map: {path} is not a git checkout with an origin remote");
            var doc = docs.FirstOrDefault(d => d.Url.Length > 0 && Repos.NormalizeUrl(d.Url) == Repos.NormalizeUrl(url))
                ?? throw new FactoryException($"map: {url} is not registered in {ws}; run: factory register {top}");
            Machine.RecordCheckout(ws, doc.Id, top);
            return Map(groma, ws, doc, top, pins, output) ? 0 : 1;
        }
        if (repo is not null)
        {
            var doc = docs.FirstOrDefault(d => d.Id == repo)
                ?? throw new FactoryException($"map: no repo {repo} is registered in {ws} (knowledge/repos/{repo}.md)");
            var top = Found(ws, doc) ?? throw new FactoryException($"map: no checkout of {repo} is known on this machine; run factory map <path to its checkout> once");
            return Map(groma, ws, doc, top, pins, output) ? 0 : 1;
        }

        var ok = true;
        if (docs.Count == 0) output.Say($"No repo is registered in {ws}.");
        foreach (var doc in docs)
        {
            if (Found(ws, doc) is { } top) ok &= Map(groma, ws, doc, top, pins, output);
            else output.Say($"{doc.Id}: skipped, no checkout known on this machine (run factory map <path to its checkout> once)");
        }
        return ok ? 0 : 1;
    }

    /// <summary>A repo doc of knowledge/repos/: its id (the file name), title, footprint and URL.</summary>
    sealed record RepoDoc(string Id, string Title, string Footprint, string Url);

    static List<RepoDoc> Registered(string ws)
    {
        var dir = Path.Combine(ws, "knowledge", "repos");
        if (!Directory.Exists(dir)) return [];
        return Directory.EnumerateFiles(dir, "*.md").Order(StringComparer.Ordinal).Select(f =>
        {
            var text = File.ReadAllText(f);
            var id = Path.GetFileNameWithoutExtension(f);
            return new RepoDoc(id, FlatYaml.GetScalar(text, "title") ?? id, FlatYaml.GetScalar(text, "footprint") ?? "none",
                FlatYaml.GetScalar(text, "resource") ?? "");
        }).ToList();
    }

    /// <summary>The recorded checkout of <paramref name="doc"/>, when it is still a git checkout of the same origin.</summary>
    static string? Found(string ws, RepoDoc doc)
    {
        if (Machine.Checkout(ws, doc.Id) is not { } top || !Directory.Exists(top)) return null;
        if (doc.Url.Length == 0) return top;
        return Repos.Origin(top) is { } o && Repos.NormalizeUrl(o.Url) == Repos.NormalizeUrl(doc.Url) ? top : null;
    }

    static bool Map(string groma, string ws, RepoDoc doc, string top, IReadOnlyList<LockScanner> pins, Output output)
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
        return map.SetUp(doc.Title);
    }
}
