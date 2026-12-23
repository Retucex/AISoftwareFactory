using System.Text;
using Factory.Cli.Commands;

namespace Factory.Cli.Footprints;

/// <summary>
/// A move that takes the repo's specs, glossary, skills' config and map into the product repo, and to full its board
/// too (<see cref="BoardIn"/>), in two runs of the same command. From specs to full only the board is new there.
/// The first run puts them on a branch and changes nothing in the workspace but <see cref="PreparedMove"/>: until the merge the workspace stays in charge. The second, after the merge, sets the footprint and removes the
/// workspace's copies.
/// </summary>
public static class MoveIn
{
    const string OpenSpec = "openspec/", Glossary = "GLOSSARY.md", Agents = "agents/", Map = "groma/", MapState = Map + ".groma-state/", StoreData = ".openspec-store/";

    /// <summary>A file of the workspace that the move deals with.</summary>
    /// <param name="InRepo">Its path in the product repo; null for a doc of the skills' config that is written again there.</param>
    sealed record Copy(string Rel, string Blob, string? InRepo);

    /// <summary>The files in targets/&lt;repo&gt;/ that move, as git has them; the workspace is clean, so that is how they are.</summary>
    static List<Copy> Copies(Move move)
    {
        if (move.From.Store is null) return [];
        var store = move.From.Store + "/";
        var written = SkillsConfig.Written(move);
        var tracked = new ProductRepo(move.Workspace).Tracked(move.From.Store!);
        var map = tracked.ContainsKey(store + Map + "project.md");
        return tracked.Select(f => (Rel: f.Key, Blob: f.Value, Name: f.Key[store.Length..]))
            .Where(f => f.Name == Glossary || f.Name.StartsWith(OpenSpec, StringComparison.Ordinal) || f.Name.StartsWith(Agents, StringComparison.Ordinal)
                || (map && f.Name.StartsWith(Map, StringComparison.Ordinal) && !f.Name.StartsWith(MapState, StringComparison.Ordinal)))
            .Select(f => new Copy(f.Rel, f.Blob, !f.Name.StartsWith(Agents, StringComparison.Ordinal) ? f.Name
                : written.Contains(f.Name[Agents.Length..]) ? null : SkillsConfig.RepoDir + f.Name[Agents.Length..]))
            .OrderBy(f => f.Rel, StringComparer.Ordinal).ToList();
    }

    static Dictionary<string, string> Blobs(List<Copy> copies, List<BoardIn.Item> items) =>
        copies.Select(c => (c.Rel, c.Blob)).Concat(items.Select(i => (i.Rel, i.Blob))).ToDictionary(f => f.Rel, f => f.Blob, StringComparer.Ordinal);

    static bool HasSpecs(Func<string, bool> has) => has(OpenSpec + "config.yaml") || has(OpenSpec + "config.yml");

