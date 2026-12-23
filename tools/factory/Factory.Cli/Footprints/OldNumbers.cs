using System.Text.RegularExpressions;

namespace Factory.Cli.Footprints;

/// <summary>
/// Old numbers in files after tasks and decisions changed boards. Files that moved with them mean those items.
/// A workspace doc may mean its own TASK-2, or another repo's, so there a number is updated only when it can
/// mean nothing else; what is left is listed for a person.
/// </summary>
public static partial class OldNumbers
{
    /// <summary>
    /// The numbers each move gave, oldest move first: a line that starts with # opens a move, then one
    /// `&lt;repo&gt; TAB &lt;old&gt; TAB &lt;new&gt;` line per item. Archived
    /// changes keep the old ones, and <see cref="Backlog.DecisionLinks"/> reads what they mean here.
    /// </summary>
    public const string Record = ".factory/renumbered";

    public static void Save(string ws, string repo, string footprint, IReadOnlyDictionary<string, string> numbers)
    {
        if (numbers.Count == 0) return;
        Directory.CreateDirectory(Path.Combine(ws, ".factory"));
        File.AppendAllText(Path.Combine(ws, Record), $"# {repo} to {footprint}\n" + string.Concat(numbers.Select(n => $"{repo}\t{n.Key}\t{n.Value}\n")), Output.Utf8);
    }

