using Factory.Cli.Tui;
using Factory.Cli.Work;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory view [--workspace DIR]`: the work view TUI (decision-11), read-only.
/// Lists the workspace's tasks, decisions, changes, specs and knowledge docs
/// and shows the selected item's links from the same join as `factory links`.
/// </summary>
public static class ViewCommand
{
    public static int Run(string[] args, string cwd)
    {
        string? workspace = null;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--workspace":
                    workspace = i + 1 < args.Length ? args[++i] : throw new FactoryException("view: --workspace needs a value");
                    break;
                default:
                    throw new FactoryException($"view: unknown argument {args[i]}");
            }
        }

        // Terminal.Gui hangs on the alternate screen without a sized terminal (research §6).
        if (Console.IsInputRedirected || Console.IsOutputRedirected || !HasSize())
            throw new FactoryException("view: needs an interactive terminal; scripts and agents use factory links --json");

        var root = Workspace.Resolve("view", workspace, cwd);
        var model = new ViewModel(WorkLoader.Load(root, "view", statuses: true), item => ItemContent.Load(root, item));
        new ViewApp(model, () => WorkLoader.Load(root, "view", statuses: true), Path.GetFileName(root)).Run();
        return 0;
    }

    static bool HasSize()
    {
        try { return Console.WindowWidth > 0 && Console.WindowHeight > 0; }
        catch (IOException) { return false; }
    }
}
