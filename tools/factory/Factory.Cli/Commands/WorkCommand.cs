using Factory.Cli.Backlog;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory work [--repo NAME] [--workspace DIR] &lt;task&gt;`: what a task needs from any folder, since a session's
/// own context follows the folder it started in: the task's repos with their checkouts and where their files are,
/// the folder to run backlog in, the workspace's CLAUDE.md by path, and the notices in force for those repos.
/// The task is looked for on the current workspace's board and those of its repos, then in the other listed
/// workspaces. Only reads: the board files are read directly, as `factory next` does (docs/conventions.md §5.2).
/// </summary>
public static class WorkCommand
{
    /// <summary>What --repo takes for the workspace's own board, whose IDs can be the same as a repo's.</summary>
    const string OwnBoard = "workspace";

    public static int Run(string[] args, string cwd, Output output)
    {
        string? workspace = null, repo = null, id = null;
        for (var i = 0; i < args.Length; i++)
        {
            string Value() => i + 1 < args.Length ? args[++i] : throw new FactoryException($"work: {args[i]} needs a value");
            switch (args[i])
            {
                case "--workspace": workspace = Value(); break;
                case "--repo": repo = Value(); break;
                default:
                    if (args[i].StartsWith('-')) throw new FactoryException($"work: unknown option {args[i]}");
                    if (id is not null) throw new FactoryException("work: give one task");
                    id = args[i];
                    break;
            }
        }
        if (id is null) throw new FactoryException("work: name a task: factory work <task ID> (factory next lists them)");
        try
        {
            var here = Repos.Here(cwd);
            var current = Current(workspace, cwd, here);
            var (match, skipped) = Find(id, repo, current, only: !string.IsNullOrEmpty(workspace), here);
            Print(match, current, here, output);
            if (skipped.Count > 0)
            {
                output.Say("");
                foreach (var s in skipped) output.Say(s);
            }
            return 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException($"work: {e.Message}");
        }
    }

    /// <summary>A board that was read: the folder backlog finds it from, its workspace, and the repo whose own board it is (null: the workspace's).</summary>
    sealed record Source(string Folder, string Workspace, string? Repo, Board Board);

    /// <summary>A task with that ID, the docs of the registered repos it belongs to, and whether it is global: then there are none.</summary>
    sealed record Match(BacklogTask Task, Source From, List<Repos.RepoDoc> Repos, bool Global);

    /// <summary>
    /// The workspace of <paramref name="cwd"/>, as `factory notices` finds it, or null in a repo no workspace
    /// registers: the task can still be in any listed one. A product checkout kept inside a workspace's folder counts as the repo.
    /// </summary>
    static string? Current(string? given, string cwd, Repos.GitRepo? here)
    {
        if (!string.IsNullOrEmpty(given)) return Workspace.Resolve("work", given, cwd);
        var ws = Toolkit.FindUp(cwd, Workspace.ConfigFile);
        if (here is not null && (ws is null || !Paths.Inside(ws, here.Top)) && Repos.Find(here) is { } reg) return reg.Workspace;
        return ws ?? (Repos.InGit(cwd) ? null : Workspace.Locate("work", null, cwd).Root);
    }

    /// <summary>The one task <paramref name="id"/> names, and a line for each board that could not be searched. Several or none is an error.</summary>
    static (Match Match, List<string> Skipped) Find(string id, string? repo, string? current, bool only, Repos.GitRepo? here)
    {
        List<string> skipped = [];
        var others = only ? [] : Machine.Workspaces()
            .Where(w => File.Exists(Path.Combine(w, Workspace.ConfigFile)) && (current is null || Paths.Real(w) != Paths.Real(current))).ToList();
        if (current is null && others.Count == 0)
            throw new FactoryException("work: no workspace is listed on this machine; make one with: factory init <folder>");
        var matches = current is null ? [] : Search([current]);
        if (matches.Count == 0) matches = Search(others);
        if (matches.Count == 1) return (matches[0], skipped);

        if (matches.Count == 0)
            throw new FactoryException(string.Join('\n', [
                $"work: no task {id}{(repo is null ? "" : $" of {repo}")} on the boards of {string.Join(", ", current is null ? others : [current, .. others])} or their repos{(current is null && here is not null ? Repos.Hint(here) : "")}",
                .. skipped]));
        var many = matches.Select(m => m.From.Workspace).Distinct().Count() > 1;
        throw new FactoryException(string.Join('\n', [
            $"work: {matches.Count} tasks are {matches[0].Task.Id}; run the line of the one you mean:",
            .. matches.Select(m => $"  factory work {m.Task.Id} --repo {m.From.Repo ?? OwnBoard}{(many ? $" --workspace \"{m.From.Workspace}\"" : "")}"
                + $"   # {m.Task.Title} [{string.Join(", ", m.Repos.Select(r => r.Id).DefaultIfEmpty(m.Global ? ItemOwners.GlobalLabel : "no repo"))}]"),
            .. skipped]));

        List<Match> Search(List<string> workspaces)
        {
            // One board can be reached twice, as a listed workspace and as a repo of another: the repo says more.
            var sources = workspaces.SelectMany(ws => Sources(ws, repo, here, skipped))
                .GroupBy(s => Paths.Real(s.Folder)).Select(g => g.OrderBy(s => s.Repo is null).First());
            var found = sources.SelectMany(s => s.Board.Tasks.Where(t => Board.Is(t.Id, id)).Select(t => MatchOf(t, s))).ToList();
            // A repo's own board comes before the workspace's tasks labelled with its name.
            if (repo is null) return found;
            var own = found.Where(m => Board.Is(m.From.Repo ?? "", repo)).ToList();
            if (own.Count > 0) return own;
            var labelled = found.Where(m => m.Repos.Any(r => Board.Is(r.Id, repo))).ToList();
            return labelled.Count > 0 || !Board.Is(repo, OwnBoard) ? labelled : found.Where(m => m.From.Repo is null).ToList();
        }
    }

    /// <summary>The board of workspace <paramref name="ws"/> and those of its repos; with <paramref name="repo"/>, of that repo only.</summary>
    static List<Source> Sources(string ws, string? repo, Repos.GitRepo? here, List<string> skipped)
    {
        List<Source> sources = [];
        Read(ws, null);
        foreach (var doc in Repos.Registered(ws).Where(r => repo is null || Board.Is(r.Id, repo)))
        {
            if (doc.Footprint != "full")
            {
                if (Repos.TargetBoard(ws, doc) is { } target) Read(target, doc.Id);
            }
            else if (Checkout(ws, doc, here) is not { } top)
                skipped.Add($"Not searched: the board of {doc.Id}. {NoCheckout(doc)}");
            else if (Paths.Real(top) != Paths.Real(ws)) Read(top, doc.Id);
        }
        return sources;

        void Read(string folder, string? id)
        {
            try { sources.Add(new Source(folder, ws, id, Board.Load(folder, "work"))); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or FactoryException)
            {
                skipped.Add($"Not searched: the board of {id ?? ws}, which could not be read ({Path.Combine(folder, "backlog")}).");
            }
        }
    }

    static string NoCheckout(Repos.RepoDoc doc) => $"This machine has no checkout of it recorded; record one with: {Repos.HowToRecord(doc)}";

    static Match MatchOf(BacklogTask task, Source from)
    {
        var docs = Repos.Registered(from.Workspace).ToList();
        var owner = new ItemOwners(docs.Select(d => d.Id)).OfTask(task.Labels, from.Repo);
        return new Match(task, from, docs.Where(d => owner.Repos.Contains(d.Id)).ToList(), owner.Global);
    }

    /// <summary>The checkout the command runs in when it is of that repo, a worktree included; else the recorded one.</summary>
    static string? Checkout(string ws, Repos.RepoDoc doc, Repos.GitRepo? here) =>
        here is not null && Repos.Find(here, [ws])?.Id == doc.Id ? here.Top : Repos.Checkout(ws, doc);

    /// <summary>Agent-facing: conventions §7.</summary>
    static void Print(Match match, string? current, Repos.GitRepo? here, Output output)
    {
        var (task, from, repos, global) = match;
        var ws = from.Workspace;
        output.Say($"{task.Id}: {task.Title} [{task.Status}]");
        output.Say($"Workspace: {ws}{(current is null || Paths.Real(current) == Paths.Real(ws) ? "" : $" (not the current one, {current})")}");
        output.Say($"Run backlog in: {from.Folder}");
        var instructions = Path.Combine(ws, "CLAUDE.md");
        if (File.Exists(instructions))
            output.Say($"Before working, read the whole of {instructions} unless it is already loaded: it holds the workspace instructions. Resolve their relative paths against {ws}.");
        output.Say("");

        if (repos.Count == 0) output.Say($"{(global ? "The task is global: it belongs to no repo." : "The task names no repo.")} Its folder is the workspace: {ws}");
        for (var i = 0; i < repos.Count; i++)
        {
            if (i > 0) output.Say("");
            PrintRepo(ws, repos[i], Checkout(ws, repos[i], here), output);
        }

        if (NoticesCommand.ForTask(ws, repos.Select(r => r.Id).ToList()) is { Length: > 0 } notices)
        {
            output.Say("");
            output.Writer.Write(notices);
        }
    }

    static void PrintRepo(string ws, Repos.RepoDoc doc, string? checkout, Output output)
    {
        var none = doc.Footprint == "none";
        var target = Path.Combine(ws, "targets", doc.Id);
        // With no checkout, a path in the repo is all there is to say.
        string In(params string[] path) => none ? Path.Combine([target, .. path])
            : checkout is null ? $"{string.Join('/', path)} in the repo" : Path.Combine([checkout, .. path]);
        output.Say($"Repo {doc.Id} (footprint: {doc.Footprint})");
        output.Say($"  repo doc: {Path.Combine(ws, "knowledge", "repos", doc.Id + ".md")}");
        output.Say($"  checkout: {checkout ?? $"none. {NoCheckout(doc)}"}");
        output.Say($"  specs: {In("openspec")}{(none ? $" (openspec --store {doc.Id})" : "")}");
        output.Say($"  glossary: {In("GLOSSARY.md")}");
        output.Say($"  skills' config: {(none ? In("agents") : In("docs", "agents"))}");
        if (none) output.Say($"  {HookCommand.FootprintNoneRule}");
    }
}
