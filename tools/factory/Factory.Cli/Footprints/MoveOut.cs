using System.Text;
using Factory.Cli.Commands;

namespace Factory.Cli.Footprints;

/// <summary>
/// A move that takes the repo's specs, glossary, skills' config and map out of the product repo, to the
/// workspace's targets/&lt;repo&gt;/. The new footprint holds when it ends; the branch only removes what is left.
/// Out of full, the board goes too (<see cref="BoardMove"/>); from full to specs, only the board does.
/// The workspace has its copies before anything is deleted from the branch.
/// </summary>
public static class MoveOut
{
    const string OpenSpec = "openspec/", Glossary = "GLOSSARY.md", Map = "groma/", MapState = Map + ".groma-state/";

    /// <summary>What leaves the repo. A groma/ that holds no map is the team's own folder.</summary>
    static string[] Leaving(Move move, ProductRepo.Commit latest) =>
    [
        .. move.To.Footprint == "none" ? new[] { OpenSpec, Glossary, SkillsConfig.RepoDir } : [],
        .. move.To.Footprint == "none" && HasMap(latest) ? new[] { Map } : [],
        .. move.From.Footprint == "full" ? new[] { BoardMove.Folder } : [],
    ];

    static bool HasMap(ProductRepo.Commit latest) => latest.Files.Contains(Map + "project.md");

    /// <summary>Refuses, before anything is written, when the repo's latest files cannot be moved.</summary>
    public static void CheckFiles(Move move, ProductRepo.Commit latest)
    {
        if (!latest.Files.Contains(OpenSpec + "config.yaml") && !latest.Files.Contains(OpenSpec + "config.yml"))
            throw new FactoryException($"footprint: {latest.Name} of {move.Id} has no openspec/ with a config.yaml; "
                + "if a pull request adds the factory files, merge it first. Nothing changed");
        if (move.From.Footprint == "full") BoardMove.CheckOut(move, latest);
        if (move.To.Footprint != "none" || move.NoMap || !HasMap(latest)) return;
        var link = Path.Combine(move.Product.Top, GromaMap.Link);
        var target = new FileInfo(link).LinkTarget;
        if (latest.Files.Any(f => f == GromaMap.Link || f.StartsWith(GromaMap.Link + "/", StringComparison.Ordinal))
            || (target is null ? Path.Exists(link) : Path.GetFullPath(target, move.Product.Top) != Path.GetFullPath(move.To.MapDir)))
            throw new FactoryException($"footprint: {link} is in the way of the link to the map; remove it, or pass --no-map. Nothing changed");
    }

