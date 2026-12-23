namespace Factory.Cli.Footprints;

/// <summary>
/// A repo doc changed to another footprint: its keys, its default description and the sentence that says where
/// the repo's files are. The rest is its owner's and stays as written.
/// </summary>
public static class RepoDocEdit
{
    /// <summary>The text with <paramref name="note"/> as a paragraph below the one that holds <paramref name="where"/>, or at the end when its owner rewrote that.</summary>
    public static string AddNote(string text, string where, string note)
    {
        var nl = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var at = text.IndexOf(where, StringComparison.Ordinal);
        var end = at < 0 ? -1 : text.IndexOf(nl, at, StringComparison.Ordinal);
        return end < 0 ? text.TrimEnd() + nl + nl + note + nl : text[..end] + nl + nl + note + text[end..];
    }

    /// <param name="to">The new layout, whose repo says whether it is to have a map.</param>
    /// <returns>The new text, and whether it has the new layout's sentence (its owner may have rewritten the old one).</returns>
    public static (string Text, bool SaysWhere) Apply(string text, FootprintLayout from, FootprintLayout to)
    {
        var lines = text.Split('\n').ToList();
        var end = lines.FindIndex(1, l => l.TrimEnd() == "---");
        if (end < 0) throw new FactoryException($"footprint: {to.RepoDocRel} has no frontmatter");

        Set("footprint", to.Footprint);
        Set("store", to.Store is null ? null : to.Repo.Id);
        Set("map", to.Repo.NoMap ? "none" : null);
        if (from.Repo.Description == from.DefaultDescription) Set("description", to.DefaultDescription);

        var body = string.Join('\n', lines);
        if (!body.Contains(to.Whereabouts, StringComparison.Ordinal)) body = body.Replace(from.Whereabouts, to.Whereabouts, StringComparison.Ordinal);
        return (body, body.Contains(to.Whereabouts, StringComparison.Ordinal));

        // Sets a key, below footprint: when it is new; null takes it out. A line that says the same already is kept, comment and all.
        void Set(string key, string? value)
        {
            var at = lines.FindIndex(1, end - 1, l => l.StartsWith(key + ":", StringComparison.Ordinal));
            if (at >= 0 && value is not null && FlatYaml.GetScalar(lines[at], key) == value) return;
            var cr = lines[0].EndsWith('\r') ? "\r" : "";
            if (at < 0 && value is not null)
            {
                lines.Insert(1 + lines.FindIndex(1, end - 1, l => l.StartsWith("footprint:", StringComparison.Ordinal)), $"{key}: {value}{cr}");
                end++;
            }
            else if (at >= 0 && value is not null) lines[at] = $"{key}: {value}{cr}";
            else if (at >= 0)
            {
                lines.RemoveAt(at);
                end--;
            }
        }
    }
}
