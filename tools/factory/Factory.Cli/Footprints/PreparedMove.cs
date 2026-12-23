using Factory.Cli.Commands;

namespace Factory.Cli.Footprints;

/// <summary>
/// A move into the repo that waits for its merge, kept in the workspace's .factory/moves/&lt;repo&gt; so that another
/// run, on any machine, can finish it or give it up. One record per line, `&lt;kind&gt; &lt;value&gt;`; the kinds are the
/// properties here.
/// </summary>
/// <param name="Branch">The branch with the edits, in the product repo.</param>
/// <param name="Commit">The commit that branch started from.</param>
/// <param name="Copies">The workspace's copies as they were, path to git blob. Any file of the workspace can be one.</param>
/// <param name="InRepo">The files the move put in the product repo.</param>
/// <param name="Numbers">The tasks and decisions it recreated on the repo's board, old number to new one.</param>
public sealed record PreparedMove(string Id, string From, string To, string Branch, string Commit,
    IReadOnlyDictionary<string, string> Copies, IReadOnlyList<string> InRepo, IReadOnlyDictionary<string, string> Numbers)
{
    /// <summary>Its path in the workspace, with forward slashes.</summary>
    public static string RelOf(string id) => $".factory/moves/{id}";

    static string PathOf(string ws, string id) => Path.Combine(ws, RelOf(id));

    /// <summary>The move of <paramref name="id"/> that was prepared and not finished, or null.</summary>
    public static PreparedMove? Load(string ws, string id)
    {
        if (!File.Exists(PathOf(ws, id))) return null;
        var one = new Dictionary<string, string>(StringComparer.Ordinal);
        var copies = new Dictionary<string, string>(StringComparer.Ordinal);
        var inRepo = new List<string>();
        var numbers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadAllLines(PathOf(ws, id)))
        {
            if (line.StartsWith('#') || line.IndexOf(' ') is not (> 0 and var space)) continue;
            var (kind, value) = (line[..space], line[(space + 1)..]);
            if (kind == "repo") inRepo.Add(value);
            else if (kind == "copy" && value.IndexOf(' ') is > 0 and var at) copies[value[(at + 1)..]] = value[..at];
            else if (kind == "number" && value.Split(' ') is [var old, var now]) numbers[old] = now;
            else one[kind] = value;
        }
        string Get(string kind) => one.GetValueOrDefault(kind)
            ?? throw new FactoryException($"footprint: {RelOf(id)} in {ws} has no {kind} line; restore it from git, or delete it to give the move up");
        return new PreparedMove(id, Get("from"), Get("to"), Get("branch"), Get("commit"), copies, inRepo, numbers);
    }

    public void Save(string ws)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(ws, Id))!);
        string[] lines =
        [
            $"# {Id} on its way to footprint {To}: written by factory footprint, which reads it to finish the move or give it up.",
            $"from {From}", $"to {To}", $"branch {Branch}", $"commit {Commit}",
            .. Copies.OrderBy(c => c.Key, StringComparer.Ordinal).Select(c => $"copy {c.Value} {c.Key}"),
            .. InRepo.Order(StringComparer.Ordinal).Select(f => $"repo {f}"),
            .. Numbers.Select(n => $"number {n.Key} {n.Value}"),
        ];
        File.WriteAllText(PathOf(ws, Id), string.Concat(lines.Select(l => l + "\n")), Output.Utf8);
    }

    public void Forget(string ws)
    {
        File.Delete(PathOf(ws, Id));
        var dir = Path.GetDirectoryName(PathOf(ws, Id))!;
        if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
    }

    /// <summary>A diff per copy that is not as it was, new and deleted ones included. <paramref name="now"/> is path to blob.</summary>
    public List<string> Changes(string ws, IReadOnlyDictionary<string, string> now) =>
        Copies.Keys.Union(now.Keys).Order(StringComparer.Ordinal)
            .Select(rel => (Rel: rel, Before: Copies.GetValueOrDefault(rel), After: now.GetValueOrDefault(rel)))
            .Where(c => c.Before != c.After)
            .Select(c =>
            {
                var before = c.Before is null ? "" : Rendered.ReadBlob(ws, c.Before);
                var after = c.After is null ? "" : Rendered.ReadBlob(ws, c.After) ?? "";
                var diff = before is null ? "" : RefreshCommand.Diff(c.Rel, before, after);
                // An empty file, or a prepared text this clone of the workspace does not have.
                return diff.Length > 0 ? diff : $"{c.Rel}: {(c.Before is null ? "new" : c.After is null ? "deleted" : "changed")}\n";
            }).ToList();
}