    public static int Run(Move move, ProductRepo.Commit latest, Output output)
    {
        var (ws, repo) = (move.Workspace, move.Product.Top);
        output.Say($"Moving {move.Id} from footprint {move.From.Footprint} to {move.To.Footprint}, from {latest.Name} ({latest.Sha[..7]})");
        var before = Machine.RunSplit("git", repo, "rev-parse", "--abbrev-ref", "HEAD").Stdout.Trim();
        var branch = move.Product.Branch(latest, $"factory-footprint-{move.To.Footprint}");
        output.Ok($"product repo: on new branch {branch}");
        bool indexed;
        try
        {
            var (map, none, full) = (!move.NoMap && HasMap(latest), move.To.Footprint == "none", move.From.Footprint == "full");
            // First: the tracker doc has the board's prefix.
            if (full) BoardMove.Out(move, latest, output);
            if (none) ToWorkspace(move, latest, map, output);
            else KeepSpecs(move, latest, output);
            FromRepo(move, latest, output);
            if (map && none) LinkMap(move, output);
            if (map && full) GromaMap.DropWorkSource(move.Toolkit, repo, output);
            indexed = IndexCommand.Run(["--workspace", ws], ws, output) == 0;
        }
        catch (Exception e) when (e is FactoryException or IOException or UnauthorizedAccessException)
        {
            // Both were clean when the move began, so all of it is in git's hands.
            throw new FactoryException($"footprint: the move stopped half way: {e.Message}\n"
                + $"No commit was made. See what it left with git status in {ws} and {repo}; {repo} was on {before} and is now on {branch}.");
        }

        if (move.Product.NotPushed(latest, Leaving(move, latest)) is > 0 and var n)
            output.Warn($"your local {latest.Branch} has {n} commit(s) on these files that {latest.Name} does not have; what they change did not move, so carry it over to targets/{move.Id}/");
        if (!indexed) output.Warn("factory index found problems (above); fix them, then run factory index");
        var what = move.To.Footprint == "none" ? "It only removes files that are no longer used."
            : "It removes the board, which is no longer used, and brings the specs, glossary and skills' config into line.";
        output.Say("");
        output.Say($"{move.Id} is at footprint {move.To.Footprint} now. Nothing is committed; what is left for you:");
        output.Say($"  1. Review the workspace and commit it:  git -C {ws} add -A && git -C {ws} commit -m 'Move {move.Id} to footprint {move.To.Footprint}'");
        output.Say($"  2. Review branch {branch} in {repo} and commit it:  git -C {repo} add -A && git -C {repo} commit -m 'Move the factory files out of the repo'");
        output.Say(latest.Remote is { } remote
            ? $"  3. Push it (git -C {repo} push -u {remote} {branch}) and open a pull request to {latest.Branch}. {what}"
            : $"  3. Merge it into {latest.Branch}. {what}");
        return indexed ? 0 : 1;
    }

