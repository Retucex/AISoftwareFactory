using System.Text;
using Factory.Cli.Backlog;
using Factory.Cli.Commands;

namespace Factory.Cli.Footprints;

/// <summary>
/// The part of a move out of `full` that concerns the board: the repo's open tasks and its decisions are recreated
/// on the workspace's board, their old numbers updated, and backlog/ goes with the branch. Finished tasks stay in
/// git history, and the repo doc names the commit that holds them.
/// </summary>
public static class BoardOut
{
    /// <summary>The board's folder in the repo.</summary>
    public const string Folder = "backlog/";
    const string Config = Folder + "config.yml", Specs = "openspec/", Archive = "openspec/changes/archive/", Glossary = "GLOSSARY.md";

    /// <summary>Refuses, before anything is written, when the repo's latest board cannot be moved.</summary>
    public static void Check(Move move, ProductRepo.Commit latest)
    {
        var (ws, repo) = (move.Workspace, move.Product.Top);
        if (!latest.Files.Contains(Config))
            throw new FactoryException($"footprint: {latest.Name} of {move.Id} has no {Config}; if a pull request adds the board, merge it first. Nothing changed");
        if (!File.Exists(Path.Combine(repo, Config)))
            throw new FactoryException($"footprint: the branch checked out in {repo} has no {Folder}; switch to {latest.Branch} first. Nothing changed");
        if (!File.Exists(Path.Combine(ws, Config)))
            throw new FactoryException($"footprint: {ws} has no {Config}, so there is no board to move the tasks to. Nothing changed");
        if (FlatYaml.GetScalar(File.ReadAllText(Path.Combine(ws, Config)), "auto_commit") == "true")
            throw new FactoryException($"footprint: Backlog.md commits each edit in {ws} by itself (auto_commit), so the move could not be reviewed as one; run there: backlog config set autoCommit false. Nothing changed");
        if (BoardTool.Find(move.Toolkit) is null) throw new FactoryException("footprint: backlog is not installed; run: factory install");
        // Again after the fetch, which may have brought a task that a teammate took up.
        MoveChecks.NoneInProgress(move.From, move.Id);

        // At specs, index checks no label of the repo's tasks.
        if (move.To.Footprint != "none") return;
        var known = Labels(ws).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var board = Board.Load(repo, "footprint");
        var missing = Labels(repo).Where(l => !known.Contains(l) && Open(board).Any(t => t.Labels.Contains(l, StringComparer.OrdinalIgnoreCase))).ToList();
        if (missing.Count > 0)
            throw new FactoryException($"footprint: open tasks have labels that {move.Id}'s board lists and the workspace's does not ({string.Join(", ", missing)}); "
                + $"add them to labels: in {Path.Combine(ws, Config)} and commit it (no backlog command does). Nothing changed");

        static List<string> Labels(string dir) => Board.Field("---\n" + File.ReadAllText(Path.Combine(dir, Config)) + "\n---\n", "labels").List;
    }

    /// <summary>
    /// Recreates the board's items on the workspace's, and updates their numbers in the specs and glossary where the
    /// move has put those. Runs on the branch, which still has the old board, after the specs are in their new place.
    /// </summary>
    public static void Run(Move move, ProductRepo.Commit latest, Output output)
    {
        var (ws, repo, id) = (move.Workspace, move.Product.Top, move.Id);
        var backlog = BoardTool.Find(move.Toolkit)!;
        var (from, to) = (new BoardTool(backlog, repo), new BoardTool(backlog, ws));
        // The numbers in use before the move: a workspace doc may mean those.
        var taken = Taken(ws, id);
        var hasMap = move.To.Footprint == "none" && File.Exists(Path.Combine(move.To.MapDir, "project.md"));

        var map = new BoardCopy(from, to, id, intoRepo: false, Place, output).Run(Open(Board.Load(repo, "footprint")).ToList(), from.Decisions());
        OldNumbers.Save(ws, id, map.Numbers);
        if (map.Numbers.Count == 0) output.Ok("the repo's board has no open task and no decision, so nothing moved to the workspace's");

        // At none these are the workspace's copies, at specs the branch's own files.
        var inWorkspace = move.To.Footprint == "none";
        var text = new MovedText(map.Numbers, p => map.Place(p, linkable: inWorkspace));
        var root = inWorkspace ? move.To.Store + "/" : "";
        var changed = latest.Files.Where(f => f == Glossary || (f.StartsWith(Specs, StringComparison.Ordinal) && !f.StartsWith(Archive, StringComparison.Ordinal)))
            .Count(f => OldNumbers.Rewrite(Path.Combine(move.To.SpecsDir, f), t => text.Apply(t, f, root + f)));
        if (changed > 0) output.Ok($"old numbers updated in {changed} of {id}'s specs, open changes and glossary");

        // A number that stayed the same by chance is right wherever it stands.
        var changedNumbers = map.Numbers.Where(n => n.Key != n.Value).ToDictionary(StringComparer.OrdinalIgnoreCase);
        var others = Repos.Registered(ws).Where(r => r.Id != id).SelectMany(r => new[] { r.Id, r.Title }).Distinct().ToList();
        var left = OldNumbers.InWorkspace(ws, changedNumbers, [id, move.To.Repo.Title], others, taken, output);
        Say($"mentions in the workspace that may mean {id}'s old numbers or another board's; check them:", left);
        Say($"mentions of old numbers in {id}'s other files, which were not changed:", move.Product.Mentions(latest, changedNumbers.Keys, Skipped(move))
            .Select(m => OldNumbers.Mention(Place(m.File)?.Path ?? m.File, m.Line, m.Text)).ToList());

        NameOldBoard(move, latest, output);
        var stay = new[] { ("draft(s)", "drafts/"), ("doc(s)", "docs/"), ("milestone(s)", "milestones/"), ("archived decision(s)", "archive/decisions/") }
            .Select(k => (Name: k.Item1, Count: latest.Files.Count(f => f.StartsWith(Folder + k.Item2, StringComparison.Ordinal) && f.EndsWith(".md", StringComparison.Ordinal))))
            .Where(k => k.Count > 0).Select(k => $"{k.Count} {k.Name}").ToList();
        if (stay.Count > 0) output.Warn($"{string.Join(", ", stay)} of the repo's board did not move; they are in git history with the finished tasks");

        // Where a file of the repo that an item names is, from the workspace's root.
        NewPlace? Place(string path) =>
            move.To.Footprint == "none" && path == Glossary || (move.To.Footprint == "none" && (Under(path, Specs) || (hasMap && Under(path, "groma/")))) ? new($"{move.To.Store}/{path}")
            : move.To.Footprint == "none" && Under(path, SkillsConfig.RepoDir) ? new(path.Length < SkillsConfig.RepoDir.Length ? $"{move.To.Store}/agents" : $"{move.To.Store}/agents/{path[SkillsConfig.RepoDir.Length..]}")
            : latest.Files.Contains(path) || latest.Files.Any(f => f.StartsWith(path + "/", StringComparison.Ordinal)) ? new(null, null, $"`{path}` in {id}") : null;

        static bool Under(string path, string folder) => path.StartsWith(folder, StringComparison.Ordinal) || path + "/" == folder;

        void Say(string what, List<string> mentions)
        {
            if (mentions.Count == 0) return;
            output.Warn(what);
            foreach (var m in mentions) output.Say("          " + m);
        }
    }

