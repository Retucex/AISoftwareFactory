using Factory.Cli.Backlog;
using Factory.Cli.Commands;
using Factory.Cli.Work;

namespace Factory.Cli.Footprints;

/// <summary>A move that may go on: the repo's two layouts, its checkout, and the tool that registers stores.</summary>
/// <param name="From">The present layout, <paramref name="To"/> the new one, both of the same repo.</param>
/// <param name="NoMap">--no-map: the repo is to have no map.</param>
public sealed record Move(FootprintLayout From, FootprintLayout To, ProductRepo Product, string OpenSpec, bool NoMap)
{
    public string Id => To.Repo.Id;
    public string Workspace => To.Repo.Workspace;

    /// <summary>The toolkit whose release has the other tools the move runs.</summary>
    public required Toolkit Toolkit { get; init; }
}

/// <summary>
/// The refusals that need neither the network nor the product repo's latest files. They write nothing.
/// Each throws, saying why and what to do.
/// </summary>
public static class MoveChecks
{
    public static Move Check(string ws, Repos.RepoDoc doc, string to, bool noMap)
    {
        var toolkit = Toolkit.Locate();
        var wants = Yaml.Load(Path.Combine(ws, Workspace.ConfigFile)).Scalar("toolkit");
        if (wants != toolkit.Version)
            throw new FactoryException($"footprint: {ws} uses toolkit {wants}, this factory is {toolkit.Version}; "
                + "bump toolkit: in its factory.yml, run factory refresh and commit, or run that release's factory");
        var openspec = Machine.Tool(toolkit, "openspec") ?? throw new FactoryException("footprint: openspec is not installed; run: factory install");
        var checkout = Repos.Checkout(ws, doc)
            ?? throw new FactoryException($"footprint: this machine has no checkout of {doc.Id} recorded; clone it, then run: {Repos.HowToRecord(doc)}");

        var templates = Path.Combine(toolkit.Dir, "templates");
        var repo = RegisteredRepo.OfDoc(templates, ws, doc.Id, checkout);
        if (to == "full" && repo.Team is { } team)
            throw new FactoryException($"footprint: the team's tracker ({team.Tool}) owns the status of {doc.Id}'s work, and at full the repo's own backlog/ would; "
                + (doc.Footprint == "specs" ? "it stays at specs, which keeps the tracker" : $"move it to specs, which keeps the tracker: factory footprint {doc.Id} specs") + ". Nothing changed");
        var from = new FootprintLayout(templates, repo, doc.Footprint);
        var product = new ProductRepo(checkout);

        if (!Rendered.InGit(ws)) throw new FactoryException($"footprint: {ws} is not a git repository, so what the move changes there could not be reviewed or undone");
        // The record of a prepared move may wait for its commit: only this command reads or changes it.
        Clean("the workspace", ws, PreparedMove.RelOf(doc.Id));
        Clean(doc.Id, checkout);
        NoneInProgress(from, doc.Id);

        var layout = new FootprintLayout(templates, repo, to);
        if (layout.Store is { } store) StoreIsFree(ws, doc.Id, store, openspec);
        return new Move(from, layout, product, openspec, noMap) { Toolkit = toolkit };
    }

    /// <summary>The move's edits stay uncommitted, and Backlog.md may be set to commit its own.</summary>
    public static void NoAutoCommit(string ws)
    {
        var config = Path.Combine(ws, "backlog", "config.yml");
        if (File.Exists(config) && FlatYaml.GetScalar(File.ReadAllText(config), "auto_commit") == "true")
            throw new FactoryException($"footprint: Backlog.md commits each edit in {ws} by itself (auto_commit), so the move could not be reviewed as one; run there: backlog config set autoCommit false. Nothing changed");
    }

    static void Clean(string name, string dir, params string[] except)
    {
        var (code, stdout, stderr) = ProductRepo.Status(dir, except);
        if (code != 0) throw new FactoryException($"footprint: git status failed in {dir}: {stderr.Trim()}");
        var changed = stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (changed.Length == 0) return;
        throw new FactoryException($"footprint: {name} has uncommitted changes ({dir}); commit them, then run this again:\n"
            + string.Join('\n', changed.Take(10).Select(l => "  " + l)) + (changed.Length > 10 ? $"\n  and {changed.Length - 10} more" : ""));
    }

    /// <summary>
    /// No task of the repo is being worked on, here or as another worktree or branch holds it: on the workspace's
    /// board those with its label, and at full every task on its own board.
    /// </summary>
    public static void NoneInProgress(FootprintLayout layout, string id)
    {
        NoneInProgress(layout.Repo.Workspace, id, all: false);
        if (layout.Footprint == "full") NoneInProgress(layout.BoardDir, id, all: true);
    }

    static void NoneInProgress(string boardDir, string id, bool all)
    {
        if (!File.Exists(Path.Combine(boardDir, "backlog", "config.yml"))) return;
        var board = Board.Load(boardDir, "footprint");
        bool Ours(IReadOnlyList<string> labels) => all || labels.Contains(id, StringComparer.OrdinalIgnoreCase);
        var found = Elsewhere.Load(boardDir, board.Tasks
            .Select(t => new WorkTask(t.Id, t.Title, t.Status, t.Labels, null, t.Dependencies, [])).ToList());
        var ours = board.Tasks.Where(t => Ours(t.Labels)).Select(t => t.Id)
            .Concat(found.Only.Where(t => Ours(t.Labels)).Select(t => t.Id)).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var busy = board.Tasks.Where(t => ours.Contains(t.Id) && board.InProgress(t)).Select(t => $"  {t.Id} is {t.Status} here")
            // A state with no status is a branch or folder named after a task.
            .Concat(found.States.Where(s => ours.Contains(s.TaskId) && s.Status.Length > 0 && !Board.Is(s.Status, board.ToDo) && !Board.Is(s.Status, board.Done))
                .Select(s => $"  {s.TaskId} is {s.Status} in {s.Place.Detail}")).ToList();
        if (busy.Count > 0)
            throw new FactoryException($"footprint: {id} has work in progress; finish it, or set it back to {board.ToDo}, first (a stale branch can be deleted):\n" + string.Join('\n', busy));
    }

    /// <summary>The store the move makes is not there yet: its folder, its factory.yml entry and its name on this machine.</summary>
    static void StoreIsFree(string ws, string id, string store, string openspec)
    {
        var dir = Path.Combine(ws, store);
        if (File.Exists(dir) || (Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any()))
            throw new FactoryException($"footprint: {store} exists in {ws} and is not empty; move it away first");
        if (Yaml.Load(Path.Combine(ws, Workspace.ConfigFile)).Items("stores").Any(s => s.GetValueOrDefault("id") == id))
            throw new FactoryException($"footprint: factory.yml lists a store {id} already; remove it, or rename it, first");
        if (DoctorCommand.Registered(openspec, ws).TryGetValue(id, out var root) && Path.GetFullPath(root) != Path.GetFullPath(dir))
            throw new FactoryException($"footprint: OpenSpec has a store {id} on this machine, at {root}; if nothing uses it, run: openspec store unregister {id}");
    }
}