    /// <summary>The first run: the files on a new branch of the product repo, uncommitted, and the record of what was moved.</summary>
    public static int Prepare(Move move, Output output, TextReader input)
    {
        var (ws, repo, store, full) = (move.Workspace, move.Product.Top, move.From.Store, move.To.Footprint == "full");
        var copies = Copies(move);
        var moving = copies.Where(c => c.InRepo is not null).ToList();
        if (store is not null && !HasSpecs(f => moving.Any(c => c.InRepo == f)))
            throw new FactoryException($"footprint: {store}/ in {ws} has no openspec/ with a config.yaml committed, so there are no specs to move. Nothing changed");
        if (full) BoardIn.Check(move);
        var latest = move.Product.Latest();
        // At specs the specs, glossary and map are in the repo.
        if (store is null && !HasSpecs(latest.Files.Contains))
            throw new FactoryException($"footprint: {latest.Name} of {move.Id} has no openspec/ with a config.yaml; if a pull request adds the factory files, merge it first. Nothing changed");
        var map = store is null ? latest.Files.Contains(Map + "project.md") : moving.Any(c => c.InRepo == Map + "project.md");
        var groma = map ? Machine.Tool(Toolkit.Locate(), "groma") ?? throw new FactoryException("footprint: groma is not installed; run: factory install. Nothing changed") : null;
        var link = Path.Combine(repo, GromaMap.Link);
        if (map && Path.Exists(link) && new FileInfo(link).LinkTarget is null)
            throw new FactoryException($"footprint: {link} is not the link to the map, and groma refuses a repo that has both it and groma/; move it away first. Nothing changed");

        List<FootprintFile> Docs() => store is null || moving.Any(c => c.InRepo == Glossary) ? move.To.AgentDocs() : [move.To.Glossary(), .. move.To.AgentDocs()];
        var inRepo = moving.Select(c => c.InRepo!).Concat(Docs().Select(d => d.Rel)).Concat(full ? [BoardIn.Config] : []).ToList();
        PlacesAreFree(move, latest, inRepo, map);
        // Last, as it may ask the person.
        if (!(store is null ? SkillsConfig.MayDrop(move, latest, output, input) : SkillsConfig.MayDrop(move, output, input))) throw new FactoryException("footprint: stopped; nothing changed");

        output.Say($"Preparing the move of {move.Id} from footprint {move.From.Footprint} to {move.To.Footprint}, from {latest.Name} ({latest.Sha[..7]})");
        var before = Machine.RunSplit("git", repo, "rev-parse", "--abbrev-ref", "HEAD").Stdout.Trim();
        var branch = move.Product.Branch(latest, $"factory-footprint-{move.To.Footprint}");
        output.Ok($"product repo: on new branch {branch}");
        try
        {
            foreach (var c in moving) CopyFile(Path.Combine(ws, c.Rel), Path.Combine(repo, c.InRepo!));
            var board = full ? BoardIn.Run(move, latest, moving.Select(c => c.InRepo!).ToList(), output) : null;
            if (board is not null) inRepo.AddRange(board.Files.Values);
            // After the board: the tracker doc has its task prefix.
            foreach (var d in Docs())
            {
                Directory.CreateDirectory(Path.GetDirectoryName(d.FullPath)!);
                File.WriteAllText(d.FullPath, d.Text, new UTF8Encoding(false));
            }
            if (store is not null) output.Ok($"product repo: {OpenSpec} ({moving.Count(c => c.InRepo!.StartsWith(OpenSpec, StringComparison.Ordinal))} files), {Glossary}");
            output.Ok($"product repo: {SkillsConfig.RepoDir} written for footprint {move.To.Footprint}");
            foreach (var c in moving.Where(c => c.InRepo!.StartsWith(SkillsConfig.RepoDir, StringComparison.Ordinal))) output.Ok($"product repo: {c.InRepo}, unchanged");
            if (map && store is not null)
            {
                output.Ok($"product repo: {Map} ({moving.Count(c => c.InRepo!.StartsWith(Map, StringComparison.Ordinal))} files)");
                GromaMap.AddBlock(groma!, repo);
                output.Ok("product repo: groma's block in the agent instructions (groma init)");
            }
            if (map && full) GromaMap.AddWorkSource(groma!, repo, output);
            if (full) BoardIn.CheckNew(move, output);
            new PreparedMove(move.Id, move.From.Footprint, move.To.Footprint, branch, latest.Sha, Blobs(copies, full ? BoardIn.Copies(move, null) : []), inRepo,
                board?.Numbers ?? new Dictionary<string, string>()).Save(ws);
        }
        catch (Exception e) when (e is FactoryException or IOException or UnauthorizedAccessException)
        {
            throw new FactoryException($"footprint: the move stopped half way: {e.Message}\n"
                + $"No commit was made, and {move.Id} is still at footprint {move.From.Footprint}. {repo} was on {before} and is now on {branch}, with what the move left there: see git status.");
        }

        var hidden = move.Product.Ignored(inRepo).Intersect(inRepo).Order(StringComparer.Ordinal).ToList();
        if (hidden.Count > 0) output.Warn($"product repo: git ignores these files, so git add leaves them out unless you add them with -f:{List(hidden)}");
        if (!map && !move.From.Repo.NoMap) output.Warn($"map: {(store is null ? latest.Name : store + "/")} has none{(store is null ? "" : " to move")}; to set one up once the move is finished, run: factory map {move.Id}");
        output.Say("");
        output.Say($"{move.Id} stays at footprint {move.From.Footprint} until the files are on {latest.Branch}: keep working {(store is null ? "" : $"in {store}/")}{(store is not null && full ? " and " : "")}{(full ? "on " + BoardCopy.WorkspaceBoard : "")}. Nothing is committed; what is left for you:");
        output.Say($"  1. Commit the record of the move in the workspace:  git -C {ws} add {PreparedMove.RelOf(move.Id)} && git -C {ws} commit -m 'Prepare the move of {move.Id} to footprint {move.To.Footprint}'");
        output.Say($"  2. Review branch {branch} in {repo} and commit it:  git -C {repo} add -A && git -C {repo} commit -m 'Add the factory files'");
        output.Say(latest.Remote is { } remote
            ? $"  3. Push it (git -C {repo} push -u {remote} {branch}), open a pull request to {latest.Branch} and have it merged."
            : $"  3. Merge it into {latest.Branch}.");
        output.Say($"  4. Finish the move:  {Command(ws, move.Id, move.To.Footprint)}");
        output.Say($"To give it up instead:  {Command(ws, move.Id, move.From.Footprint)}");
        return 0;
    }