    /// <summary>The repo's side of a move to specs, whose specs, glossary and map stay: the skills' config for specs, and no board.</summary>
    public static void KeepSpecs(Move move, ProductRepo.Commit latest, Output output)
    {
        var docs = move.To.AgentDocs();
        foreach (var doc in docs)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(doc.FullPath)!);
            File.WriteAllText(doc.FullPath, doc.Text, new UTF8Encoding(false));
        }
        var gone = SkillsConfig.Written(move).Select(n => SkillsConfig.RepoDir + n).Where(f => latest.Files.Contains(f) && docs.All(d => d.Rel != f)).ToList();
        move.Product.Remove(gone);
        output.Ok($"product repo: {SkillsConfig.RepoDir} written for footprint {move.To.Footprint}{(gone.Count > 0 ? $", without {string.Join(", ", gone.Select(Path.GetFileName))}" : "")}");

        var path = Path.Combine(move.Workspace, move.To.RepoDocRel);
        var (text, saysWhere) = RepoDocEdit.Apply(File.ReadAllText(path), move.From, move.To);
        File.WriteAllText(path, text, new UTF8Encoding(false));
        output.Ok($"{move.To.RepoDocRel}: footprint {move.To.Footprint}");
        if (!saysWhere) output.Warn($"{move.To.RepoDocRel}: check its How to get context; at {move.To.Footprint} it says: {move.To.Whereabouts}");
    }

    static IEnumerable<BacklogTask> Open(Board board) => board.Tasks.Where(t => !Board.Is(t.Status, board.Done));

    /// <summary>Whether the workspace's board, or another repo's own, has an item of a number. A board this machine has no checkout of may have any.</summary>
    static Func<string, bool> Taken(string ws, string id)
    {
        var boards = Repos.Registered(ws).Where(r => r.Footprint == "full" && r.Id != id).Select(r => Repos.Checkout(ws, r)).ToList();
        if (boards.Contains(null)) return _ => true;
        var ids = boards.OfType<string>().Append(ws).SelectMany(BoardIds.Files).Select(f => f.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return ids.Contains;
    }

    /// <summary>What the search for mentions leaves out: the board, the specs, which were updated or are history, and the docs the toolkit writes.</summary>
    static List<string> Skipped(Move move) => [Folder, Specs, Glossary, .. SkillsConfig.Written(move).Select(n => SkillsConfig.RepoDir + n)];

    static void NameOldBoard(Move move, ProductRepo.Commit latest, Output output)
    {
        var path = Path.Combine(move.Workspace, move.To.RepoDocRel);
        var note = $"The repo had its own board until it moved to `{move.To.Footprint}`, and its finished tasks are in the repo's git history: the last commit that holds the board is `{latest.Sha}`. "
            + $"In a checkout, `git grep -l \"^status: \" {latest.Sha} -- {Folder}tasks {Folder}completed` lists the tasks' files and `git show \"<line>\"` prints one.";
        File.WriteAllText(path, RepoDocEdit.AddNote(File.ReadAllText(path), move.To.Whereabouts, note), new UTF8Encoding(false));
        output.Ok($"{move.To.RepoDocRel} names {latest.Sha[..7]}, the last commit that holds the repo's own board");
    }
}
