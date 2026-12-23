using Factory.Cli.Backlog;
using Factory.Cli.Tui;
using Factory.Cli.Work;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory view [--list] [--workspace DIR]`: the work view TUI (decision-11).
/// `--list` starts with the list alone.
/// Lists the workspace's tasks, decisions, changes, specs, knowledge docs and notices
/// and shows the selected item's links from the same join as `factory links`.
/// Tasks' states in other worktrees and branches show as badges (decision-12).
/// Updates run through the owning tool's command, never by editing its files.
/// </summary>
public static class ViewCommand
{
    public static int Run(string[] args, string cwd)
    {
        string? workspace = null;
        var listOnly = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--workspace":
                    workspace = i + 1 < args.Length ? args[++i] : throw new FactoryException("view: --workspace needs a value");
                    break;
                case "--list":
                    listOnly = true;
                    break;
                default:
                    throw new FactoryException($"view: unknown argument {args[i]}");
            }
        }

        // Terminal.Gui hangs on the alternate screen without a sized terminal (research §6).
        if (Console.IsInputRedirected || Console.IsOutputRedirected || !HasSize())
            throw new FactoryException("view: needs an interactive terminal; scripts and agents use factory links --json");

        var found = Workspace.Locate("view", workspace, cwd);
        var root = found.Root;
        WorkGraph Load() => WorkLoader.Load(root, "view", statuses: true, elsewhere: true);
        var model = new ViewModel(Load(), item => ItemContent.Load(root, item));
        int? link = null;
        var popup = false;
        while (true)
        {
            var app = new ViewApp(model, Load, call => Exec(root, call),
                // Outside any repo the title is the whole path: nothing else says which workspace this is.
                found.Message is null ? Path.GetFileName(root) : root,
                [.. BoardWatch.Folders(root), .. Elsewhere.WatchFolders(root)],
                (selected, l) => GromaHandOff.For(selected, l, LinkCheck.Find("groma") is not null, repo => GromaHandOff.MapFolder(root, repo)))
            { ResumeLink = link, ListOnly = listOnly, ResumePopup = popup };
            if (app.Run() is not { } handOff) return 0;
            // groma's map has the terminal until it quits; then the view comes back on the same item, read afresh.
            Machine.RunAttached(LinkCheck.Find("groma")!, handOff.Cwd, "view");
            (link, listOnly, popup) = (handOff.Link, handOff.ListOnly, handOff.Popup);
            model.Reload(Load());
        }
    }

    /// <summary>Runs an owning tool's command in the store it belongs to.</summary>
    static (int Code, string Stdout, string Stderr) Exec(string root, ToolCall call)
    {
        // The factory's own commands run from this binary: the one on PATH may be another release, without them.
        if ((call.Tool == "factory" ? Environment.ProcessPath : LinkCheck.Find(call.Tool)) is not { } tool)
            return (127, "", LinkCheck.Missing(call.Tool));
        try { return Machine.RunSplit(tool, WorkLoader.StoreOf(root, call.Repo), [.. call.Args]); }
        catch (FactoryException e) { return (126, "", e.Message); }
    }

    static bool HasSize()
    {
        try { return Console.WindowWidth > 0 && Console.WindowHeight > 0; }
        catch (IOException) { return false; }
    }
}
