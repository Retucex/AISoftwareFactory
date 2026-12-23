using System.Text.RegularExpressions;
using Factory.Cli.Backlog;
using Factory.Cli.Commands;
using Factory.Cli.Work;

namespace Factory.Cli.Footprints;

/// <summary>
/// The part of a move to `full` that concerns the board. The first run makes the repo a board of its own on the
/// branch and recreates the repo's open tasks and its decisions there; the workspace's board is only read. The run
/// after the merge archives the originals, whose numbers stay taken, and updates the workspace's own docs.
/// </summary>
public static class BoardIn
{
    public const string Config = BoardOut.Folder + "config.yml";
    const string Specs = "openspec/", Archived = Specs + "changes/archive/", Glossary = "GLOSSARY.md";

    /// <summary>A task or decision of the repo on the workspace's board.</summary>
    /// <param name="Rel">Its file; when it was renamed since the move was prepared, the name it had then.</param>
    public sealed record Item(string Id, string Rel, string Blob);

    /// <summary>What of the workspace's board is the repo's.</summary>
    /// <param name="Tasks">Its open tasks.</param>
    /// <param name="Shared">Open tasks that are another repo's too, with those repos; they stay.</param>
    /// <param name="Others">Every other open task.</param>
    /// <param name="Finished">How many of its tasks are finished; they stay too.</param>
    sealed record Board(List<BacklogTask> Tasks, List<string> Decisions, List<(BacklogTask Task, List<string> Repos)> Shared, List<BacklogTask> Others, int Finished);

    static Board Read(Move move)
    {
        var ws = move.Workspace;
        // A workspace need not have a board; the repo then starts with an empty one.
        if (!File.Exists(Path.Combine(ws, Config))) return new([], [], [], [], 0);
        var owners = new ItemOwners(Repos.Registered(ws).Select(r => r.Id));
        var board = Cli.Backlog.Board.Load(ws, "footprint");
        var open = BoardOut.Open(board).Select(t => (Task: t, owners.OfTask(t.Labels).Repos)).ToList();
        var decisions = WorkLoader.ParseDecisions(new BoardTool(Tool(move), ws).Run("decision", "list", "--json"));
        return new(
            open.Where(t => t.Repos is [var only] && only == move.Id).Select(t => t.Task).ToList(),
            decisions.Where(d => owners.OfDecision(d.Title).Repos.Contains(move.Id)).Select(d => d.Id).ToList(),
            open.Where(t => t.Repos.Count > 1 && t.Repos.Contains(move.Id)).Select(t => (t.Task, t.Repos.Where(r => r != move.Id).ToList())).ToList(),
            open.Where(t => !t.Repos.Contains(move.Id)).Select(t => t.Task).ToList(),
            board.Tasks.Count(t => Cli.Backlog.Board.Is(t.Status, board.Done) && owners.OfTask(t.Labels).Repos.Contains(move.Id)));
    }

    static string Tool(Move move) => BoardTool.Find(move.Toolkit) ?? throw new FactoryException("footprint: backlog is not installed; run: factory install. Nothing changed");

    /// <summary>Refuses, before anything is written, when a board cannot be made or the originals could not be archived for review.</summary>
    public static void Check(Move move)
    {
        Tool(move);
        MoveChecks.NoAutoCommit(move.Workspace);
    }

    /// <summary>
    /// The repo's open tasks and its decisions on the workspace's board as git has them, which is how they are: the
    /// workspace is clean. With <paramref name="prepared"/>, also what that move recreated and is not archived, whatever its status or labels now.
    /// </summary>
    public static List<Item> Copies(Move move, PreparedMove? prepared)
    {
        var board = Read(move);
        var files = OnBoard(move.Workspace);
        var tracked = new ProductRepo(move.Workspace).Tracked("backlog");
        var before = (prepared?.Copies.Keys ?? []).Where(r => r.StartsWith(BoardOut.Folder, StringComparison.Ordinal)).ToLookup(BoardIds.Of, StringComparer.OrdinalIgnoreCase);
        return board.Tasks.Select(t => t.Id).Concat(board.Decisions).Concat(prepared?.Numbers.Keys ?? []).Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(files.ContainsKey).Order(Comparer<string>.Create(IdOrder.Compare)).Select(id => new Item(id, before[id].FirstOrDefault() ?? files[id], tracked.GetValueOrDefault(files[id])
                ?? throw new FactoryException($"footprint: git does not track {files[id]} in {move.Workspace}; commit it first. Nothing changed"))).ToList();
    }

