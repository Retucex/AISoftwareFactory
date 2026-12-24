using Factory.Cli.Okf;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory index [--check | --review [--json]] [--workspace DIR]`: check every OKF doc under
/// knowledge/ and architecture/, and rebuild knowledge/index.md when all pass.
/// Then check that the board's change-name labels and the OpenSpec changes
/// agree (<see cref="Backlog.LinkCheck"/>), and that decisions and changes
/// name each other (<see cref="Backlog.DecisionLinks"/>): warnings, failures with --check.
/// A retrospective's follow-up or a notice's until that names nothing always fails it
/// (<see cref="Retrospective"/>, <see cref="Notices"/>); other notice warnings never do.
/// Research status warnings (<see cref="ResearchStatus"/>), map warnings
/// (<see cref="MapHealth"/>), specs naming code the map does not hold
/// (<see cref="Backlog.SpecCode"/>), and open tasks with no acceptance criteria or that name
/// neither a repo nor global never fail it.
/// --review then lists candidates for a person or agent to check
/// (<see cref="Backlog.LinkReview"/>); they never change the exit code.
/// </summary>
public static class IndexCommand
{
    const string IndexPath = "knowledge/index.md";

    public static int Run(string[] args, string cwd, Output output)
    {
        var check = false;
        var review = false;
        var json = false;
        string? workspace = null;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--check": check = true; break;
                case "--review": review = true; break;
                case "--json": json = true; break;
                case "--workspace": workspace = i + 1 < args.Length ? args[++i] : ""; break;
                default: throw new FactoryException($"index: unknown option {args[i]}");
            }
        }
        if (json && !review) throw new FactoryException("index: --json needs --review");
        if (check && review) throw new FactoryException("index: --check lists no candidates; use --review or --check, not both");
        var (found, here) = Locate(workspace, cwd);
        var root = found.Root;
        var report = output;
        // With --json, stdout carries only the candidates; the usual lines go to stderr.
        if (json) output = new Output(Console.Error);
        if (found.Message is { } message) output.Say(message);
        // The slow part is the tools' answers: the links' and specs' are read while the rest is checked.
        var reads = new ToolReads();
        var links = Task.Run(() => Backlog.DecisionLinks.Load(root, reads));
        var code = Docs(root, check, output);
        try { ResearchStatus.Run(root, output); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException("index: reading research notes or backlog/ failed");
        }
        MapHealth.Run(root, output);
        GainedOrigins(root, output);
        int broken;
        try { broken = Notices.Run(root, output); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException("index: reading notices, backlog/ or openspec/ failed");
        }
        var drift = Backlog.LinkCheck.Run(root, output, check, reads);
        Backlog.TaskDocs.RunAll(root, output);
        drift += Backlog.RepoBoards.Run(root, here, output, check, reads);
        if (links.GetAwaiter().GetResult() is { } data)
        {
            drift += Backlog.DecisionLinks.Run(root, data, output, check);
            Backlog.SpecCode.Run(root, data.Graph, output, reads);
            broken += Retrospective.Run(root, q => Backlog.DecisionLinks.Exists(root, data.Graph, q), output);
            if (review) Backlog.LinkReview.Report(Backlog.LinkReview.Candidates(root, data, reads), report, json);
        }
        else if (review && json) Backlog.LinkReview.Report([], report, json);
        return broken > 0 || (check && drift > 0) ? 1 : code;
    }

    /// <summary>
    /// The workspace to check, and the registered repo's checkout index was run from, if any: with no
    /// factory.yml here or above, the workspace is the one that registered the repo here, and outside any
    /// repo the one the folder resolves to.
    /// </summary>
    static (Workspace.Found Workspace, string? Checkout) Locate(string? given, string cwd)
    {
        if (string.IsNullOrEmpty(given) && Toolkit.FindUp(cwd, Workspace.ConfigFile) is null
            && Repos.Here(cwd) is { } here && Repos.Find(here) is { } reg) return (new(reg.Workspace, Workspace.Via.Here), here.Top);
        return (Workspace.Locate("index", given, cwd), null);
    }

    /// <summary>Warns about each repo registered with no URL whose recorded checkout now has an origin: nothing finds it by its checkout any more.</summary>
    static void GainedOrigins(string root, Output output)
    {
        foreach (var doc in Repos.Registered(root).Where(d => d.Url.Length == 0))
            if (Repos.Checkout(root, doc) is { } top && Repos.OriginUrl(top) is { } url)
                output.Warn($"knowledge/repos/{doc.Id}.md: the repo now has an origin, so sessions and commands find it only by that; set resource: {url}");
    }

    /// <summary>Checks the docs and rebuilds knowledge/index.md, with none of the board and link checks.</summary>
    public static int RebuildPage(string root, Output output) => Docs(root, check: false, output);

    static int Docs(string root, bool check, Output output)
    {

        var errors = new List<(string Path, string Message)>();
        var entries = new List<IndexEntry>();
        try
        {
            foreach (var path in FindDocs(root))
            {
                var result = DocCheck.Check(path, Output.Utf8.GetString(File.ReadAllBytes(Path.Combine(root, path))));
                errors.AddRange(result.Errors.Select(e => (path, e)));
                if (result.Entry is not null) entries.Add(result.Entry);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException("index: reading docs failed");
        }

        if (errors.Count > 0)
        {
            foreach (var (path, message) in errors
                .OrderBy(e => e.Path, Utf8Order.Instance).ThenBy(e => e.Message, Utf8Order.Instance))
                output.Bad($"{path}: {message}");
            output.Say($"{errors.Count} problem(s); {IndexPath} not changed");
            return 1;
        }

        var page = Output.Utf8.GetBytes(IndexRender.Render(
            entries.OrderBy(e => e.Order).ThenBy(e => e.Path, Utf8Order.Instance)) + "\n");
        var file = Path.Combine(root, IndexPath);
        var old = File.Exists(file) ? File.ReadAllBytes(file) : [];
        if (TrimNewlines(page).SequenceEqual(TrimNewlines(old)))
        {
            output.Ok($"{entries.Count} doc(s) valid; {IndexPath} is up to date");
            return 0;
        }
        if (check)
        {
            output.Bad($"{IndexPath} is out of date; run: factory index");
            return 1;
        }
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllBytes(file, page);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException($"index: cannot write {IndexPath}");
        }
        output.Ok($"{entries.Count} doc(s) valid; {IndexPath} rebuilt");
        return 0;
    }

    /// <summary>Workspace-relative paths of the .md files under knowledge/ and architecture/, except the index.</summary>
    static IEnumerable<string> FindDocs(string root)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint, // keep dot-files; skip links, as find -type f does
            MatchType = MatchType.Simple,
            MatchCasing = MatchCasing.CaseSensitive,
            IgnoreInaccessible = false,
        };
        foreach (var dir in new[] { "knowledge", "architecture" })
        {
            var full = Path.Combine(root, dir);
            if (!Directory.Exists(full)) continue;
            foreach (var f in Directory.EnumerateFiles(full, "*.md", options))
            {
                var rel = Path.GetRelativePath(root, f).Replace('\\', '/');
                if (rel != IndexPath) yield return rel;
            }
        }
    }

    // The shell compared $(...) captures, which drop trailing newlines.
    static ReadOnlySpan<byte> TrimNewlines(ReadOnlySpan<byte> b) => b.TrimEnd((byte)'\n');
}
