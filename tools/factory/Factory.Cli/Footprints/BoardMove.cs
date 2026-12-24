using Factory.Cli.Backlog;
using Factory.Cli.Commands;
using Factory.Cli.Work;

namespace Factory.Cli.Footprints;

/// <summary>
/// The part of a move that concerns the repo's own board (decision-24): its whole backlog/ goes to or from the product
/// repo as files, so no ID and no prefix changes. Its open tasks then get the paths that are different in the new place,
/// through Backlog.md. The workspace's own board is only read.
/// </summary>
public static class BoardMove
{
    /// <summary>The board's folder, in the folder that holds it.</summary>
    public const string Folder = "backlog/", Config = Folder + "config.yml";

    static string Tool(Move move) => BoardTool.Find(move.Toolkit) ?? throw new FactoryException("footprint: backlog is not installed; run: factory install. Nothing changed");

    /// <summary>Refuses, before anything is written, when the board cannot go into the repo. Returns the short a repo with no board gets one with, else null.</summary>
    public static string? CheckIn(Move move)
    {
        Tool(move);
        if (!Shorts.Exists(move.From.BoardDir)) return Shorts.For("footprint", move.Workspace, move.Id, move.To.Repo.Title, null, $"factory register {move.Product.Top} --prefix <short> makes its board");
        NoAutoCommit(move.From.BoardDir);
        return null;
    }

    /// <summary>Refuses, before anything is written, when the repo's latest board cannot leave it.</summary>
    public static void CheckOut(Move move, ProductRepo.Commit latest)
    {
        var repo = move.Product.Top;
        Tool(move);
        if (!latest.Files.Contains(Config))
            throw new FactoryException($"footprint: {latest.Name} of {move.Id} has no {Config}; if a pull request adds the board, merge it first. Nothing changed");
        if (!Shorts.Exists(repo))
            throw new FactoryException($"footprint: the branch checked out in {repo} has no {Folder}; switch to {latest.Branch} first. Nothing changed");
        if (Path.Exists(Path.Combine(move.To.BoardDir, "backlog")))
            throw new FactoryException($"footprint: {Path.Combine(move.To.BoardDir, "backlog")} is there already, where the repo's board goes; move it away first. Nothing changed");
        NoAutoCommit(repo);
        // Again after the fetch, which may have brought a task that a teammate took up.
        MoveChecks.NoneInProgress(move.From, move.Id);
    }

    /// <summary>The move's edits stay uncommitted, and Backlog.md may be set to commit its own.</summary>
    static void NoAutoCommit(string dir)
    {
        if (FlatYaml.GetScalar(File.ReadAllText(Path.Combine(dir, Config)), "auto_commit") == "true")
            throw new FactoryException($"footprint: Backlog.md commits each edit in {dir} by itself (auto_commit), so the move could not be reviewed as one; run there: backlog config set autoCommit false. Nothing changed");
    }

    /// <summary>Copies the board from the branch to the workspace.</summary>
    public static void Out(Move move, ProductRepo.Commit latest, Output output)
    {
        var files = latest.Files.Where(f => f.StartsWith(Folder, StringComparison.Ordinal)).ToList();
        foreach (var f in files) CopyFile(Path.Combine(move.Product.Top, f), Path.Combine(move.To.BoardDir, f));
        output.Ok($"targets/{move.Id}/{Folder} ({files.Count} files), every ID as it was");
        Moved(move, output);
    }

    /// <summary>
    /// After the board's files are in their new place: updates the paths of its open tasks, and says what shares its
    /// prefix and what of the repo's is on the workspace's board, where it stays.
    /// </summary>
    public static void Moved(Move move, Output output)
    {
        var dir = move.To.BoardDir;
        var tool = new BoardTool(Tool(move), dir);
        var board = Board.Load(dir, "footprint");
        var open = board.Tasks.Where(t => !Board.Is(t.Status, board.Done)).Select(t => t.Id).ToList();
        tool.Start(open);
        var changed = 0;
        foreach (var id in open)
        {
            var (references, documentation) = tool.Links(id);
            string[] edits = [.. Edits("ref", references), .. Edits("doc", documentation)];
            if (edits.Length == 0) continue;
            tool.Run(["task", "edit", id, .. edits]);
            changed++;
        }
        if (changed > 0) output.Ok($"paths in the references and documentation of {changed} open task(s) updated");

        var prefix = Shorts.Of(dir).ToUpperInvariant();
        if (Shorts.OwnerOf(move.Workspace, move.Id, prefix) is { } other)
            output.Warn($"{move.Id}'s board keeps its prefix {prefix}, which {other} has too: {prefix}-1 may mean a task of either, so say whose it is");
        Staying(move, output);

        IEnumerable<string> Edits(string field, IEnumerable<string> values) => values.Select(v => (Was: v, Now: Place(move, v))).Where(v => v.Now != v.Was)
            .SelectMany(v => new[] { $"--remove-{field}", v.Was, $"--add-{field}", v.Now });
    }

    /// <summary>
    /// A task's reference or documentation as it reads on the board's new place. What is beside the board moves with it,
    /// so only the skills' config, and paths and elements written for the workspace's root, read differently.
    /// </summary>
    internal static string Place(Move move, string value)
    {
        const string agents = "agents/";
        if (move.To.Footprint != "full")
            return move.To.Footprint == "none" && value.StartsWith(SkillsConfig.RepoDir, StringComparison.Ordinal) ? agents + value[SkillsConfig.RepoDir.Length..] : value;
        var element = $"{WorkGraph.GromaPrefix}{move.Id}/";
        if (value.StartsWith(element, StringComparison.OrdinalIgnoreCase)) return WorkGraph.GromaPrefix + value[element.Length..];
        var home = $"targets/{move.Id}/";
        var rel = value.StartsWith(home, StringComparison.Ordinal) ? value[home.Length..] : value;
        return move.From.Footprint == "none" && rel.StartsWith(agents, StringComparison.Ordinal) ? SkillsConfig.RepoDir + rel[agents.Length..] : rel;
    }

    /// <summary>Names the repo's open tasks and its decisions on the workspace's own board: a workspace older than the repos' boards has them there.</summary>
    static void Staying(Move move, Output output)
    {
        var ws = move.Workspace;
        if (!Shorts.Exists(ws)) return;
        var owners = new ItemOwners(Repos.Registered(ws).Select(r => r.Id));
        var board = Board.Load(ws, "footprint");
        foreach (var t in board.Tasks.Where(t => !Board.Is(t.Status, board.Done) && owners.OfTask(t.Labels).Repos.Contains(move.Id)))
            output.Warn($"{t.Id} stays on the workspace's board: {t.Title}");
        var decisions = WorkLoader.ParseDecisions(new BoardTool(Tool(move), ws).Run("decision", "list", "--json")).Where(d => owners.OfDecision(d.Title).Repos.Contains(move.Id)).Select(d => d.Id).ToList();
        if (decisions.Count > 0) output.Warn($"{decisions.Count} decision(s) of {move.Id} stay on the workspace's board: {string.Join(", ", decisions)}");
    }

    /// <summary>Says now, before the pull request, what `factory index` will find on the board in the repo.</summary>
    public static void CheckNew(Move move, Output output)
    {
        LinkCheck.Run(move.Product.Top, output, strict: false, new ToolReads(), move.Id);
        TaskDocs.Run(move.Product.Top, output, move.Id, move.Workspace);
    }

    internal static void CopyFile(string source, string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        if (new FileInfo(source).LinkTarget is { } link) File.CreateSymbolicLink(target, link);
        else File.Copy(source, target);
    }
}
