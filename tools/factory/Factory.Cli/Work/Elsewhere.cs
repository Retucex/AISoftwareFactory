using Factory.Cli.Backlog;

namespace Factory.Cli.Work;

/// <summary>
/// The board as other worktrees and branches hold it (decision-12), for the
/// work view. Reads the git repo that holds the workspace's backlog/ (the
/// product repo at footprint full, the workspace repo at none and specs):
/// each other worktree's files on disk, uncommitted edits included, and each
/// local or already-fetched branch not merged into this checkout. Only task
/// files a place changed since it split from this checkout are read, so a
/// stale branch does not show old states. It never fetches and never writes.
/// Task files are parsed directly (<see cref="Board.ReadTask"/>), so a change
/// to Backlog.md's file format hits this first.
///
/// Branches and worktrees, here or in a target repo, whose name holds a task
/// ID are shown against that task too; nothing depends on that naming.
/// Any git failure leaves the view as it was: this part is best effort.
/// </summary>
public static class Elsewhere
{
    /// <summary>What other places hold: tasks' states, tasks only there, and those tasks' file text.</summary>
    public sealed record Found(List<TaskElsewhere> States, List<WorkTask> Only, Dictionary<string, string> Texts);

    /// <summary>The text of each task file one place changed.</summary>
    public sealed record Changed(Place Place, List<string> Files);

    /// <summary>A place and one name it goes by (a worktree's folder, its branch), matched for task IDs.</summary>
    public sealed record Named(Place Place, string Name);

    public static Found Load(string ws, IReadOnlyList<WorkTask> local)
    {
        List<Changed> boards = [];
        List<Named> named = [];
        try
        {
            if (Top(ws) is { } top)
            {
                var (b, n) = Read(ws, top);
                boards = b;
                named.AddRange(n);
                foreach (var target in Targets(ws, top)) named.AddRange(Names(target));
            }
        }
        catch (FactoryException) { }
        return Merge(local, boards, named);
    }

    /// <summary>
    /// Joins what places hold with this board's tasks. A task whose status
    /// elsewhere differs from here gets a state; a task not here is listed once
    /// (from the first place that has it) and gets a state for each place.
    /// A place whose name holds a known task ID gets a state with no status,
    /// unless it already has one for that task.
    /// </summary>
    public static Found Merge(IReadOnlyList<WorkTask> local, IEnumerable<Changed> boards, IEnumerable<Named> named)
    {
        var cmp = StringComparer.OrdinalIgnoreCase;
        var here = local.GroupBy(t => t.Id, cmp).ToDictionary(g => g.Key, g => g.First(), cmp);
        var states = new List<TaskElsewhere>();
        var only = new List<WorkTask>();
        var texts = new Dictionary<string, string>(cmp);
        foreach (var board in boards)
        {
            foreach (var text in board.Files)
            {
                if (Board.ReadTask(text) is not { } t) continue;
                if (here.TryGetValue(t.Id, out var mine))
                {
                    if (!cmp.Equals(mine.Status, t.Status) && !states.Any(s => cmp.Equals(s.TaskId, t.Id) && s.Place == board.Place))
                        states.Add(new(mine.Id, board.Place, t.Status));
                    continue;
                }
                if (!texts.ContainsKey(t.Id))
                {
                    texts[t.Id] = text;
                    only.Add(new WorkTask(t.Id, t.Title, t.Status, t.Labels,
                        Board.Field(text, "parent_task_id").Scalar is { Length: > 0 } p ? p : null,
                        t.Dependencies, Board.Field(text, "references").List, t.Priority, t.Updated,
                        Board.Field(text, "assignee").List, board.Place.Name));
                }
                if (!states.Any(s => cmp.Equals(s.TaskId, t.Id) && s.Place == board.Place))
                    states.Add(new(t.Id, board.Place, t.Status));
            }
        }

        var known = here.Keys.Concat(texts.Keys).ToList();
        foreach (var n in named)
            foreach (var id in IdsIn(n.Name, known))
                if (!states.Any(s => cmp.Equals(s.TaskId, id) && s.Place == n.Place))
                    states.Add(new(here.TryGetValue(id, out var t) ? t.Id : id, n.Place, ""));
        return new Found(states, only, texts);
    }

