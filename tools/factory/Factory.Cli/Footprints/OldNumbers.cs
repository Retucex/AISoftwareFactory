namespace Factory.Cli.Footprints;

/// <summary>
/// The numbers that earlier versions of `factory footprint` gave tasks and decisions which changed boards. Now a board
/// moves whole and keeps its numbers, but archived changes keep the old ones, and
/// <see cref="Backlog.DecisionLinks"/> reads here what they mean.
/// </summary>
public static class OldNumbers
{
    /// <summary>Oldest move first: a line that starts with # opens a move, then one `&lt;repo&gt; TAB &lt;old&gt; TAB &lt;new&gt;` line per item.</summary>
    public const string Record = ".factory/renumbered";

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
}
