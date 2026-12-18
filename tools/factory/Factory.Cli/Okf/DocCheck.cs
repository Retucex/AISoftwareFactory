using System.Text.RegularExpressions;

namespace Factory.Cli.Okf;

/// <summary>One doc's line in knowledge/index.md.</summary>
public sealed record IndexEntry(int Order, string Path, string Type, string Status, string Title, string Description);

/// <summary>What checking one doc found: its problems, and its index entry when it has a valid type.</summary>
public sealed record DocResult(IReadOnlyList<string> Errors, IndexEntry? Entry);

/// <summary>Checks a doc's frontmatter against the registry (docs/conventions.md §4).</summary>
public static partial class DocCheck
{
    public const int MaxDescription = 120;

    /// <param name="path">The doc's path relative to the workspace, with / separators.</param>
    public static DocResult Check(string path, string text)
    {
        var fm = Frontmatter.Parse(text);
        var errors = new List<string>(fm.Errors);
        switch (fm.State)
        {
            case FrontmatterState.Missing:
                errors.Add("no frontmatter: line 1 must be ---");
                return new DocResult(errors, null);
            case FrontmatterState.Unclosed:
                errors.Add("frontmatter is never closed with ---");
                return new DocResult(errors, null);
        }

        if (!KebabName().IsMatch(path[(path.LastIndexOf('/') + 1)..])) errors.Add("file name must be kebab-case");

        var type = fm.Get("type");
        if (type == "") errors.Add("missing type");
        else if (!Registry.Types.Contains(type))
        {
            errors.Add($"type must be one of: {string.Join(' ', Registry.Types)} (got {type})");
            type = "";
        }

        var description = fm.Get("description");
        if (description == "")
        {
            // A notice's title and body say it all, and its body is always loaded.
            if (type != "notice") errors.Add("missing description");
        }
        else if (description.EnumerateRunes().Count() > MaxDescription)
            errors.Add($"description is over {MaxDescription} characters");

        foreach (var key in fm.Keys)
        {
            if (!Registry.KeyTypes.TryGetValue(key, out var rule))
            {
                errors.Add($"unknown key {key} (add it to docs/conventions.md §4 first)");
                continue;
            }
            var allowed = rule switch
            {
                Registry.AllTypes => true,
                Registry.AllButRepo => type != "repo",
                _ => Registry.InList(type, rule),
            };
            if (type != "" && !allowed) errors.Add($"key {key} is not used on type {type}");
            var value = fm.Get(key);
            if (Registry.Values.TryGetValue(key, out var list) && value != "" && !Registry.InList(value, list))
                errors.Add($"{key} must be one of: {list} (got {value})");
        }

        var stale = fm.Get("stale_after");
        if (stale != "" && !IsoDate().IsMatch(stale)) errors.Add("stale_after must be a YYYY-MM-DD date");

        if (type == "") return new DocResult(errors, null);

        var status = fm.Get("status");
        var statuses = Registry.Statuses[type];
        if (status == "") errors.Add("missing status");
        else if (!Registry.InList(status, statuses))
            errors.Add($"status for {type} must be one of: {statuses} (got {status})");
        if (Registry.Folders.TryGetValue(type, out var folder) && !path.StartsWith(folder, StringComparison.Ordinal))
            errors.Add($"a {type} doc belongs in {folder}");
        if (type == "retrospective" && !DatedName().IsMatch(path[(path.LastIndexOf('/') + 1)..]))
            errors.Add("a retrospective's file name must be <YYYY-MM-DD>-<topic>.md");
        if (type == "retrospective") errors.AddRange(Retrospective.Parse(text).Errors());
        if (type == "notice") errors.AddRange(Notices.Errors(fm, text));

        var entry = new IndexEntry(Array.IndexOf(Registry.Types, type) + 1, path, type,
            Clean(status), Clean(fm.Get("title")), Clean(description));
        return new DocResult(errors, entry);
    }

    static string Clean(string s) => s.Replace('\t', ' ').Replace('\r', ' ');

    [GeneratedRegex(@"^[a-z0-9]+(-[a-z0-9]+)*\.md\z")] private static partial Regex KebabName();
    [GeneratedRegex(@"^[0-9]{4}-[01][0-9]-[0-3][0-9]-.+\.md\z")] private static partial Regex DatedName();
    [GeneratedRegex(@"^[0-9]{4}-[01][0-9]-[0-3][0-9]\z")] private static partial Regex IsoDate();
}