    /// <summary>
    /// The known task IDs a branch or folder name holds: `build/task-65-x` holds
    /// TASK-65 and not TASK-6; `task-6.2` holds TASK-6.2. Case is ignored.
    /// </summary>
    public static List<string> IdsIn(string name, IEnumerable<string> known)
    {
        var found = new List<string>();
        foreach (var id in known)
        {
            var at = 0;
            while ((at = name.IndexOf(id, at, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                var end = at + id.Length;
                var before = at == 0 || !char.IsAsciiLetterOrDigit(name[at - 1]);
                // Not followed by a digit, nor by `.digit` (a subtask's ID).
                var after = end == name.Length || !(char.IsAsciiDigit(name[end])
                    || (name[end] == '.' && end + 1 < name.Length && char.IsAsciiDigit(name[end + 1])));
                if (before && after) { found.Add(id); break; }
                at = end;
            }
        }
        return found;
    }

    /// <summary>The other worktrees' board folders, for the view to watch.</summary>
    public static List<string> WatchFolders(string ws)
    {
        try
        {
            if (Top(ws) is not { } top) return [];
            var rel = RelativeTo(top, ws);
            var folders = Worktrees(top).Where(w => !SamePath(w.Path, top))
                .Select(w => Path.GetFullPath(Path.Combine(w.Path, rel, "backlog"))).Where(Directory.Exists).ToList();
            // Branch tips move here on a commit, checkout or fetch (packed refs aside).
            if (Git(top, "rev-parse", "--git-common-dir") is { } common)
                folders.Add(Path.GetFullPath(Path.Combine(Path.GetFullPath(common, top), "refs")));
            return folders.Where(Directory.Exists).ToList();
        }
        catch (FactoryException) { return []; }
    }

    // ------------------------------------------------------------------ git

    sealed record Worktree(string Path, string? Head, string? Branch);

    static (List<Changed> Boards, List<Named> Named) Read(string ws, string top)
    {
        var head = Git(top, "rev-parse", "HEAD");
        if (head is null) return ([], []);
        var rel = RelativeTo(top, ws).Replace('\\', '/');
        var board = rel == "." ? "backlog" : rel + "/backlog";
        string[] paths = ["--", board + "/tasks", board + "/completed"];

        var boards = new List<Changed>();
        var named = new List<Named>();
        var seen = new HashSet<string>(StringComparer.Ordinal) { head };
        var worktrees = Worktrees(top);
        var checkedOut = worktrees.Select(w => w.Branch).OfType<string>().ToHashSet(StringComparer.Ordinal);

        foreach (var w in worktrees)
        {
            if (SamePath(w.Path, top) || !Directory.Exists(w.Path) || w.Head is null) continue;
            var name = Path.GetFileName(w.Path.TrimEnd('/', '\\'));
            var place = new Place(name, $"worktree {w.Path}" + (w.Branch is null ? " (detached)" : $" on {Short(w.Branch)}"));
            named.Add(new(place, name));
            if (w.Branch is not null) named.Add(new(place, Short(w.Branch)));
            seen.Add(w.Head);
            if (Git(top, "merge-base", head, w.Head) is not { } mb) continue;
            var files = Lines(Git(w.Path, ["diff", "--name-only", "--no-renames", "--diff-filter=d", mb, .. paths]))
                .Concat(Lines(Git(w.Path, ["ls-files", "--others", "--exclude-standard", .. paths])))
                .Distinct(StringComparer.Ordinal);
            var texts = files.Select(f => Path.Combine(w.Path, f)).Where(File.Exists).Select(File.ReadAllText).ToList();
            if (texts.Count > 0) boards.Add(new(place, texts));
        }

        foreach (var (refName, sha) in Refs(top))
        {
            if (refName.StartsWith("refs/heads/", StringComparison.Ordinal) && checkedOut.Contains(refName)) continue;
            if (!seen.Add(sha)) continue;
            var name = Short(refName);
            var place = new Place(name, refName.StartsWith("refs/remotes/", StringComparison.Ordinal) ? $"fetched branch {name}" : $"branch {name}");
            named.Add(new(place, name));
            if (Git(top, "merge-base", head, sha) is not { } mb) continue;
            var texts = Lines(Git(top, ["diff", "--name-only", "--no-renames", "--diff-filter=d", mb, sha, .. paths]))
                .Select(f => Git(top, "show", $"{sha}:{f}", raw: true)).OfType<string>().ToList();
            if (texts.Count > 0) boards.Add(new(place, texts));
        }
        return (boards, named);
    }

    /// <summary>The places of a target repo (any branch or worktree but merged ones), named for matching only: `repo:branch`.</summary>
    static List<Named> Names(string top)
    {
        var repo = Path.GetFileName(top.TrimEnd('/', '\\'));
        var places = new List<Place>();
        foreach (var w in Worktrees(top))
            if (w.Branch is not null)
                places.Add(new($"{repo}:{Short(w.Branch)}", $"{repo}: worktree {w.Path} on {Short(w.Branch)}"));
        foreach (var (refName, _) in Refs(top))
            places.Add(new($"{repo}:{Short(refName)}", $"{repo}: " + (refName.StartsWith("refs/remotes/", StringComparison.Ordinal) ? "fetched branch " : "branch ") + Short(refName)));
        return places.DistinctBy(p => p.Name).Select(p => new Named(p, p.Name)).ToList();
    }

    /// <summary>Target repos (targets/&lt;repo&gt;/) that are git working trees of their own.</summary>
    static IEnumerable<string> Targets(string ws, string top)
    {
        var dir = Path.Combine(ws, "targets");
        if (!Directory.Exists(dir)) yield break;
        foreach (var d in Directory.EnumerateDirectories(dir).Order(StringComparer.Ordinal))
            if (Top(d) is { } t && SamePath(t, d) && !SamePath(t, top)) yield return t;
    }

    static List<Worktree> Worktrees(string top)
    {
        var list = new List<Worktree>();
        string? path = null, head = null, branch = null;
        foreach (var line in Lines(Git(top, "worktree", "list", "--porcelain")).Append(""))
        {
            if (line.Length == 0)
            {
                if (path is not null) list.Add(new(path, head, branch));
                path = head = branch = null;
            }
            else if (line.StartsWith("worktree ", StringComparison.Ordinal)) path = line[9..];
            else if (line.StartsWith("HEAD ", StringComparison.Ordinal)) head = line[5..];
            else if (line.StartsWith("branch ", StringComparison.Ordinal)) branch = line[7..];
        }
        return list;
    }

    /// <summary>Local, then fetched, branches not merged into HEAD, with their tips; no symbolic `origin/HEAD`.</summary>
    static IEnumerable<(string Ref, string Sha)> Refs(string top) =>
        Lines(Git(top, "for-each-ref", "--no-merged=HEAD", "--format=%(refname)%09%(objectname)", "refs/heads", "refs/remotes"))
            .Select(l => l.Split('\t'))
            .Where(p => p.Length == 2 && !p[0].EndsWith("/HEAD", StringComparison.Ordinal))
            .Select(p => (p[0], p[1]))
            .OrderBy(r => r.Item1.StartsWith("refs/remotes/", StringComparison.Ordinal));

    static string Short(string refName) =>
        refName.StartsWith("refs/heads/", StringComparison.Ordinal) ? refName[11..]
        : refName.StartsWith("refs/remotes/", StringComparison.Ordinal) ? refName[13..] : refName;

    static string? Top(string dir) => Git(dir, "rev-parse", "--show-toplevel") is { } t ? Path.GetFullPath(t) : null;

    /// <summary><paramref name="ws"/> relative to the repo's top. Git gives the top with links resolved, so <paramref name="ws"/> is resolved too (a workspace under /tmp on macOS, or any linked folder).</summary>
    static string RelativeTo(string top, string ws) => Path.GetRelativePath(Paths.Real(top), Paths.Real(ws));

    static bool SamePath(string a, string b) =>
        string.Equals(Path.GetFullPath(a).TrimEnd('/', '\\'), Path.GetFullPath(b).TrimEnd('/', '\\'), StringComparison.Ordinal);

    static IEnumerable<string> Lines(string? output) =>
        (output ?? "").Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0);

    static string? Git(string dir, params string[] args) => Git(dir, args, raw: false);

    static string? Git(string dir, string a, string b, bool raw) => Git(dir, [a, b], raw);

    /// <summary>git's standard output, trimmed unless <paramref name="raw"/>; null when git fails or is missing.</summary>
    static string? Git(string dir, string[] args, bool raw)
    {
        if (!Directory.Exists(dir)) return null;
        var (code, stdout, _) = Machine.RunSplit("git", dir, args);
        return code != 0 ? null : raw ? stdout : stdout.Trim();
    }
}
