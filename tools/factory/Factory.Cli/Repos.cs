namespace Factory.Cli;

/// <summary>
/// Finding the registered repo a folder is in (spec repo-lookup): by its origin URL against the
/// `resource:` key of each listed workspace's knowledge/repos/ docs, since URLs are the same on every
/// machine and paths are not (decision-5); a repo with no origin by the checkout this machine recorded
/// (decision-23). Commands and hooks all ask <see cref="Here"/> and then <see cref="Find"/>.
/// </summary>
public static class Repos
{
    /// <summary>A repo's registration: its workspace, repo doc and footprint.</summary>
    public sealed record Registration(string Workspace, string Doc, string Footprint)
    {
        /// <summary>The repo's name: its doc's file name.</summary>
        public string Id => Path.GetFileNameWithoutExtension(Doc);
    }

    /// <summary>A git working tree, a worktree included, and its origin URL (null: it has none).</summary>
    public sealed record GitRepo(string Top, string? Url);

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

    /// <summary>The git working tree holding <paramref name="dir"/>, or null outside one.</summary>
    public static GitRepo? Here(string dir) => Top(dir) is { } top ? new GitRepo(top, OriginUrl(top)) : null;

    /// <summary>The origin, normalized, of the workspace <paramref name="ws"/> when it is a repo itself, to know the repo doc that is about it.</summary>
    public static string? SelfUrl(string ws) =>
        Here(ws) is { Url: { } url } o && Paths.Real(o.Top) == Paths.Real(ws) ? NormalizeUrl(url) : null;

    /// <summary>The origin URL of the working tree at <paramref name="top"/>, or null when it has none.</summary>
    public static string? OriginUrl(string top)
    {
        var (code, url) = Machine.Run("git", top, "remote", "get-url", "origin");
        return code == 0 && url.Length > 0 ? url : null;
    }

    /// <summary>
    /// The registration of <paramref name="repo"/> in <paramref name="workspaces"/> (default: those listed on this
    /// machine), or null. Origin decides for every repo that has one. Reads files and starts no program.
    /// </summary>
    public static Registration? Find(GitRepo repo, IReadOnlyList<string>? workspaces = null) =>
        repo.Url is { } url ? ByUrl(url, workspaces ?? Machine.Workspaces()) : ByCheckout(repo.Top, workspaces);

    static Registration? ByUrl(string url, IReadOnlyList<string> workspaces)
    {
        var want = NormalizeUrl(url);
        foreach (var ws in workspaces)
            foreach (var doc in Registered(ws))
                if (doc.Url.Length > 0 && NormalizeUrl(doc.Url) == want) return new Registration(ws, DocPath(ws, doc.Id), doc.Footprint);
        return null;
    }