    /// <summary>
    /// What number <paramref name="old"/> of <paramref name="repo"/> may be now. When it was written is not known, so
    /// there is one answer for each move it may have been written before, the first move first, and then the number itself.
    /// </summary>
    public static List<string> Now(IReadOnlyList<string[]> record, string repo, string old)
    {
        // Within a move, one item's new number may be another's old one, so each move is applied as a whole.
        var moves = new List<Dictionary<string, string>> { new(StringComparer.OrdinalIgnoreCase) };
        foreach (var line in record)
            if (line is not [var r, var from, var to]) moves.Add(new(StringComparer.OrdinalIgnoreCase));
            else if (r.Equals(repo, StringComparison.OrdinalIgnoreCase)) moves[^1][from] = to;
        moves.RemoveAll(m => m.Count == 0);
        // A decision that a move does not name was not on that board then.
        return Enumerable.Range(0, moves.Count + 1)
            .Select(first => moves.Skip(first).Aggregate((string?)old, (id, move) => id is null ? null : move.GetValueOrDefault(id)))
            .OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static List<string[]> Load(string ws) =>
        File.Exists(Path.Combine(ws, Record)) ? File.ReadAllLines(Path.Combine(ws, Record)).Select(l => l.Split('\t')).ToList() : [];

    /// <summary>Rewrites a text file; one that is no text, or a link, stays as it is, and so does a byte order mark. True when it changed.</summary>
    public static bool Rewrite(string file, Func<string, string> change)
    {
        if (!File.Exists(file) || new FileInfo(file).LinkTarget is not null) return false;
        var bytes = File.ReadAllBytes(file);
        var text = Output.Utf8.GetString(bytes);
        if (!Output.Utf8.GetBytes(text).AsSpan().SequenceEqual(bytes)) return false;
        var now = change(text);
        if (now == text) return false;
        File.WriteAllBytes(file, Output.Utf8.GetBytes(now));
        return true;
    }

    /// <summary>
    /// Updates the workspace's own docs: knowledge/, architecture/, its specs and open changes, glossary, playbook and CLAUDE.md.
    /// </summary>
    /// <param name="names">What the docs call the repo; a number after one of them (`pilot's TASK-2`) means its item.</param>
    /// <param name="others">What they call the workspace's other repos; a number after one of those does not.</param>
    /// <param name="taken">Whether another board has, or may have, an item of that number.</param>
    /// <param name="map">For a move to the repo's own board: the numbers mean nothing here without its name, so they become `pilot's TASK-2`, and links to the workspace's items go.</param>
    /// <returns>A `file:line: text` for each mention left alone that may mean the repo's item, in a doc that names the repo.</returns>
    public static List<string> InWorkspace(string ws, IReadOnlyDictionary<string, string> numbers, IReadOnlyList<string> names,
        IReadOnlyList<string> others, Func<string, bool> taken, Output output, BoardMap? map = null)
    {
        var left = new List<string>();
        var changed = 0;
        if (numbers.Count == 0) return left;
        var (ours, theirs) = (Before(names), Before(others));
        foreach (var rel in Docs(ws))
        {
            var aboutRepo = false;
            var unsure = new List<int>();
            var named = false;
            var text = new MovedText(numbers, map is null ? null : p => map.Place(p, linkable: false) is { } to && to.Where == "on " + map.NewBoard ? to : null, owner: (before, id) =>
            {
                // An archived item keeps its number, so a place that takes an ID alone can go on naming it.
                var onlyId = map is not null && TakesOnlyId(before);
                if (!onlyId && ours.IsMatch(before)) return "";
                if (theirs.IsMatch(before)) return null;
                if (!onlyId && !taken(id)) return map is null ? "" : names[0] + "'s ";
                named |= onlyId;
                unsure.Add(before.Count(c => c == '\n'));
                return null;
            });
            string[] lines = [];
            if (Rewrite(Path.Combine(ws, rel), t =>
                {
                    aboutRepo = names.Any(n => t.Contains(n, StringComparison.OrdinalIgnoreCase));
                    // What a move into the repo left of a link to one of its items; the item is on the workspace's board again.
                    if (map is null)
                        foreach (var id in numbers.Keys) t = t.Replace($"({id}, on {names[0]}'s board)", $"({names[0]}'s {id})", StringComparison.OrdinalIgnoreCase);
                    var now = text.Apply(t, rel, rel);
                    lines = now.Split('\n');
                    return now;
                })) changed++;
            if (aboutRepo || named) left.AddRange(unsure.Distinct().Order().Select(n => Mention(rel, n + 1, lines[n])));
        }
        if (changed > 0) output.Ok($"old numbers updated in {changed} of the workspace's own docs");
        return left;
    }

    public static string Mention(string file, int line, string text) => $"{file}:{line}: {(text.Trim() is { Length: > 100 } t ? t[..100] + "..." : text.Trim())}";

    /// <summary>Whether the text after <paramref name="before"/> is in the frontmatter, or a retrospective's follow-up: both are read as IDs.</summary>
    static bool TakesOnlyId(string before) =>
        (before.StartsWith("---", StringComparison.Ordinal) && !FrontmatterEnd().IsMatch(before)) || FollowUp().IsMatch(before);

    [GeneratedRegex(@"\n---[ \t]*\r?\n")] private static partial Regex FrontmatterEnd();
    [GeneratedRegex(@"(?:^|\n)[ \t]*[-*][ \t]+F\d+:[ \t]*[\[`]*\z", RegexOptions.IgnoreCase)] private static partial Regex FollowUp();

    static Regex Before(IReadOnlyList<string> names) =>
        new(names.Count == 0 ? "(?!)" : $@"(?<![\w-])(?:{string.Join('|', names.Select(Regex.Escape))})(?:['’]s|:)?[ \t\n]+[`*\[]*\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    static IEnumerable<string> Docs(string ws)
    {
        var folders = new[] { "knowledge", "architecture", "openspec" }.Select(f => Path.Combine(ws, f)).Where(Directory.Exists)
            .SelectMany(f => Directory.EnumerateFiles(f, "*.md", SearchOption.AllDirectories)).Select(f => Path.GetRelativePath(ws, f).Replace('\\', '/'))
            .Where(f => f != "knowledge/index.md" && !f.StartsWith("openspec/changes/archive/", StringComparison.Ordinal));
        return folders.Concat(new[] { "GLOSSARY.md", "playbook.md", "CLAUDE.md" }.Where(f => File.Exists(Path.Combine(ws, f)))).Order(StringComparer.Ordinal);
    }
}
