namespace Factory.Cli;

/// <summary>Finding a workspace: the folder that holds factory.yml.</summary>
public static class Workspace
{
    public const string ConfigFile = "factory.yml";

    /// <summary>
    /// The workspace for a command: <paramref name="given"/> (from --workspace)
    /// when set, else the nearest folder at or above <paramref name="cwd"/>.
    /// </summary>
    public static string Resolve(string command, string? given, string cwd)
    {
        if (!string.IsNullOrEmpty(given))
        {
            var dir = Path.GetFullPath(given, cwd);
            if (!File.Exists(Path.Combine(dir, ConfigFile))) throw new FactoryException($"{command}: no {ConfigFile} in {given}");
            return dir;
        }
        return Toolkit.FindUp(cwd, ConfigFile) ?? throw new FactoryException($"{command}: no {ConfigFile} here or above");
    }

    /// <summary>How a command came to its workspace.</summary>
    public enum Via
    {
        /// <summary>--workspace, or the folder it runs in.</summary>
        Here,
        /// <summary>Outside any repo: it registers a repo checked out below the folder.</summary>
        ReposBelow,
        /// <summary>Outside any repo, with no registered repo below: the first workspace listed.</summary>
        Default,
    }

    /// <summary>A workspace's folder and how it was found.</summary>
    public sealed record Found(string Root, Via Via)
    {
        /// <summary>
        /// The line that says which workspace a command outside any repo uses, or null in the workspace itself. Each
        /// command prints it before anything else: a write can land there unasked (decision-23).
        /// </summary>
        public string? Message => Via switch
        {
            Via.ReposBelow => $"Not in a repo, so this is the workspace of the repos below this folder: {Root}.",
            Via.Default => $"Not in a repo, so this is the default workspace: {Root}.",
            _ => null,
        };
    }

    /// <summary>
    /// The workspace a folder outside any git repo and any workspace resolves to (decision-23); null inside one, and
    /// when none is listed. Reads the machine's lists and which repo docs exist, and starts no program, so a
    /// session hook can call it. <see cref="Repos.Below"/> gives the checkouts behind <see cref="Via.ReposBelow"/>.
    /// </summary>
    public static Found? Outside(string dir)
    {
        if (Toolkit.FindUp(dir, ConfigFile) is not null || Repos.InGit(dir)) return null;
        if (Repos.Below(dir).FirstOrDefault() is { } checkout) return new Found(checkout.Workspace, Via.ReposBelow);
        return Machine.Workspaces() is [var first, ..] ? new Found(first, Via.Default) : null;
    }

    /// <summary>
    /// <see cref="Resolve"/>, and outside any repo the workspace <see cref="Outside"/> gives. A command that also
    /// runs in a registered repo looks for its registration first.
    /// </summary>
    public static Found Locate(string command, string? given, string cwd)
    {
        if (!string.IsNullOrEmpty(given) || Toolkit.FindUp(cwd, ConfigFile) is not null || Repos.InGit(cwd))
        {
            try { return new Found(Resolve(command, given, cwd), Via.Here); }
            // In a repo no workspace is found for: it may be a registered one that moved.
            catch (FactoryException e) when (string.IsNullOrEmpty(given) && Repos.Here(cwd) is { } here && Repos.Find(here) is null)
            {
                throw new FactoryException(e.Message + Repos.Hint(here));
            }
        }
        var found = Outside(cwd)
            ?? throw new FactoryException($"{command}: no workspace is listed on this machine; make one with: factory init <folder>");
        Resolve(command, found.Root, cwd); // a listed folder may be gone
        return found;
    }
}