    static string Command(string ws, string id, string footprint) => $"factory footprint --workspace {ws} {id} {footprint}";

    static string List(IReadOnlyCollection<string> files) =>
        string.Concat(files.Take(10).Select(f => "\n  " + f)) + (files.Count > 10 ? $"\n  and {files.Count - 10} more" : "");

    static void CopyFile(string source, string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        if (new FileInfo(source).LinkTarget is { } link) File.CreateSymbolicLink(target, link);
        else File.Copy(source, target);
    }

    /// <summary>Refuses when the default branch, or a file git ignores, has something where the move writes. Case is ignored, as some file systems do.</summary>
    static void PlacesAreFree(Move move, ProductRepo.Commit latest, List<string> inRepo, bool map)
    {
        var (specs, full) = (move.From.Store is not null, move.To.Footprint == "full");
        // From specs, the skills' config is there and is written again.
        if (!specs) inRepo = inRepo.Except(latest.Files).ToList();
        var wanted = inRepo.ToHashSet(StringComparer.OrdinalIgnoreCase);
        // The folders too: a file may have the name of one.
        foreach (var f in inRepo)
            for (var at = f.LastIndexOf('/'); at > 0; at = f.LastIndexOf('/', at - 1)) wanted.Add(f[..at]);
        var taken = latest.Files.Where(f => wanted.Contains(f) || (specs && f.StartsWith(OpenSpec, StringComparison.OrdinalIgnoreCase))
            || (full && f.StartsWith(BoardOut.Folder, StringComparison.OrdinalIgnoreCase)) || (specs && map && f.StartsWith(Map, StringComparison.OrdinalIgnoreCase))).Order(StringComparer.Ordinal).ToList();
        if (taken.Count > 0)
            throw new FactoryException($"footprint: {latest.Name} of {move.Id} has files where the move puts the workspace's; "
                + $"bring what you need from them into {move.From.Store ?? BoardCopy.WorkspaceBoard}{(specs ? "/" : "")} and take them out of the repo first. Nothing changed{List(taken)}");
        var ignored = move.Product.Ignored(inRepo).Where(f => wanted.Contains(f) || (full && f.StartsWith(BoardOut.Folder, StringComparison.OrdinalIgnoreCase))).Order(StringComparer.Ordinal).ToList();
        if (ignored.Count > 0)
            throw new FactoryException($"footprint: {move.Product.Top} has files git ignores where the move puts the workspace's; move them away first. Nothing changed{List(ignored)}");
    }