    /// <summary>The file of each task and decision of a board that is not archived, by id.</summary>
    static Dictionary<string, string> OnBoard(string dir) => BoardIds.Files(dir).Where(f => !f.Rel.StartsWith("backlog/archive/", StringComparison.Ordinal))
        .DistinctBy(f => f.Id, StringComparer.OrdinalIgnoreCase).ToDictionary(f => f.Id, f => f.Rel, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Makes the board on the branch, recreates the items there, and updates their numbers in the branch's specs,
    /// open changes and glossary. The result's files are all the board's.
    /// </summary>
    /// <param name="copied">The files the move has copied into the repo from the workspace's store.</param>
    public static BoardMap Run(Move move, ProductRepo.Commit latest, List<string> copied, Output output)
    {
        var (ws, repo, id, store) = (move.Workspace, move.Product.Top, move.Id, move.From.Store is { } s ? s + "/" : "");
        var backlog = Tool(move);
        var (code, text) = RegisterCommand.InitBoard(backlog, repo, move.To.Repo.Title);
        if (code != 0) throw new FactoryException($"backlog init failed\n{text}");
        output.Ok("product repo: backlog/ (backlog init)");

        var board = Read(move);
        var map = new BoardCopy(new BoardTool(backlog, ws), new BoardTool(backlog, repo), id, intoRepo: true, Place, output).Run(board.Tasks, board.Decisions);
        if (map.Numbers.Count == 0) output.Ok($"the workspace's board has no open task and no decision of {id}, so the new board is empty");

        var moved = new MovedText(map.Numbers, store.Length > 0 ? p => map.Place(p) : null);
        var specs = (store.Length > 0 ? copied : latest.Files.ToList()).Where(f => f == Glossary || (f.StartsWith(Specs, StringComparison.Ordinal) && !f.StartsWith(Archived, StringComparison.Ordinal))).ToList();
        var changed = specs.Count(f => OldNumbers.Rewrite(Path.Combine(repo, f), t =>
        {
            // What a move out of full left of a link to one of these; the item is in the repo again.
            foreach (var n in map.Numbers.Keys) t = t.Replace($"({n}, on {BoardCopy.WorkspaceBoard})", $"({n})", StringComparison.OrdinalIgnoreCase);
            return moved.Apply(t, store + f, f);
        }));
        if (changed > 0) output.Ok($"old numbers updated in {changed} of {id}'s specs, open changes and glossary");

        Stays(id, board, output);
        // A number that stayed the same by chance is right wherever it stands.
        var old = map.Numbers.Where(n => n.Key != n.Value).Select(n => n.Key).ToList();
        var skipped = BoardOut.Skipped(move);
        BoardOut.MentionsLeft(output, $"mentions of old numbers in {id}'s other files, which were not changed:",
            [.. move.Product.Mentions(latest, old, skipped).Select(m => OldNumbers.Mention(m.File, m.Line, m.Text)),
             .. Lines(repo, copied.Where(f => f.StartsWith(SkillsConfig.RepoDir, StringComparison.Ordinal)), old)]);
        // decision-1 may be the workspace's in a text that moved, and another decision on the new board.
        var there = BoardIds.Files(repo).Select(f => f.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var files = OnBoard(ws);
        BoardOut.MentionsLeft(output, $"mentions of items that stay on {BoardCopy.WorkspaceBoard}, by a number that is another item's on {id}'s; say in the moved text whose they are:",
            Lines(ws, map.Numbers.Keys.Where(files.ContainsKey).Select(n => files[n]).Concat(store.Length > 0 ? specs.Select(f => store + f) : []),
                BoardIds.Files(ws).Select(f => f.Id).Where(i => there.Contains(i) && !map.Numbers.ContainsKey(i)).Distinct().ToList()));

        return map with { Files = BoardIds.Files(repo).ToDictionary(f => f.Id, f => f.Rel, StringComparer.OrdinalIgnoreCase) };

        // Where a file of the workspace that an item names is, from the repo's root. At specs an item may still name targets/, from before.
        NewPlace? Place(string path) =>
            path.StartsWith($"targets/{id}/agents/", StringComparison.Ordinal) ? new(SkillsConfig.RepoDir + path[$"targets/{id}/agents/".Length..])
            : path.StartsWith($"targets/{id}/", StringComparison.Ordinal) ? new(path[$"targets/{id}/".Length..])
            : Path.Exists(Path.Combine(ws, path)) ? new(null, null, $"`{path}` in the workspace") : null;
    }

    /// <summary>Names what the move leaves on the workspace's board, and the links between tasks it cuts.</summary>
    static void Stays(string id, Board board, Output output)
    {
        foreach (var (task, repos) in board.Shared) output.Warn($"{task.Id} stays on {BoardCopy.WorkspaceBoard}, as it is labelled {string.Join(" and ", repos)} too: {task.Title}");
        if (board.Finished > 0) output.Ok($"{board.Finished} finished task(s) of {id} stay on {BoardCopy.WorkspaceBoard}");
        var moving = board.Tasks.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);
        var staying = board.Shared.Select(s => s.Task).Concat(board.Others).ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);
        var cut = moving.Values.SelectMany(t => Links(t, staying)).Concat(staying.Values.SelectMany(t => Links(t, moving))).ToList();
        if (cut.Count > 0) output.Warn($"links between a task that moves and one that stays do not go across boards: {string.Join("; ", cut)}");

        static IEnumerable<string> Links(BacklogTask t, Dictionary<string, BacklogTask> others) =>
            t.Dependencies.Where(others.ContainsKey).Select(d => $"{t.Id} depends on {d}")
                .Concat(t.Id.LastIndexOf('.') is > 0 and var dot && others.ContainsKey(t.Id[..dot]) ? [$"{t.Id} is a subtask of {t.Id[..dot]}"] : []);
    }

