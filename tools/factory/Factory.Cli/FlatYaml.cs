namespace Factory.Cli;

/// <summary>
/// The flat YAML subset the lockfile and factory.yml use: top-level
/// `key: value` lines, comments and surrounding quotes stripped. Matches the
/// shell's yml_get until a full parser replaces both.
/// </summary>
public static class FlatYaml
{
    /// <summary>The first top-level scalar named <paramref name="key"/>, or null.</summary>
    public static string? GetScalar(string text, string key)
    {
        foreach (var raw in text.Split('\n'))
        {
            var line = StripComment(raw.TrimEnd('\r'));
            var colon = line.IndexOf(':');
            if (colon <= 0 || !IsKey(line.AsSpan(0, colon))) continue;
            if (line[..colon] != key) continue;
            return Unquote(line[(colon + 1)..].TrimStart(' ', '\t'));
        }
        return null;
    }

    static string StripComment(string line)
    {
        if (line.StartsWith('#')) return "";
        for (var i = 1; i < line.Length; i++)
            if (line[i] == '#' && line[i - 1] is ' ' or '\t')
                return line[..i].TrimEnd(' ', '\t');
        return line;
    }

    static bool IsKey(ReadOnlySpan<char> s)
    {
        if (!(char.IsAsciiLetter(s[0]) || s[0] == '_')) return false;
        foreach (var c in s[1..])
            if (!(char.IsAsciiLetterOrDigit(c) || c == '_')) return false;
        return true;
    }

    static string Unquote(string v)
    {
        if (v.Length > 0 && v[0] is '"' or '\'') v = v[1..];
        if (v.Length > 0 && v[^1] is '"' or '\'') v = v[..^1];
        return v;
    }
}
