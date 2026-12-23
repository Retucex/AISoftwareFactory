namespace Factory.Cli.Commands;

/// <summary>
/// `factory register --all &lt;folder&gt; [--workspace DIR] [--yes] [--no-map]`: offers the git repos below a folder
/// that no workspace registers yet, and registers the chosen ones at none in one workspace, each as
/// `factory register &lt;repo&gt;` would. In a terminal a person ticks them in a checklist that starts empty, since
/// such a folder also holds other people's projects; without one they are only listed. --yes registers them all.
/// </summary>
static class RegisterFolder
{
    /// <summary>A repo found: its path, its path below the folder, and its origin URL or null.</summary>
    sealed record Found(string Path, string Rel, string? Url);

    public static int Run(string folder, string? workspace, bool yes, bool noMap, string cwd, Output output, TextReader input)
    {
        var root = Path.GetFullPath(folder, cwd);
        if (!Directory.Exists(root)) throw new FactoryException($"register: no such folder: {root}");
        // As git gives the checkouts it is compared with: links resolved.
        root = Paths.Real(root);
        if (File.Exists(Path.Combine(root, Workspace.ConfigFile)))
            throw new FactoryException($"register: {root} is a workspace; --all takes a folder that holds repos");
        if (Repos.Top(root) is { } top)
            throw new FactoryException($"register: {root} is in the git repository {top}, and repos inside another repo are left out; to register that one: factory register {top}");
        var ws = workspace is null ? null : Workspace.Resolve("register", workspace, cwd);

        var repos = Unregistered(root, ws, output);
        if (repos.Count == 0)
        {
            output.Say($"No unregistered git repos below {root}");
            return 0;
        }
        output.Say($"Git repos below {root} that no workspace on this machine registers:");
        if (!yes && (Console.IsInputRedirected || Console.IsOutputRedirected))
        {
            foreach (var r in repos) output.Say($"  {Label(r)}");
            output.Say("");
            output.Say("Nothing was registered. In a terminal this command asks which ones; --yes registers them all; factory register <repo> registers one.");
            return 0;
        }

        var chosen = repos;
        if (yes)
            foreach (var r in repos) output.Say($"  {Label(r)}");
        else
        {
            chosen = Tick(repos, output, input);
            if (chosen.Count == 0)
            {
                output.Say("Nothing ticked, so nothing was registered.");
                return 0;
            }
        }
        output.Say("");
        ws ??= RegisterCommand.Choose(chosen.Count == 1 ? chosen[0].Rel : $"these {chosen.Count} repos", yes, output, input);
        return RegisterEach(chosen, ws, noMap, cwd, output, input);
    }

    /// <summary>Registers each repo by itself, so that one that fails does not stop the others.</summary>
    static int RegisterEach(List<Found> repos, string ws, bool noMap, string cwd, Output output, TextReader input)
    {
        var failed = new List<string>();
        var registered = 0;
        foreach (var r in repos)
        {
            // Read before the repo is registered: afterwards its own doc is there.
            var id = RegisterCommand.Slug(Path.GetFileName(r.Path));
            var doc = Path.Combine(ws, "knowledge", "repos", id + ".md");
            var taken = File.Exists(doc);
            output.Say("");
            try
            {
                RegisterCommand.Run(["--workspace", ws, .. noMap ? ["--no-map"] : Array.Empty<string>(), r.Path], cwd, output, input);
                registered++;
            }
            catch (Exception e) when (e is FactoryException or IOException or UnauthorizedAccessException)
            {
                var reason = e.Message.StartsWith("register: ", StringComparison.Ordinal) ? e.Message["register: ".Length..] : e.Message;
                if (taken) reason += $"; if it is another repo, give it a name of its own: factory register --workspace {ws}{(noMap ? " --no-map" : "")} --name <name> {r.Path}";
                else if (File.Exists(doc))
                {
                    // The repo doc comes last, so only the index check after it failed.
                    registered++;
                    reason = "registered, but " + reason;
                }
                failed.Add($"{r.Rel}: {reason}");
            }
        }
        output.Say("");
        output.Say($"{registered} of {repos.Count} repos registered in {ws}");
        foreach (var f in failed) output.Bad(f);
        return failed.Count == 0 ? 0 : 1;
    }