    /// <summary>The registration whose recorded checkout is the same git repo as the working tree <paramref name="top"/>: that folder, or a worktree of it.</summary>
    static Registration? ByCheckout(string top, IReadOnlyList<string>? workspaces)
    {
        if (GitDir(top) is not { } git) return null;
        foreach (var c in Recorded(workspaces))
            if (string.Equals(GitDir(c.Path), git, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                return new Registration(c.Workspace, DocPath(c.Workspace, c.Id),
                    FlatYaml.GetScalar(File.ReadAllText(DocPath(c.Workspace, c.Id)), "footprint") ?? "none");
        return null;
    }

    /// <summary>
    /// The registration of a repo that got its origin after it was registered: its checkout is recorded, and its doc
    /// has no `resource:`. <see cref="Find"/> does not find it until that is set. Null for any other repo.
    /// </summary>
    public static Registration? GainedOrigin(GitRepo repo, IReadOnlyList<string>? workspaces = null) =>
        repo.Url is not null && ByCheckout(repo.Top, workspaces) is { } reg
            && string.IsNullOrEmpty(FlatYaml.GetScalar(File.ReadAllText(reg.Doc), "resource")) ? reg : null;

    /// <summary>What to say of a repo no listed workspace registers: how to register it, or how to get it recognised again.</summary>
    public static string NotRegistered(string command, GitRepo repo) =>
        $"{command}: no workspace on this machine registers {repo.Top}{(GainedOrigin(repo) is null ? $"; add it with: factory register {repo.Top}" : " by its origin")}{Hint(repo)}";

    /// <summary>
    /// For a repo <see cref="Find"/> does not find: a line for each registered repo it may be, each after a line end,
    /// with the way to have it found; "" when there is none. Those are the repo registered before it had an origin and,
    /// for one with no origin, the repos with no URL whose checkout is no longer where this machine recorded it.
    /// </summary>
    public static string Hint(GitRepo repo)
    {
        if (GainedOrigin(repo) is { } reg) return $"\nit is {reg.Id}, registered before it had an origin: {SetResource(reg, repo.Url!)}";
        if (repo.Url is not null) return "";
        return string.Concat(Machine.Workspaces().SelectMany(ws => Registered(ws)
            .Where(d => d.Url.Length == 0 && Machine.Checkout(ws, d.Id) is { } path && !HasGit(path))
            .Select(d => $"\nif it is {d.Id}, which was in {Machine.Checkout(ws, d.Id)}, record where it is now: factory register {repo.Top} --name {d.Id}")));
    }

    /// <summary>What to do for a repo that <see cref="GainedOrigin"/>.</summary>
    public static string SetResource(Registration reg, string url) => $"set resource: {url} in {reg.Doc}";

    /// <summary>The command that records a checkout of <paramref name="doc"/> on this machine; with no URL, only its name can say which repo it is.</summary>
    public static string HowToRecord(RepoDoc doc) =>
        doc.Url.Length > 0 ? "factory map <path to its checkout>" : $"factory register <path to its checkout> --name {doc.Id}";

    static string DocPath(string ws, string id) => Path.Combine(ws, "knowledge", "repos", id + ".md");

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

    /// <summary>The checkout of <paramref name="doc"/> this machine recorded, when it is still a git checkout and has no other origin; else null.</summary>
    public static string? Checkout(string ws, RepoDoc doc)
    {
        if (Machine.Checkout(ws, doc.Id) is not { } top || !HasGit(top)) return null;
        return doc.Url.Length == 0 || OriginUrl(top) is not { } url || NormalizeUrl(url) == NormalizeUrl(doc.Url) ? top : null;
    }

    /// <summary>
    /// The folder in workspace <paramref name="ws"/> that holds the board of <paramref name="doc"/>, `targets/&lt;repo&gt;/`
    /// (decision-24). Null at full, whose board is in the repo, and when there is none: an older workspace keeps the
    /// repo's tasks on its own board, labelled with the repo's name.
    /// </summary>
    public static string? TargetBoard(string ws, RepoDoc doc) => TargetBoard(ws, doc.Id, doc.Footprint);

    /// <inheritdoc cref="TargetBoard(string, RepoDoc)"/>
    public static string? TargetBoard(string ws, string id, string footprint) =>
        footprint != "full" && Path.Combine(ws, "targets", id) is var dir && File.Exists(Path.Combine(dir, "backlog", "config.yml")) ? dir : null;

    /// <summary>The boards of the registered repos of <paramref name="ws"/> that are in targets/, each with its folder.</summary>
    public static List<(string Id, string Folder)> TargetBoards(string ws) =>
        [.. Registered(ws).Select(r => (r.Id, Folder: TargetBoard(ws, r)!)).Where(b => b.Folder is not null)];

    /// <summary>A registered repo's checkout on this machine: the workspace, the repo doc's id and the folder.</summary>
    public sealed record RecordedCheckout(string Workspace, string Id, string Path);

    /// <summary>
    /// The recorded checkouts that count (decision-23): of a listed workspace (or of <paramref name="workspaces"/>) that still has the
    /// repo's doc, in a folder that is still a git checkout. In the order the workspaces are listed. Starts no
    /// program, so a session hook can call it; <see cref="Checkout"/> also checks the origin.
    /// </summary>
    public static IEnumerable<RecordedCheckout> Recorded(IReadOnlyList<string>? workspaces = null)
    {
        var lines = Machine.Checkouts().Select(c => (Root: Paths.Real(c.Workspace), c.Id, c.Path)).ToList();
        if (lines.Count == 0) yield break;
        foreach (var ws in workspaces ?? Machine.Workspaces())
        {
            var root = Paths.Real(ws);
            if (!File.Exists(Path.Combine(root, Workspace.ConfigFile))) continue;
            foreach (var c in lines.Where(c => c.Root == root))
                if (File.Exists(Path.Combine(root, "knowledge", "repos", c.Id + ".md")) && HasGit(c.Path))
                    yield return new RecordedCheckout(ws, c.Id, c.Path);
        }
    }

    /// <summary>
    /// The <see cref="Recorded"/> checkouts below <paramref name="dir"/>, at any depth. None for the home folder
    /// and those above it: they hold everything, so they say nothing about what is worked on there.
    /// </summary>
    public static IEnumerable<RecordedCheckout> Below(string dir) =>
        Paths.Inside(Paths.Home, dir) ? [] : Recorded().Where(c => Paths.Inside(c.Path, dir));

    /// <summary>
    /// Whether <paramref name="dir"/> is in a git repo, by its files: also true where <see cref="Top"/> finds no
    /// working tree, in a bare repo or one git refuses to read, so that no work lands elsewhere from there.
    /// </summary>
    public static bool InGit(string dir)
    {
        for (var d = new DirectoryInfo(Paths.Real(dir)); d is not null; d = d.Parent)
            if (HasGit(d.FullName) || IsGitDir(d.FullName)) return true;
        return false;
    }

    /// <summary>
    /// The folder that holds the repository of the working tree <paramref name="top"/>, links resolved: one and the same
    /// for a checkout and its worktrees, as `git rev-parse --git-common-dir`. Null when there is none. Read from git's
    /// own files: a session hook asks it of every recorded checkout.
    /// </summary>
    static string? GitDir(string top)
    {
        var git = Path.Combine(top, ".git");
        if (File.Exists(git))
        {
            const string Key = "gitdir:";
            var line = File.ReadAllText(git).Trim();
            if (!line.StartsWith(Key, StringComparison.Ordinal)) return null;
            git = Path.GetFullPath(line[Key.Length..].Trim(), Paths.Real(top));
            // A worktree's own folder names the one it shares; a submodule's is its own.
            var common = Path.Combine(git, "commondir");
            if (File.Exists(common)) git = Path.GetFullPath(File.ReadAllText(common).Trim(), git);
        }
        return Directory.Exists(git) ? Path.TrimEndingDirectorySeparator(Paths.Real(git)) : null;
    }

    /// <summary>Whether <paramref name="dir"/> is the top of a git working tree, by its files. A worktree's .git is a file that names the real one.</summary>
    public static bool HasGit(string dir) => Path.Combine(dir, ".git") is var git && (File.Exists(git) || IsGitDir(git));

    static bool IsGitDir(string dir) =>
        File.Exists(Path.Combine(dir, "HEAD")) && (File.Exists(Path.Combine(dir, "commondir"))
            || (Directory.Exists(Path.Combine(dir, "objects")) && Directory.Exists(Path.Combine(dir, "refs"))));
}