    /// <summary>Makes the store in the workspace from the branch's files, and has the workspace and this machine name it.</summary>
    static void ToWorkspace(Move move, ProductRepo.Commit latest, bool map, Output output)
    {
        var ws = move.Workspace;
        var store = move.To.Store!;
        var written = SkillsConfig.Written(move);

        var openspec = Copy(latest.Files.Where(f => f.StartsWith(OpenSpec, StringComparison.Ordinal)), f => f);
        output.Ok($"{store}/openspec/ ({openspec} files)");
        if (latest.Files.Contains(Glossary)) Copy([Glossary], f => f);
        else Write(move.To.Glossary());
        output.Ok($"{store}/{Glossary}");
        foreach (var doc in move.To.AgentDocs()) Write(doc);
        if (!Rendered.Record(ws, move.To.AgentDocs().Select(f => (f.Rel, f.Text)))) throw new FactoryException("the workspace is not a git repository");
        output.Ok($"{store}/agents/ written for footprint {move.To.Footprint}");
        var own = latest.Files.Where(f => f.StartsWith(SkillsConfig.RepoDir, StringComparison.Ordinal) && !written.Contains(f[SkillsConfig.RepoDir.Length..])).Order(StringComparer.Ordinal).ToList();
        Copy(own, f => "agents/" + f[SkillsConfig.RepoDir.Length..]);
        foreach (var f in own) output.Ok($"{store}/agents/{f[SkillsConfig.RepoDir.Length..]}, unchanged");
        if (map)
        {
            var files = Copy(latest.Files.Where(f => f.StartsWith(Map, StringComparison.Ordinal) && !f.StartsWith(MapState, StringComparison.Ordinal)), f => f);
            output.Ok($"{store}/{Map} ({files} files)");
        }

        var (code, text) = Machine.Run(move.OpenSpec, ws, "store", "register", Path.Combine(ws, store), "--id", move.Id, "--yes");
        if (code != 0) throw new FactoryException($"openspec store register failed\n{text}");
        RegisterCommand.AddStore(Path.Combine(ws, Cli.Workspace.ConfigFile), move.Id, store);
        output.Ok($"store {move.Id} registered on this machine and listed in factory.yml");

        // The doc says map: none only for a repo with no map on purpose: one it never got is not.
        var to = new FootprintLayout(move.To, move.To.Repo with { NoMap = move.NoMap || (!map && move.From.Repo.NoMap) });
        var path = Path.Combine(ws, to.RepoDocRel);
        var (doc2, saysWhere) = RepoDocEdit.Apply(File.ReadAllText(path), move.From, to);
        File.WriteAllText(path, doc2, new UTF8Encoding(false));
        output.Ok($"{to.RepoDocRel}: footprint {to.Footprint}{(to.Repo.NoMap ? ", map: none" : "")}");
        if (!saysWhere) output.Warn($"{to.RepoDocRel}: check its How to get context; at {to.Footprint} it says: {to.Whereabouts}");
        if (!map && !to.Repo.NoMap) output.Warn($"map: {latest.Name} has none to move; to set one up, run: factory map {move.Id}");

        int Copy(IEnumerable<string> files, Func<string, string> to)
        {
            var n = 0;
            foreach (var rel in files)
            {
                BoardMove.CopyFile(Path.Combine(move.Product.Top, rel), Path.Combine(ws, store, to(rel)));
                n++;
            }
            return n;
        }

        static void Write(FootprintFile file)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file.FullPath)!);
            File.WriteAllText(file.FullPath, file.Text, new UTF8Encoding(false));
        }
    }

    /// <summary>The repo's side of a move to specs, whose specs, glossary and map stay: the skills' config for specs, and no board.</summary>
    static void KeepSpecs(Move move, ProductRepo.Commit latest, Output output)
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

    /// <summary>Takes the factory's files, and groma's block in the agent instructions, out of the branch's working tree.</summary>
    static void FromRepo(Move move, ProductRepo.Commit latest, Output output)
    {
        var repo = move.Product.Top;
        var folders = Leaving(move, latest);
        var leaving = latest.Files.Where(f => folders.Any(l => l.EndsWith('/') ? f.StartsWith(l, StringComparison.Ordinal) : f == l)).ToList();
        // groma's own state, which git ignores.
        if (folders.Contains(Map) && Directory.Exists(Path.Combine(repo, MapState))) Directory.Delete(Path.Combine(repo, MapState), recursive: true);
        move.Product.Remove(leaving);
        // Backlog.md makes its folders before it needs them, and git does not keep those.
        foreach (var folder in folders.Where(l => l.EndsWith('/'))) Prune(Path.Combine(repo, folder));
        output.Ok($"product repo: {leaving.Count} factory files removed{(move.NoMap && HasMap(latest) ? ", the map with them (--no-map)" : "")}");
        foreach (var file in GromaMap.InstructionFiles.Where(f => move.To.Footprint == "none" && latest.Files.Contains(f)))
            if (GromaMap.RemoveBlock(Path.Combine(repo, file))) output.Ok($"product repo: groma's block removed from {file}");
        // Never committed, so no other copy exists: the person's to keep or delete.
        foreach (var left in folders.Where(l => Path.Exists(Path.Combine(repo, l))))
            output.Warn($"product repo: {left} still holds files git ignores; they were left there and did not move");
    }

    /// <summary>Deletes the empty folders in and at <paramref name="dir"/>.</summary>
    static void Prune(string dir)
    {
        if (!Directory.Exists(dir) || new DirectoryInfo(Path.TrimEndingDirectorySeparator(dir)).LinkTarget is not null) return;
        foreach (var sub in Directory.GetDirectories(dir)) Prune(sub);
        if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
    }

    static void LinkMap(Move move, Output output)
    {
        var repo = move.Product.Top;
        RegisterCommand.AddExclude(repo, GromaMap.Link);
        var link = Path.Combine(repo, GromaMap.Link);
        if (!Path.Exists(link)) File.CreateSymbolicLink(link, move.To.MapDir);
        output.Ok($"product repo: {GromaMap.Link} leads to the map, listed in .git/info/exclude");
    }
}