    /// <summary>
    /// The checklist: numbered, nothing ticked. A line of numbers ticks or unticks them, an empty line confirms.
    /// Plain lines rather than a full-screen view, so it works in any terminal and stays in its scrollback.
    /// </summary>
    static List<Found> Tick(List<Found> repos, Output output, TextReader input)
    {
        var ticked = new bool[repos.Count];
        var width = repos.Count.ToString().Length;
        var show = true;
        while (true)
        {
            if (show)
                for (var i = 0; i < repos.Count; i++)
                    output.Say($"  [{(ticked[i] ? 'x' : ' ')}] {(i + 1).ToString().PadLeft(width)}  {Label(repos[i])}");
            output.Writer.Write($"Tick or untick by number (1 3-5, all, none); Enter registers the {ticked.Count(t => t)} ticked: ");
            var line = input.ReadLine();
            if (line is null)
            {
                output.Say("");
                throw new FactoryException("register: no answer, so nothing was registered");
            }
            if (line.Trim().Length == 0) return repos.Where((_, i) => ticked[i]).ToList();
            show = Toggle(ticked, line);
            if (!show) output.Say($"Not understood, nothing changed: answer numbers from 1 to {repos.Count}, a range such as 1-3, all or none");
        }
    }

    /// <summary>Applies one answer to the ticks; false, with nothing changed, when any part of it is not understood.</summary>
    internal static bool Toggle(bool[] ticked, string answer)
    {
        var next = (bool[])ticked.Clone();
        foreach (var word in answer.Split([' ', ',', '\t'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (word is "all" or "none")
            {
                Array.Fill(next, word == "all");
                continue;
            }
            var ends = word.Split('-');
            if (ends.Length > 2 || !int.TryParse(ends[0], out var from) || !int.TryParse(ends[^1], out var to)
                || from < 1 || to < from || to > next.Length) return false;
            for (var n = from; n <= to; n++) next[n - 1] = !next[n - 1];
        }
        next.CopyTo(ticked, 0);
        return true;
    }

    /// <summary>A repo's line: its path below the folder and its origin, without any login the URL holds.</summary>
    static string Label(Found r) => $"{r.Rel}  ({(r.Url is null ? "no origin" : Repos.HostPath(r.Url))})";

    /// <summary>The repos below <paramref name="root"/> that no listed workspace, nor <paramref name="ws"/>, registers.</summary>
    static List<Found> Unregistered(string root, string? ws, Output output)
    {
        var urls = new HashSet<string>();
        var checkouts = new HashSet<string>();
        foreach (var w in Machine.Workspaces().Concat(ws is null ? [] : [ws]).Distinct())
            foreach (var doc in Repos.Registered(w))
                if (doc.Url.Length > 0) urls.Add(Repos.NormalizeUrl(doc.Url));
                else if (Machine.Checkout(w, doc.Id) is { } path) checkouts.Add(path);

        var found = new List<Found>();
        Walk(root, dir =>
        {
            var url = Repos.OriginUrl(dir);
            if (!checkouts.Contains(dir) && (url is null || !urls.Contains(Repos.NormalizeUrl(url))))
                found.Add(new Found(dir, Path.GetRelativePath(root, dir), url));
        }, output);
        return found;
    }

    /// <summary>
    /// Calls <paramref name="repo"/> for each git repo below <paramref name="dir"/>. It does not look inside a repo,
    /// a worktree or a workspace, nor follow links, and passes over folders it may not read.
    /// </summary>
    static void Walk(string dir, Action<string> repo, Output output)
    {
        foreach (var sub in Folders(dir))
        {
            if (File.Exists(Path.Combine(sub, Workspace.ConfigFile))) continue;
            var git = Path.Combine(sub, ".git");
            if (!Directory.Exists(git) && !File.Exists(git))
            {
                Walk(sub, repo, output);
                continue;
            }
            // In a worktree, git's folder for it is not the one it shares with the main checkout.
            var (code, stdout, stderr) = Machine.RunSplit("git", sub, "rev-parse", "--show-toplevel", "--git-dir", "--git-common-dir");
            var lines = stdout.Split('\n', StringSplitOptions.TrimEntries);
            if (code != 0 || lines.Length < 3) output.Warn($"{sub} left out: {stderr.Trim().Split('\n')[0]}");
            else if (Path.GetFullPath(lines[1], sub) == Path.GetFullPath(lines[2], sub)) repo(Path.GetFullPath(lines[0]));
        }
    }

    static List<string> Folders(string dir)
    {
        // Hidden folders are looked in too; links are not, as they may lead back up.
        var options = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        try { return Directory.EnumerateDirectories(dir, "*", options).Order(StringComparer.Ordinal).ToList(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; } // gone or closed meanwhile
    }
}
