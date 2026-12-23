using Factory.Cli.Backlog;
using Factory.Cli.Tui;
using Factory.Cli.Work;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory view [--list] [--repo NAME] [--workspace DIR]`: the work view TUI (decision-11).
/// `--list` starts with the list alone. It opens on the items of the registered repo it runs in, else
/// on all; `--repo` names another.
/// Lists the workspace's tasks, decisions, changes, specs, knowledge docs and notices
/// and shows the selected item's links from the same join as `factory links`. What the repos at footprint specs
/// and full keep in their own checkouts is read after the first screen is drawn (<see cref="WorkReader"/>).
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
        var start = repo is null ? here?.Repo : Named(root, repo);
        var reader = new WorkReader(root, here);
        var model = new ViewModel(reader.First(), item => ItemContent.Load(root, item),
            choice: start is null ? RepoChoice.All : RepoChoice.Of(start));
        int? link = null;
        var popup = false;
        while (true)
        {
            var app = new ViewApp(model, reader.All, call => Exec(root, call), title,
                [.. BoardWatch.Folders(root), .. Elsewhere.WatchFolders(root)],
                (selected, l) => GromaHandOff.For(selected, l, LinkCheck.Find("groma") is not null, repo => MapFolder(root, repo, reader.Checkout(repo)),
                    model.RepoForMap(selected)))
            { ResumeLink = link, ListOnly = listOnly, ResumePopup = popup, Rest = reader.HasRepos ? reader.WithRepos : null };
            reader.Reading = app.Watch;
            if (app.Run() is not { } handOff) return 0;
            // groma's map has the terminal until it quits; then the view comes back on the same item, read afresh.
            Machine.RunAttached(LinkCheck.Find("groma")!, handOff.Cwd, "view");
            (link, listOnly, popup) = (handOff.Link, handOff.ListOnly, handOff.Popup);
            model.Reload(reader.First());
        }
    }

    /// <summary>The folder of a repo's groma map, in <paramref name="checkout"/> (the one its items were read from) when it is there.</summary>
    static string? MapFolder(string root, string? repo, string? checkout) =>
        checkout is not null && GromaMap.Exists(Path.Combine(checkout, "groma")) ? checkout : GromaHandOff.MapFolder(root, repo);

    /// <summary>
    /// The workspace to show, its title, and the registered repo the view runs in with the top of that checkout, null elsewhere. A factory.yml
    /// here or above comes before a registration. Outside the workspace the title is its whole path: nothing else
    /// says which one this is.
    /// </summary>
    static (string Root, string Title, (string Repo, string Top)? Here) Locate(string? given, string cwd)
    {
        if (!string.IsNullOrEmpty(given))
        {
            var root = Workspace.Resolve("view", given, cwd);
            return (root, Path.GetFileName(root), Repos.Here(cwd) is { } at && Repos.Find(at, [root]) is { } r ? (r.Id, at.Top) : null);
        }
        if (Toolkit.FindUp(cwd, Workspace.ConfigFile) is null && Repos.Here(cwd) is { } here)
        {
            if (Repos.Find(here) is not { } reg) throw new FactoryException(Repos.NotRegistered("view", here));
            Workspace.Resolve("view", reg.Workspace, cwd); // a listed folder may have lost its factory.yml
            return (reg.Workspace, reg.Workspace, (reg.Id, here.Top));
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
    internal static (int Code, string Stdout, string Stderr) Exec(string root, ToolCall call, Func<string, string?>? find = null)
    {
        // The factory's own commands run from this binary: the one on PATH may be another release, without them.
        if ((call.Tool == "factory" ? Environment.ProcessPath : (find ?? LinkCheck.Find)(call.Tool)) is not { } tool)
            return (127, "", LinkCheck.Missing(call.Tool));
        try { return Machine.RunSplit(tool, call.Checkout ?? WorkLoader.StoreOf(root, call.Repo), [.. call.Args]); }
        catch (FactoryException e) { return (126, "", e.Message); }
    }

    static bool HasSize()
    {
        try { return Console.WindowWidth > 0 && Console.WindowHeight > 0; }
        catch (IOException) { return false; }
    }
}