    /// <summary>The run after the merge: sets the footprint and removes the workspace's copies.</summary>
    /// <param name="yes">--yes: what changed in the workspace since the first run is carried over to the repo.</param>
    public static int Finish(Move move, PreparedMove prepared, bool yes, Output output, TextReader input)
    {
        var (ws, repo, store, full) = (move.Workspace, move.Product.Top, move.From.Store, move.To.Footprint == "full");
        if (full) BoardIn.Check(move);
        var latest = move.Product.Latest();
        var copies = Copies(move);
        var items = full ? BoardIn.Copies(move, prepared) : [];
        Merged(move, prepared, latest, copies, items);

        var changes = prepared.Changes(ws, Blobs(copies, items));
        if (changes.Count > 0)
        {
            output.Say($"Changed in the workspace after the move was prepared, so {latest.Name} may not have it:");
            foreach (var diff in changes) output.Writer.Write("\n" + diff);
            output.Say("");
            if (!yes && !CarriedOver(latest, output, input)) throw new FactoryException("footprint: stopped; nothing changed");
        }

        output.Say($"Finishing the move of {move.Id} from footprint {move.From.Footprint} to {move.To.Footprint}, now on {latest.Name} ({latest.Sha[..7]})");
        bool indexed;
        try
        {
            if (full) BoardIn.Archive(move, prepared, items, output);
            FromWorkspace(move, copies, output);
            RemoveLink(move, output);
            // After the workspace's copies of the specs are gone.
            if (full) BoardIn.UpdateNumbers(move, prepared, output);
            prepared.Forget(ws);
            if (!HasSpecs(f => File.Exists(Path.Combine(repo, f))) || (full && !File.Exists(Path.Combine(repo, BoardIn.Config))))
                output.Warn($"product repo: what is checked out in {repo} does not have the files yet; switch to {latest.Branch} and pull");
            indexed = IndexCommand.Run(["--workspace", ws], ws, output) == 0;
        }
        catch (Exception e) when (e is FactoryException or IOException or UnauthorizedAccessException)
        {
            throw new FactoryException($"footprint: the move stopped half way: {e.Message}\n"
                + $"No commit was made. See what it left with git status in {ws}.");
        }

        if (store is not null) Mentions(ws, store, output);
        if (!move.To.Repo.NoMap && !latest.Files.Contains(Map + "project.md")) output.Warn($"map: {latest.Name} has none; to set one up, run: factory map {move.Id}");
        if (!indexed) output.Warn("factory index found problems (above); fix them, then run factory index");
        output.Say("");
        output.Say($"{move.Id} is at footprint {move.To.Footprint} now. Review the workspace and commit it:  git -C {ws} add -A && git -C {ws} commit -m 'Move {move.Id} to footprint {move.To.Footprint}'");
        output.Say($"Branch {prepared.Branch} in {repo} is no longer needed.");
        return indexed ? 0 : 1;
    }

    /// <summary>
    /// Refuses unless the default branch has the files. One that came with the merge and was moved or deleted since
    /// (a change that was archived) counts, and so does one deleted from the workspace meanwhile, which <see cref="Finish"/> shows.
    /// </summary>
    static void Merged(Move move, PreparedMove prepared, ProductRepo.Commit latest, List<Copy> copies, List<BoardIn.Item> items)
    {
        var store = move.From.Store + "/";
        var there = copies.Where(c => c.InRepo is not null).Select(c => c.InRepo!).ToHashSet(StringComparer.Ordinal);
        var gone = prepared.Copies.Keys.Except(copies.Select(c => c.Rel)).Where(rel => move.From.Store is not null && rel.StartsWith(store, StringComparison.Ordinal)).Select(rel => rel[store.Length..])
            .Select(n => n.StartsWith(Agents, StringComparison.Ordinal) ? SkillsConfig.RepoDir + n[Agents.Length..] : n).Where(n => !there.Contains(n));
        // .gitkeep holds an empty folder, which a reviewer may drop.
        var missing = prepared.InRepo.Except(latest.Files).Except(gone).Where(f => Path.GetFileName(f) != ".gitkeep").ToList();
        // A merge that was reverted added them too, but left neither of these.
        var merged = HasSpecs(latest.Files.Contains) && (move.To.Footprint != "full" || latest.Files.Contains(BoardIn.Config));
        var added = missing.Count > 0 && merged ? move.Product.Added(prepared.Commit, latest) : [];
        missing = BoardIn.NotThere(missing.Except(added), latest.Files.Concat(added), prepared, items);
        if (missing.Count == 0 && merged) return;
        throw new FactoryException($"footprint: the files are not on {latest.Name} yet, so {move.Id} stays at footprint {move.From.Footprint}. "
            + $"Merge branch {prepared.Branch}, then run this again; to give the move up, run: {Command(move.Workspace, move.Id, move.From.Footprint)}. Nothing changed. Missing:{List(missing)}");
    }

    static bool CarriedOver(ProductRepo.Commit latest, Output output, TextReader input)
    {
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            throw new FactoryException($"footprint: the workspace's copies changed after the move was prepared (above), and finishing removes them. "
                + $"Bring the changes to {latest.Name}, then run this again with --yes. Nothing changed");
        output.Writer.Write($"Finishing removes the workspace's copies. Is all of this carried over to {latest.Name}? [y/N] ");
        var answer = input.ReadLine()?.Trim().ToLowerInvariant();
        output.Say("");
        return answer is "y" or "yes";
    }

