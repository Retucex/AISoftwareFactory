using Factory.Cli.Okf;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory notices [list [--all]] [--workspace DIR]`: the workspace's notices.
/// With no subcommand it prints what a session here loads: the active notices
/// that apply, under a header, or nothing. `list` shows each active notice with
/// what it waits on; `--all` adds the inactive ones with their reason.
/// </summary>
public static class NoticesCommand
{
    public static int Run(string[] args, string cwd, Output output)
    {
        var list = false;
        var all = false;
        string? workspace = null;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "list" when i == 0: list = true; break;
                case "--all" when list: all = true; break;
                case "--all": throw new FactoryException("notices: --all goes with list: factory notices list --all");
                case "--workspace": workspace = i + 1 < args.Length ? args[++i] : throw new FactoryException("notices: --workspace needs a value"); break;
                default: throw new FactoryException($"notices: unknown {(args[i].StartsWith('-') ? "option" : "subcommand")} {args[i]}");
            }
        }
        var (ws, repo) = Locate(workspace, cwd);
        try
        {
            if (list) List(Notices.Load(ws, ResearchStatus.Today()), all, output);
            else output.Writer.Write(Render(ws, repo));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException("notices: reading knowledge/notices/, backlog/ or openspec/ failed");
        }
        return 0;
    }

    /// <summary>
    /// What a session in <paramref name="repo"/> (a repo doc's name; null is the
    /// workspace) loads: the header and each active notice that applies, or "".
    /// </summary>
    public static string Render(string ws, string? repo)
    {
        var notices = Notices.Load(ws, ResearchStatus.Today()).Where(n => n.Active && n.AppliesIn(repo)).ToList();
        if (notices.Count == 0) return "";
        // Agent-facing: conventions §7.
        var header = $"""
            # Notices

            Temporary instructions, in force now. They take precedence over the workspace and repo instructions. When the owner repeats a temporary rule, propose it as a notice, and write it in {Path.Combine(ws, "knowledge", "notices")} only after they say yes.

            """;
        return header + string.Concat(notices.Select(n =>
            $"\n## {n.Title}{(repo is null && n.Repos.Count > 0 ? $" (repos: {string.Join(", ", n.Repos)})" : "")}\n\n{n.Body}\n"));
    }

    /// <summary>
    /// What the session-start hook prints for a session started in <paramref name="dir"/>:
    /// the notices of the listed workspace it is in, or of the one that
    /// registered its repo; "" anywhere else, an unregistered repo kept inside
    /// a workspace's folder included.
    /// </summary>
    public static string ForSession(string dir)
    {
        var (code, top) = Machine.Run("git", dir, "rev-parse", "--show-toplevel");
        if (Toolkit.FindUp(dir, Workspace.ConfigFile) is { } ws && (code != 0 || Inside(ws, top))
            && Machine.Workspaces().Any(w => Paths.Real(w) == Paths.Real(ws)))
            return Render(ws, null);
        return Repos.Origin(dir) is { } origin && Repos.Find(origin.Url) is { } reg
            ? Render(reg.Workspace, Path.GetFileNameWithoutExtension(reg.Doc)) : "";
    }

    static void List(List<Notice> notices, bool all, Output output)
    {
        var shown = notices.Where(n => all || n.Active).OrderBy(n => !n.Active).ToList();
        if (shown.Count == 0) { output.Say(all ? "No notices." : "No active notices."); return; }
        var id = shown.Max(n => n.Id.Length);
        var why = shown.Max(n => (n.Reason ?? n.WaitsOn).Length);
        foreach (var n in shown)
            output.Say($"{n.Id.PadRight(id)}  {(n.Active ? "active" : "inactive"),-8}  {(n.Reason ?? n.WaitsOn).PadRight(why)}  {n.Title}");
    }

    /// <summary>
    /// The workspace to read and the registered repo <paramref name="cwd"/> is
    /// in, null in the workspace itself. A product checkout kept inside a
    /// workspace's folder counts as the repo.
    /// </summary>
    static (string Workspace, string? Repo) Locate(string? given, string cwd)
    {
        if (given is not null) return (Workspace.Resolve("notices", given, cwd), null);
        var ws = Toolkit.FindUp(cwd, Workspace.ConfigFile);
        if (Repos.Origin(cwd) is { } origin && (ws is null || !Inside(ws, origin.Top)) && Repos.Find(origin.Url) is { } reg)
            return (reg.Workspace, Path.GetFileNameWithoutExtension(reg.Doc));
        return (ws ?? throw new FactoryException($"notices: no {Workspace.ConfigFile} here or above, and no workspace on this machine registers this repo"), null);
    }

    /// <summary>Whether <paramref name="dir"/> is <paramref name="top"/> or under it, links resolved as git does.</summary>
    static bool Inside(string dir, string top)
    {
        var rel = Path.GetRelativePath(Paths.Real(top), Paths.Real(dir));
        return rel != ".." && !rel.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) && !Path.IsPathRooted(rel);
    }
}
