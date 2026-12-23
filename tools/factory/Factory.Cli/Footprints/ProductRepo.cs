using System.Text.RegularExpressions;

namespace Factory.Cli.Footprints;

/// <summary>
/// The git side of a move in the product repo's checkout: its latest default branch, and a new branch from it
/// whose edits stay uncommitted. It never commits, pushes or moves an existing branch.
/// </summary>
public sealed partial class ProductRepo(string top)
{
    public string Top => top;

    /// <summary>The commit a move starts from. <paramref name="Name"/> is `origin/main`, or `main` in a repo with no remote.</summary>
    /// <param name="Files">Every path it tracks, with forward slashes.</param>
    public sealed record Commit(string Sha, string Name, string Branch, string? Remote, IReadOnlySet<string> Files);

    /// <summary>`git status` of <paramref name="dir"/> and below, without <paramref name="except"/>, untracked files included whatever the person's settings; takes no lock.</summary>
    public static (int Code, string Stdout, string Stderr) Status(string dir, params string[] except) =>
        Machine.RunSplit("git", dir, ["--no-optional-locks", "status", "--porcelain", "--untracked-files=normal", "--", ".", .. except.Select(e => ":(exclude)" + e)]);

    /// <summary>Fetches the remote's default branch, or takes the local one when there is no remote. Changes no branch and no file.</summary>
    public Commit Latest()
    {
        var (name, branch, remote) = DefaultBranch();
        var sha = Git($"{name} has no commit", "rev-parse", "--verify", "--quiet", (remote is null ? "refs/heads/" : "refs/remotes/") + name + "^{commit}").Trim();
        var files = Git("git ls-tree failed", "ls-tree", "-r", "-z", "--name-only", "--full-tree", sha).Split('\0', StringSplitOptions.RemoveEmptyEntries);
        return new Commit(sha, name, branch, remote, files.ToHashSet(StringComparer.Ordinal));
    }

    (string Name, string Branch, string? Remote) DefaultBranch()
    {
        var remotes = Git("git remote failed", "remote").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (remotes.Length == 0)
        {
            var heads = Git("git for-each-ref failed", "for-each-ref", "--format=%(refname:short)", "refs/heads").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var configured = Machine.RunSplit("git", top, "config", "init.defaultBranch").Stdout.Trim();
            var local = new[] { "main", "master", configured }.FirstOrDefault(heads.Contains) ?? (heads.Length == 1 ? heads[0] : null)
                ?? throw new FactoryException($"footprint: {top} has no remote and no main or master branch, so its default branch is not known. Nothing changed");
            return (local, local, null);
        }
        var remote = remotes.Contains("origin") ? "origin" : remotes.Length == 1 ? remotes[0]
            : throw new FactoryException($"footprint: {top} has several remotes and none is origin ({string.Join(", ", remotes)}). Nothing changed");

        // Asked of the remote: the local origin/HEAD keeps the name the branch had when the repo was cloned.
        const string head = "ref: refs/heads/";
        var line = Git($"cannot reach the remote {remote}", "ls-remote", "--symref", remote, "HEAD")
            .Split('\n').FirstOrDefault(l => l.StartsWith(head, StringComparison.Ordinal))
            ?? throw new FactoryException($"footprint: the remote {remote} of {top} names no default branch. Nothing changed");
        var branch = line[head.Length..].Split('\t')[0].Trim();
        // This branch alone, also where the clone is set up to fetch another.
        Git($"cannot fetch {branch} from {remote}", "fetch", "-q", "--no-tags", remote, $"+refs/heads/{branch}:refs/remotes/{remote}/{branch}");
        return ($"{remote}/{branch}", branch, remote);
    }

    /// <summary>A tracked file's text at <paramref name="commit"/>, line ends as \n.</summary>
    public string Text(Commit commit, string rel) => Git($"cannot read {rel}", "show", $"{commit.Sha}:{rel}").ReplaceLineEndings("\n");

    /// <summary>The files below <paramref name="folder"/> that git tracks in the checkout, path to blob, as staged.</summary>
    public Dictionary<string, string> Tracked(string folder) =>
        // <mode> <blob> <stage>\t<path>
        Git("git ls-files failed", "ls-files", "-s", "-z", "--", folder).Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .ToDictionary(l => l[(l.IndexOf('\t') + 1)..], l => l.Split(' ')[1], StringComparer.Ordinal);