    /// <summary>Has the repo doc, factory.yml and this machine say the new footprint, then deletes the copies.</summary>
    static void FromWorkspace(Move move, List<Copy> copies, Output output)
    {
        var ws = move.Workspace;
        var path = Path.Combine(ws, move.To.RepoDocRel);
        var (doc, saysWhere) = RepoDocEdit.Apply(File.ReadAllText(path), move.From, move.To);
        File.WriteAllText(path, doc, new UTF8Encoding(false));
        output.Ok($"{move.To.RepoDocRel}: footprint {move.To.Footprint}");
        if (!saysWhere) output.Warn($"{move.To.RepoDocRel}: check its How to get context; at {move.To.Footprint} it says: {move.To.Whereabouts}");

        if (move.From.Store is not { } store) return;
        var dir = Path.Combine(ws, store);
        if (DoctorCommand.Registered(move.OpenSpec, ws).TryGetValue(move.Id, out var root) && Paths.Real(root) == Paths.Real(dir))
        {
            var (code, text) = Machine.Run(move.OpenSpec, ws, "store", "unregister", move.Id);
            if (code != 0) throw new FactoryException($"openspec store unregister failed\n{text}");
        }
        RegisterCommand.RemoveStore(Path.Combine(ws, Cli.Workspace.ConfigFile), move.Id);
        output.Ok($"store {move.Id} no longer registered on this machine or listed in factory.yml");

        // The tools' own data first, so that the folders are empty after the files.
        string[] data = copies.Any(c => c.InRepo == Map + "project.md") ? [StoreData, MapState] : [StoreData];
        foreach (var d in data.Select(d => Path.Combine(dir, d)).Where(Directory.Exists)) Directory.Delete(d, recursive: true);
        new ProductRepo(ws).Remove(copies.Select(c => c.Rel));
        Prune(dir);
        Rendered.Forget(ws, store + "/");
        if (Directory.Exists(dir)) output.Warn($"{store}/ still holds files that are not part of a move, or that git ignores; they were left there");
        else output.Ok($"{store}/ removed");
    }

    /// <summary>Deletes the empty folders in and including <paramref name="dir"/>, which git does not know.</summary>
    static void Prune(string dir)
    {
        if (!Directory.Exists(dir)) return;
        foreach (var d in Directory.GetDirectories(dir))
            if (new DirectoryInfo(d).LinkTarget is null) Prune(d);
        if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
    }

    /// <summary>Takes away the checkout's link to the map that was in the workspace: groma refuses a repo with both it and groma/.</summary>
    static void RemoveLink(Move move, Output output)
    {
        var link = Path.Combine(move.Product.Top, GromaMap.Link);
        if (new FileInfo(link).LinkTarget is not { } target || Path.GetFullPath(target, move.Product.Top) != Path.GetFullPath(move.From.MapDir)) return;
        File.Delete(link);
        RegisterCommand.RemoveExclude(move.Product.Top, GromaMap.Link);
        output.Ok($"product repo: link {GromaMap.Link} removed, and its line in .git/info/exclude");
    }

    /// <summary>Names the workspace's files that still point into the folder that is gone.</summary>
    static void Mentions(string ws, string store, Output output)
    {
        var (code, stdout, _) = Machine.RunSplit("git", ws, "grep", "-I", "-l", "-F", "-e", store + "/", "--", ".", $":(exclude){store}");
        var files = code == 0 ? stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries) : [];
        if (files.Length > 0) output.Warn($"these files of the workspace still name {store}/, whose files are in the repo now:{List(files)}");
    }

    /// <summary>Gives up a prepared move: forgets it and names the branch.</summary>
    public static int Drop(string ws, Repos.RepoDoc doc, PreparedMove prepared, Output output)
    {
        prepared.Forget(ws);
        output.Ok($"the move of {doc.Id} to footprint {prepared.To} is dropped; it stays at {doc.Footprint} ({PreparedMove.RelOf(doc.Id)} deleted; commit that if it was committed)");
        var where = Repos.Checkout(ws, doc) is { } repo ? " in " + repo : "";
        output.Say($"Branch {prepared.Branch}{where} is no longer needed: close its pull request and delete it, with any edits you had not committed there. If it was merged, revert it.");
        return 0;
    }
}
