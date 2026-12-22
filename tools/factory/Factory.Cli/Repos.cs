namespace Factory.Cli;

/// <summary>
/// Finding the workspace that registered a repo, by its origin URL against the
/// `resource:` key of each listed workspace's knowledge/repos/ docs. URLs are
/// the same on every machine, paths are not (decision-5).
/// </summary>
public static class Repos
{
    /// <summary>A repo's registration: its workspace, repo doc and footprint.</summary>
    public sealed record Registration(string Workspace, string Doc, string Footprint);

    /// <summary>
    /// A URL reduced to host/path, lowercase, so the ssh and https forms of one
    /// remote compare equal: `git@host:a/b.git` and `https://host/a/b` are `host/a/b`.
    /// </summary>
    public static string NormalizeUrl(string url) => HostPath(url).ToLowerInvariant();

    /// <summary>A URL's host/path, as <see cref="NormalizeUrl"/> but in the case it is written in.</summary>
    public static string HostPath(string url)
    {
        var u = url.Trim();
        var scheme = u.IndexOf("://", StringComparison.Ordinal);
        if (scheme > 0 && u[..scheme].All(c => char.IsAsciiLetterLower(c) || c == '+')) u = u[(scheme + 3)..];
        var at = u.IndexOf('@');
        if (at > 0 && u.IndexOf('/') is var slash && (slash < 0 || at < slash)) u = u[(at + 1)..];
        var colon = u.IndexOf(':');
        if (colon >= 0) u = u[..colon] + "/" + u[(colon + 1)..];
        u = u.TrimEnd('/');
        if (u.EndsWith(".git", StringComparison.Ordinal)) u = u[..^4];
        return u.TrimEnd('/');
    }

    /// <summary>The top of the git working tree holding <paramref name="dir"/>, or null outside one.</summary>
    public static string? Top(string dir)
    {
        var (code, top) = Machine.Run("git", dir, "rev-parse", "--show-toplevel");
        return code == 0 && top.Length > 0 ? Path.GetFullPath(top) : null;
    }

    /// <summary>The git working tree holding <paramref name="dir"/> and its origin URL, or null.</summary>
    public static (string Top, string Url)? Origin(string dir) =>
        Top(dir) is { } top && OriginUrl(top) is { } url ? (top, url) : null;

    /// <summary>The origin URL of the working tree at <paramref name="top"/>, or null when it has none.</summary>
    public static string? OriginUrl(string top)
    {
        var (code, url) = Machine.Run("git", top, "remote", "get-url", "origin");
        return code == 0 && url.Length > 0 ? url : null;
    }

    /// <summary>The registration of <paramref name="url"/> in this machine's workspaces, or null.</summary>
    public static Registration? Find(string url)
    {
        var want = NormalizeUrl(url);
        foreach (var ws in Machine.Workspaces())
        {
            var dir = Path.Combine(ws, "knowledge", "repos");
            if (!Directory.Exists(dir)) continue;
            foreach (var file in Directory.EnumerateFiles(dir, "*.md").Order(StringComparer.Ordinal))
            {
                var text = File.ReadAllText(file);
                if (FlatYaml.GetScalar(text, "resource") is not { Length: > 0 } res || NormalizeUrl(res) != want) continue;
                return new Registration(ws, file, FlatYaml.GetScalar(text, "footprint") ?? "none");
            }
        }
        return null;
    }

    /// <summary>A repo doc of a workspace's knowledge/repos/: its id (the file name), title, footprint and URL.</summary>
    public sealed record RepoDoc(string Id, string Title, string Footprint, string Url);

    /// <summary>The repos registered in workspace <paramref name="ws"/>, by id.</summary>
    public static List<RepoDoc> Registered(string ws)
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

    /// <summary>The checkout of <paramref name="doc"/> this machine recorded, when it is still a git checkout of the same origin; else null.</summary>
    public static string? Checkout(string ws, RepoDoc doc)
    {
        if (Machine.Checkout(ws, doc.Id) is not { } top || !Directory.Exists(top)) return null;
        if (doc.Url.Length == 0) return top;
        return Origin(top) is { } o && NormalizeUrl(o.Url) == NormalizeUrl(doc.Url) ? top : null;
    }
}
