using Factory.Cli.Backlog;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory relink [--repo NAME] [--workspace DIR] &lt;change&gt;`: after
/// `openspec archive` moved a change's folder, point the documentation links of
/// the board's tasks at its archive folder. Finds the board and the stores as
/// `factory tasks-md` does, and writes only through `backlog task edit`.
/// </summary>
public static class RelinkCommand
{
    const string Usage = "relink: usage: factory relink [--repo NAME] [--workspace DIR] <change>";

    public static int Run(string[] args, string cwd, Output output)
    {
        string? workspace = null, repo = null, change = null;
        for (var i = 0; i < args.Length; i++)
        {
            string Value() => i + 1 < args.Length ? args[++i] : throw new FactoryException($"relink: {args[i]} needs a value");
            switch (args[i])
            {
                case "--workspace": workspace = Value(); break;
                case "--repo": repo = Value(); break;
                default:
                    if (args[i].StartsWith('-') || change is not null) throw new FactoryException(Usage);
                    change = args[i];
                    break;
            }
        }
        if (change is null) throw new FactoryException(Usage);
        if (change.Length == 0 || change.IndexOfAny(['/', '\\']) >= 0 || change is "." or "..")
            throw new FactoryException($"relink: {change} is not a change name");

        var (ws, repoTop) = TasksMdCommand.Locate("relink", workspace, cwd);
        var (store, folder) = Archived(TasksMdCommand.Stores("relink", ws, repoTop, repo), change);
        var name = Path.GetDirectoryName(store) == Path.Combine(ws, "targets") ? Path.GetFileName(store) : null;

        Board board;
        try { board = Board.Load(ws, "relink"); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException("relink: reading backlog/ failed");
        }
        var stale = board.Tasks.Order(IdOrder.Instance)
            .Select(t => (t.Id, Moves: (t.Documentation ?? []).Select(d => (From: d, To: TaskDocs.Moved(d, change, folder, name)))
                // A path with no store in it is this change's only on its own slices.
                .Where(m => m.To is not null && (m.From.Contains("targets/", StringComparison.Ordinal) || t.Labels.Contains(change, StringComparer.OrdinalIgnoreCase) || name is null))
                .ToList()))
            .Where(t => t.Moves.Count > 0).ToList();
        if (stale.Count == 0)
        {
            output.Ok($"no task's documentation points at {change}'s old folder");
            return 0;
        }
        var backlog = LinkCheck.Find("backlog") ?? throw new FactoryException("relink: backlog is not on PATH (run eval \"$(factory env)\")");
        foreach (var (id, moves) in stale)
        {
            string[] edit = ["task", "edit", id, .. moves.SelectMany(m => new[] { "--remove-doc", m.From, "--add-doc", m.To! })];
            var (code, text) = Machine.Run(backlog, ws, edit);
            if (code != 0) throw new FactoryException($"relink: backlog {string.Join(' ', edit)} failed: {text}");
            output.Ok($"{id}: {moves.Count} link(s) now in openspec/changes/archive/{folder}/");
        }
        return 0;
    }

    /// <summary>The one store that archived <paramref name="change"/>, and its archive folder's name.</summary>
    static (string Store, string Folder) Archived(List<string> stores, string change)
    {
        var active = stores.FirstOrDefault(s => Directory.Exists(Path.Combine(s, "openspec", "changes", change)));
        var found = stores.Distinct().Select(s => (Store: s, Folder: TaskDocs.ArchiveFolder(s, change)))
            .Where(f => f.Folder is not null && !Directory.Exists(Path.Combine(f.Store, "openspec", "changes", change))).ToList();
        return found.Count switch
        {
            1 => (found[0].Store, found[0].Folder!),
            0 when active is not null => throw new FactoryException($"relink: change {change} is not archived yet ({active}); run openspec archive {change} first"),
            0 => throw new FactoryException($"relink: no archived change {change} in {string.Join(", ", stores.Select(s => Path.Combine(s, "openspec", "changes", "archive")))}"),
            _ => throw new FactoryException($"relink: more than one store archived change {change} ({string.Join(", ", found.Select(f => f.Store))}); pass --repo NAME"),
        };
    }
}
