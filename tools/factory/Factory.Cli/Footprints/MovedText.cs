using System.Text.RegularExpressions;

namespace Factory.Cli.Footprints;

/// <summary>Where a path that a text names is after a move.</summary>
/// <param name="Path">Its new path from the same root as the text's new file; null when that file cannot link to it any more.</param>
/// <param name="Id">The new id, when the path was a task's or decision's file.</param>
/// <param name="Where">What to say in place of a link that no longer holds, for a null <paramref name="Path"/>.</param>
public sealed record NewPlace(string? Path, string? Id = null, string Where = "");

/// <summary>
/// Text that goes with a move between boards, either way: mentions of the tasks and decisions that got new
/// numbers, and links to files that have a new place. All in one pass, since an old number may be another
/// item's new one.
/// </summary>
/// <param name="numbers">Old number to new one.</param>
/// <param name="place">The new place of a path from the old root; null to leave a link to it as it is.</param>
/// <param name="element">A `groma:` reference as the new board names it; null leaves them.</param>
/// <param name="owner">What to write before the new number of a mention, given the text before it and the old number; null when it does not mean the item that moved. By default all do, and nothing goes before.</param>
public sealed partial class MovedText(IReadOnlyDictionary<string, string> numbers, Func<string, NewPlace?>? place = null,
    Func<string, string>? element = null, Func<string, string, string?>? owner = null)
{
    readonly Regex tokens = new(
        @"\[(?<text>[^\[\]\n]*)\]\((?<url><[^<>\n]*>|[^()\s]*(?:\([^()\s]*\)[^()\s]*)*)(?<title>\s+""[^""\n]*"")?\)"
        + @"|(?<web>\bhttps?://[^\s)>\]]+)"
        + @"|(?<![\w/.-])(?<path>backlog/(?:tasks|completed|decisions)/[^\n`()\[\]""']*?\.md)\b"
        + @"|(?<groma>(?<![\w/-])groma:[A-Za-z0-9_-]+(?:/[A-Za-z0-9_-]+)?)"
        + "|" + Mention(numbers.Keys), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// A pattern for a mention of one of <paramref name="ids"/>: not part of a longer word, of a subtask's
    /// number or of a path or branch name (`build/task-2`), though `TASK-1/TASK-2` holds two.
    /// </summary>
    public static string Mention(IEnumerable<string> ids)
    {
        var any = string.Join('|', ids.OrderByDescending(i => i.Length).Select(Regex.Escape));
        return any.Length == 0 ? "(?!)" : $@"(?<id>(?<![\w-])(?<![A-Za-z._]/)(?:{any})(?![\w-])(?!\.\d))";
    }

    /// <summary><paramref name="text"/> as it reads in <paramref name="newFile"/>, having been in <paramref name="oldFile"/>; both paths from their roots.</summary>
    public string Apply(string text, string oldFile, string newFile) => tokens.Replace(text, m =>
    {
        if (!m.Groups["url"].Success) return Token(m, text[..m.Index]);
        var words = m.Groups["text"];
        var shown = tokens.Replace(words.Value, i => Token(i, text[..(words.Index + i.Index)]));
        var (url, title) = (m.Groups["url"].Value, m.Groups["title"].Value);
        var (path, anchor) = Split(url.Trim('<', '>'));
        if (Resolve(path, oldFile) is not { } old || place?.Invoke(old) is not { } now) return $"[{shown}]({url}{title})";
        if (now.Path is null) return $"{shown} ({(now.Id is { } id && !shown.Contains(id, StringComparison.OrdinalIgnoreCase) ? id + ", " : "")}{now.Where})";
        var link = Relative(now.Path, newFile);
        return link == Uri.UnescapeDataString(path) ? $"[{shown}]({url}{title})" : $"[{shown}]({Escape(link)}{anchor}{title})";
    });

    /// <summary>What any token but a link becomes, with the text before it.</summary>
    string Token(Match m, string before) =>
        m.Groups["id"].Success ? (owner is null ? "" : owner(before, m.Value)) is { } name ? name + Number(m.Value) : m.Value
        : m.Groups["groma"].Success ? element?.Invoke(m.Value) ?? m.Value
        : m.Groups["path"].Success ? place?.Invoke(m.Value)?.Path ?? m.Value
        : m.Value;

    /// <summary>A task's reference, documentation or modified file: an element, a web address, a path from the root, or an item.</summary>
    public string Field(string value)
    {
        if (value.Contains("://", StringComparison.Ordinal)) return value;
        if (value.StartsWith("groma:", StringComparison.OrdinalIgnoreCase)) return element?.Invoke(value) ?? value;
        var (path, anchor) = Split(value);
        return Resolve(path, "") is { } p && place?.Invoke(p)?.Path is { } now ? now + anchor : Regex.IsMatch(value, "^" + Mention(numbers.Keys) + "$", RegexOptions.IgnoreCase) ? Number(value) : value;
    }

    /// <summary>The new number, in the case the old one was written in.</summary>
    string Number(string old)
    {
        var now = numbers.First(n => n.Key.Equals(old, StringComparison.OrdinalIgnoreCase)).Value;
        return old == old.ToLowerInvariant() ? now.ToLowerInvariant() : char.IsLower(now[0]) ? char.ToUpperInvariant(now[0]) + now[1..] : now;
    }

    static (string Path, string Anchor) Split(string url) => url.IndexOf('#') is >= 0 and var at ? (url[..at], url[at..]) : (url, "");

    /// <summary>The path from the root that a link in <paramref name="file"/> leads to; null when it is no such path.</summary>
    static string? Resolve(string link, string file)
    {
        if (link.Length == 0 || link.StartsWith('/') || link.StartsWith('~') || Scheme().IsMatch(link)) return null;
        var parts = file.Split('/')[..^1].ToList();
        foreach (var part in Uri.UnescapeDataString(link).Split('/'))
        {
            if (part is "" or ".") continue;
            if (part != "..") parts.Add(part);
            else if (parts.Count == 0) return null;
            else parts.RemoveAt(parts.Count - 1);
        }
        return string.Join('/', parts);
    }

    static string Relative(string path, string file)
    {
        var (to, from) = (path.Split('/'), file.Split('/')[..^1]);
        var same = 0;
        while (same < from.Length && same < to.Length - 1 && from[same] == to[same]) same++;
        return string.Concat(Enumerable.Repeat("../", from.Length - same)) + string.Join('/', to[same..]);
    }

    static string Escape(string path) => string.Join('/', path.Split('/').Select(p => p == ".." ? p : Uri.EscapeDataString(p)));

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9+.-]*:")] private static partial Regex Scheme();
}
