using System.Text.RegularExpressions;

namespace Factory.Cli.Okf;

public enum FrontmatterState { Missing, Unclosed, Closed }

/// <summary>
/// A doc's frontmatter, read with the flat subset docs/conventions.md allows:
/// one-line `key: value` scalars, block lists, and nested maps only under sources.
/// </summary>
public sealed partial class Frontmatter
{
    public FrontmatterState State { get; private set; } = FrontmatterState.Missing;

    /// <summary>Keys in the order they first appear.</summary>
    public List<string> Keys { get; } = [];

    /// <summary>Each key's value; the last one wins for a duplicate key.</summary>
    public Dictionary<string, string> Values { get; } = [];

    /// <summary>Problems found while reading.</summary>
    public List<string> Errors { get; } = [];

    public string Get(string key) => Values.GetValueOrDefault(key, "");

    /// <summary>The `resource` of each `sources` entry that has one, in order.</summary>
    public List<string> SourceResources { get; } = [];

    /// <summary>Items of a block list under each key, in order.</summary>
    readonly Dictionary<string, List<string>> items = [];

    /// <summary>
    /// A list value: an inline `[a, b]`, a block list of `- a` lines, or one
    /// plain scalar as a single item. Quotes around items are removed.
    /// </summary>
    public List<string> GetList(string key)
    {
        if (items.TryGetValue(key, out var block) && block.Count > 0) return block;
        var v = Get(key).Trim();
        if (v.Length == 0) return [];
        if (v.StartsWith('[') && v.EndsWith(']')) v = v[1..^1];
        else return [Unquote(v)];
        return v.Split(',').Select(x => Unquote(x.Trim())).Where(x => x.Length > 0).ToList();
    }

    static string Unquote(string v) =>
        v.Length >= 2 && v[0] is '"' or '\'' && v[^1] == v[0] ? v[1..^1] : v;

    /// <summary>A one-line value: the text inside its quotes, or the plain text without a trailing comment.</summary>
    static string Scalar(string text)
    {
        var value = text.TrimStart(' ', '\t');
        if (value.Length == 0 || value[0] is not ('"' or '\'')) return TrailingComment().Replace(value, "", 1).TrimEnd(' ', '\t');
        var end = value.IndexOf(value[0], 1);
        return end < 0 ? value[1..] : value[1..end];
    }

    public static Frontmatter Parse(string text)
    {
        var fm = new Frontmatter();
        var lines = text.Split('\n');
        var count = text.EndsWith('\n') ? lines.Length - 1 : lines.Length;
        if (count == 0) return fm;
        if (!Fence().IsMatch(lines[0])) return fm;

        fm.State = FrontmatterState.Unclosed;
        string cur = "";
        var block = false;
        for (var i = 1; i < count; i++)
        {
            if (Fence().IsMatch(lines[i])) { fm.State = FrontmatterState.Closed; break; }
            var line = lines[i].EndsWith('\r') ? lines[i][..^1] : lines[i];
            if (Blank().IsMatch(line) || Comment().IsMatch(line)) continue;

            if (KeyLine().IsMatch(line))
            {
                var colon = line.IndexOf(':');
                var key = line[..colon];
                var value = Scalar(line[(colon + 1)..]);
                block = value.Length > 0 && value[0] is '|' or '>';
                if (block)
                {
                    fm.Errors.Add($"key {key} uses a block scalar; keep frontmatter flat and on one line");
                    value = "";
                }
                if (fm.Values.ContainsKey(key)) fm.Errors.Add($"duplicate key {key}");
                else fm.Keys.Add(key);
                fm.Values[key] = value;
                cur = key;
                continue;
            }

            if (line[0] is ' ' or '\t')
            {
                if (cur == "") { fm.Errors.Add($"indented line before any key: {line}"); continue; }
                if (block) continue;
                if (cur == "sources")
                {
                    if (Resource().Match(line) is { Success: true } m && Scalar(m.Groups[1].Value) is { Length: > 0 } r) fm.SourceResources.Add(r);
                    continue;
                }
                if (EmptyItem().IsMatch(line) || NestedKey().IsMatch(line))
                {
                    fm.Errors.Add($"nested map under {cur} (only sources may nest)");
                    continue;
                }
                if (ListItem().IsMatch(line))
                {
                    if (!fm.items.TryGetValue(cur, out var list)) fm.items[cur] = list = [];
                    list.Add(Unquote(TrailingComment().Replace(line.TrimStart(' ', '\t')[1..].Trim(' ', '\t'), "", 1)));
                    continue;
                }
                fm.Errors.Add($"cannot parse line under {cur}: {line}");
                continue;
            }

            fm.Errors.Add($"cannot parse frontmatter line: {line}");
        }
        return fm;
    }

    [GeneratedRegex(@"^---[ \t\r]*$")] private static partial Regex Fence();
    [GeneratedRegex(@"^[ \t]*$")] private static partial Regex Blank();
    [GeneratedRegex(@"^[ \t]*#")] private static partial Regex Comment();
    [GeneratedRegex(@"^[A-Za-z_][A-Za-z0-9_-]*:")] private static partial Regex KeyLine();
    [GeneratedRegex(@"[ \t]+#.*$")] private static partial Regex TrailingComment();
    [GeneratedRegex(@"^[ \t]*-[ \t]*$")] private static partial Regex EmptyItem();
    [GeneratedRegex(@"^[ \t]*(-[ \t]+)?[A-Za-z_][A-Za-z0-9_-]*:([ \t]|$)")] private static partial Regex NestedKey();
    [GeneratedRegex(@"^[ \t]+(?:-[ \t]+)?resource:(?:[ \t]+(.*))?$")] private static partial Regex Resource();
    [GeneratedRegex(@"^[ \t]*-[ \t]")] private static partial Regex ListItem();
}
