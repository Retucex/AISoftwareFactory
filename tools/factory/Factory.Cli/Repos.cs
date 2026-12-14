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
    public static string NormalizeUrl(string url)
    {
        var u = url.Trim();
        var scheme = u.IndexOf("://", StringComparison.Ordinal);
        if (scheme > 0 && u[..scheme].All(c => char.IsAsciiLetterLower(c) || c == '+')) u = u[(scheme + 3)..];
        var at = u.IndexOf('@');
        if (at > 0 && u.IndexOf('/') is var slash && (slash < 0 || at < slash)) u = u[(at + 1)..];
        var colon = u.IndexOf(':');
        if (colon >= 0) u = u[..colon] + "/" + u[(colon + 1)..];
        if (u.EndsWith(".git", StringComparison.Ordinal)) u = u[..^4];
        return u.TrimEnd('/').ToLowerInvariant();
    }

    /// <summary>The git working tree holding <paramref name="dir"/> and its origin URL, or null.</summary>
    public static (string Top, string Url)? Origin(string dir)
    {
        var (code, top) = Machine.Run("git", dir, "rev-parse", "--show-toplevel");
        if (code != 0 || top.Length == 0) return null;
        var (urlCode, url) = Machine.Run("git", top, "remote", "get-url", "origin");
        return urlCode == 0 && url.Length > 0 ? (Path.GetFullPath(top), url) : null;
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
}
