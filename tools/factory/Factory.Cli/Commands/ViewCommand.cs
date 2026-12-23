using Factory.Cli.Backlog;
using Factory.Cli.Tui;
using Factory.Cli.Work;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory view [--list] [--repo NAME] [--workspace DIR]`: the work view TUI (decision-11).
/// `--list` starts with the list alone. It opens on the items of the registered repo it runs in, else
/// on all; `--repo` names another.
/// Lists the workspace's tasks, decisions, changes, specs, knowledge docs and notices
/// and shows the selected item's links from the same join as `factory links`.
/// Tasks' states in other worktrees and branches show as badges (decision-12).
/// Updates run through the owning tool's command, never by editing its files.
/// </summary>
public static class ViewCommand
{
    public static int Run(string[] args, string cwd)
    {
        string? workspace = null, repo = null;
        var listOnly = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--workspace":
                    workspace = i + 1 < args.Length ? args[++i] : throw new FactoryException("view: --workspace needs a value");
                    break;
                case "--repo":
                    repo = i + 1 < args.Length ? args[++i] : throw new FactoryException("view: --repo needs a value");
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

        var (root, title, here) = Locate(workspace, cwd);
        var start = repo is null ? here : Named(root, repo);
        WorkGraph Load() => WorkLoader.Load(root, "view", statuses: true, elsewhere: true);
        var model = new ViewModel(Load(), item => ItemContent.Load(root, item),
            choice: start is null ? RepoChoice.All : RepoChoice.Of(start));
        int? link = null;
        var popup = false;
        while (true)
        {
            var app = new ViewApp(model, Load, call => Exec(root, call), title,
                [.. BoardWatch.Folders(root), .. Elsewhere.WatchFolders(root)],
                (selected, l) => GromaHandOff.For(selected, l, LinkCheck.Find("groma") is not null, repo => GromaHandOff.MapFolder(root, repo),
                    model.RepoForMap(selected)))
            { ResumeLink = link, ListOnly = listOnly, ResumePopup = popup };
            if (app.Run() is not { } handOff) return 0;
            // groma's map has the terminal until it quits; then the view comes back on the same item, read afresh.
            Machine.RunAttached(LinkCheck.Find("groma")!, handOff.Cwd, "view");
            (link, listOnly, popup) = (handOff.Link, handOff.ListOnly, handOff.Popup);
            model.Reload(Load());
        }
    }

    /// <summary>
    /// The workspace to show, its title, and the registered repo the view runs in, null elsewhere. A factory.yml
    /// here or above comes before a registration. Outside the workspace the title is its whole path: nothing else
    /// says which one this is.
    /// </summary>
    static (string Root, string Title, string? Repo) Locate(string? given, string cwd)
    {
        if (!string.IsNullOrEmpty(given))
        {
            var root = Workspace.Resolve("view", given, cwd);
            var url = Repos.Origin(cwd) is { } o ? Repos.NormalizeUrl(o.Url) : null;
            return (root, Path.GetFileName(root), url is null ? null : Repos.Registered(root).Find(d => Repos.NormalizeUrl(d.Url) == url)?.Id);
        }
        if (Toolkit.FindUp(cwd, Workspace.ConfigFile) is null && Repos.Top(cwd) is { } top)
        {
            if (Repos.OriginUrl(top) is not { } url || Repos.Find(url) is not { } reg)
                throw new FactoryException($"view: no workspace on this machine registers {top}; add it with: factory register {top}");
            Workspace.Resolve("view", reg.Workspace, cwd); // a listed folder may have lost its factory.yml
            return (reg.Workspace, reg.Workspace, Path.GetFileNameWithoutExtension(reg.Doc));
        }
        var found = Workspace.Locate("view", null, cwd);
        return (found.Root, found.Message is null ? Path.GetFileName(found.Root) : found.Root, null);
    }

    /// <summary>The registered repo --repo names, in any case.</summary>
    static string Named(string root, string name)
    {
        var repos = Repos.Registered(root).Select(d => d.Id).ToList();
        return repos.Find(r => r.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?? throw new FactoryException($"view: no repo is registered as {name} in {root}; "
                + (repos.Count == 0 ? "it registers none" : $"its repos: {string.Join(", ", repos)}"));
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