    /// <summary>Says now, before the pull request, what `factory index` will find on the new board: a label its config does not list, or a change that does not validate.</summary>
    public static void CheckNew(Move move, Output output)
    {
        LinkCheck.Run(move.Product.Top, output, strict: false, new ToolReads(), move.Id);
        TaskDocs.Run(move.Product.Top, output, move.Id, move.Workspace);
    }

    /// <summary>
    /// Which of <paramref name="missing"/> are really not on the default branch. A task's or decision's file has its
    /// title in its name and moves when it is archived, so any file there with its id counts; so does one whose original was archived meanwhile.
    /// </summary>
    public static List<string> NotThere(IEnumerable<string> missing, IEnumerable<string> there, PreparedMove prepared, List<Item> items)
    {
        var ids = there.Where(f => f.StartsWith(BoardOut.Folder, StringComparison.Ordinal)).Select(BoardIds.Of).OfType<string>()
            .Concat(prepared.Numbers.Where(n => items.All(i => !i.Id.Equals(n.Key, StringComparison.OrdinalIgnoreCase))).Select(n => n.Value)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return missing.Where(f => !f.StartsWith(BoardOut.Folder, StringComparison.Ordinal) || BoardIds.Of(f) is not { } id || !ids.Contains(id)).ToList();
    }

    /// <summary>Archives the originals on the workspace's board, with what the person said is carried over.</summary>
    public static void Archive(Move move, PreparedMove prepared, List<Item> items, Output output)
    {
        var tool = new BoardTool(Tool(move), move.Workspace);
        foreach (var item in items)
        {
            tool.Run(DecisionLinks.IsDecision(item.Id) ? "decision" : "task", "archive", item.Id);
            output.Ok($"{item.Id} archived in the workspace: {(prepared.Numbers.TryGetValue(item.Id, out var now) ? $"it is {now} on {move.Id}'s board" : $"it was made after the move was prepared, and you carried it over to {move.Id}'s board")}");
        }
        foreach (var (task, repos) in Read(move).Shared) output.Warn($"{task.Id} stays on {BoardCopy.WorkspaceBoard}, as it is labelled {string.Join(" and ", repos)} too: {task.Title}");
    }

    /// <summary>Records the old and new numbers, and updates them in the workspace's own docs.</summary>
    public static void UpdateNumbers(Move move, PreparedMove prepared, Output output)
    {
        var (ws, id) = (move.Workspace, move.Id);
        OldNumbers.Save(ws, id, move.To.Footprint, prepared.Numbers);
        var map = new BoardMap(prepared.Numbers, new Dictionary<string, string>(), BoardCopy.WorkspaceBoard, $"{id}'s board");
        var others = Repos.Registered(ws).Where(r => r.Id != id).SelectMany(r => new[] { r.Id, r.Title }).Distinct().ToList();
        var left = OldNumbers.InWorkspace(ws, prepared.Numbers, [id, move.To.Repo.Title], others, BoardOut.Taken(ws, id, orWorkspace: false), output, map);
        BoardOut.MentionsLeft(output, $"mentions in the workspace of {id}'s items by their old numbers, or of another board's; the old numbers name the archived originals:", left);

        if (!File.Exists(Path.Combine(ws, Config))) return;
        var finished = Cli.Backlog.Board.Load(ws, "footprint") is var b ? b.Tasks.Where(t => Cli.Backlog.Board.Is(t.Status, b.Done)).Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase) : [];
        BoardOut.MentionsLeft(output, $"tasks and decisions that stay on {BoardCopy.WorkspaceBoard} and name ones that moved, which were not changed:",
            Lines(ws, OnBoard(ws).Where(f => !finished.Contains(f.Key)).Select(f => f.Value).Order(StringComparer.Ordinal), prepared.Numbers.Keys.ToList()));
    }

    /// <summary>A `file:line: text` for each line of <paramref name="files"/> that mentions one of <paramref name="ids"/>.</summary>
    static List<string> Lines(string root, IEnumerable<string> files, IReadOnlyCollection<string> ids)
    {
        if (ids.Count == 0) return [];
        var mention = new Regex(MovedText.Mention(ids), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return files.Where(f => File.Exists(Path.Combine(root, f))).SelectMany(f => File.ReadLines(Path.Combine(root, f)).Index()
            .Where(l => mention.IsMatch(l.Item)).Select(l => OldNumbers.Mention(f, l.Index + 1, l.Item))).ToList();
    }
}