    /// <summary>The files of the checkout that git ignores, in the top folders of <paramref name="paths"/>.</summary>
    public IReadOnlyList<string> Ignored(IEnumerable<string> paths) =>
        Git("git ls-files failed", ["ls-files", "-z", "--others", "--ignored", "--exclude-standard", "--", .. paths.Select(p => ":(icase)" + p.Split('/')[0]).Distinct()])
            .Split('\0', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The files that commits after <paramref name="since"/> added to <paramref name="commit"/>, also those gone since; none when that commit is not here.</summary>
    public IReadOnlyList<string> Added(string since, Commit commit)
    {
        var (code, names, _) = Machine.RunSplit("git", top, "log", "--format=", "--name-only", "-z", "--no-renames", "--diff-filter=A", $"{since}..{commit.Sha}");
        return code == 0 ? names.Split('\0', StringSplitOptions.RemoveEmptyEntries).Select(n => n.Trim('\n')).ToList() : [];
    }

    /// <summary>Each line of <paramref name="commit"/>'s text files that mentions one of <paramref name="ids"/>, but in <paramref name="skipped"/> files and folders.</summary>
    public List<(string File, int Line, string Text)> Mentions(Commit commit, IEnumerable<string> ids, IEnumerable<string> skipped)
    {
        var numbers = ids.ToList();
        if (numbers.Count == 0) return [];
        // git finds the lines that may, fast; the pattern decides.
        var prefixes = string.Join('|', numbers.Select(n => n[..n.LastIndexOf('-')]).Distinct(StringComparer.OrdinalIgnoreCase));
        var (code, stdout, stderr) = Machine.RunSplit("git", top, ["-c", "core.quotePath=false", "-c", "grep.fullName=true", "grep", "-n", "-I", "-i", "--no-color", "-E", $"({prefixes})-[0-9]", commit.Sha,
            "--", ".", .. skipped.Select(s => ":(exclude,literal)" + s)]);
        if (code > 1) throw new FactoryException($"git grep failed in {top}: {stderr.Trim()}");
        var mention = new Regex(MovedText.Mention(numbers), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return stdout.Split('\n').Select(l => Line().Match(l)).Where(m => m.Success && mention.IsMatch(m.Groups[3].Value))
            .Select(m => (m.Groups[1].Value, int.Parse(m.Groups[2].Value), m.Groups[3].Value)).ToList();
    }

    [GeneratedRegex(@"^[0-9a-f]+:(.*?):(\d+):(.*)$")] private static partial Regex Line();

    /// <summary>How many commits the local default branch has on <paramref name="paths"/> that <paramref name="commit"/> does not.</summary>
    public int NotPushed(Commit commit, IEnumerable<string> paths)
    {
        if (commit.Remote is null) return 0;
        var (code, count, _) = Machine.RunSplit("git", top, ["rev-list", "--count", $"{commit.Sha}..refs/heads/{commit.Branch}", "--", .. paths]);
        return code == 0 && int.TryParse(count.Trim(), out var n) ? n : 0;
    }

    /// <summary>
    /// Switches the checkout to a new branch at <paramref name="commit"/> and returns its name:
    /// <paramref name="name"/>, or that and a number when it is taken. It follows no remote branch, so a push cannot land on the default one.
    /// </summary>
    public string Branch(Commit commit, string name)
    {
        var free = name;
        for (var n = 2; Taken(free); n++) free = $"{name}-{n}";
        // An ignored file in the way stops the switch; git would replace it without a word.
        Git($"cannot start branch {free} in {top}", "switch", "-q", "--no-overwrite-ignore", "--no-track", "-c", free, commit.Sha);
        return free;

        bool Taken(string b) => new[] { "refs/heads/", $"refs/remotes/{commit.Remote ?? "origin"}/" }
            .Any(r => Machine.Run("git", top, "show-ref", "--verify", "--quiet", r + b).Code == 0);
    }

    /// <summary>Deletes tracked files from the working tree, and the folders that leaves empty.</summary>
    public void Remove(IEnumerable<string> files)
    {
        foreach (var rel in files)
        {
            File.Delete(Path.Combine(top, rel));
            for (var dir = Path.GetDirectoryName(rel); !string.IsNullOrEmpty(dir); dir = Path.GetDirectoryName(dir))
            {
                var full = Path.Combine(top, dir);
                if (!Directory.Exists(full)) continue;
                if (Directory.EnumerateFileSystemEntries(full).Any()) break;
                Directory.Delete(full);
            }
        }
    }

    /// <summary>git's standard output; a failure is reported as <paramref name="problem"/>, with git's own words.</summary>
    string Git(string problem, params string[] args)
    {
        var (code, stdout, stderr) = Machine.RunSplit("git", top, args);
        return code == 0 ? stdout : throw new FactoryException($"footprint: {problem}. Nothing changed{(stderr.Trim() is { Length: > 0 } e ? "\n" + e : "")}");
    }
}
