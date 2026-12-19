using System.Text.RegularExpressions;

namespace Factory.Cli;

/// <summary>
/// The team's issue tracker that owns the status of a repo's work (decision-1): its tool and the
/// project that holds the issues, the repo doc's `tracker:` and `tracker_project:` keys. Which tools
/// there are is which `templates/agents/issue-tracker-&lt;tool&gt;.md` exist; nothing here knows one.
/// </summary>
public sealed partial record TeamTracker(string Tool, string Project)
{
    /// <summary>The value that means no team tracker: tasks live in Backlog.md.</summary>
    public const string Backlog = "backlog";

    const string Prefix = "issue-tracker-";

    /// <summary>The tool's tracker template, relative to the templates folder.</summary>
    public static string Template(string tool) => Path.Combine("agents", $"{Prefix}{tool}.md");

    /// <summary>The tools this toolkit has a tracker template for, Backlog.md included.</summary>
    public static List<string> Known(string templates) =>
        Directory.EnumerateFiles(Path.Combine(templates, "agents"), Prefix + "*.md")
            .Select(f => Path.GetFileNameWithoutExtension(f)[Prefix.Length..]).Order(StringComparer.Ordinal).ToList();

    /// <summary>
    /// The team tracker of these two values, or null for Backlog.md (<paramref name="tool"/> empty or `backlog`).
    /// <paramref name="where"/> opens the message when the toolkit does not know the tool or the project is unusable.
    /// </summary>
    public static TeamTracker? Of(string templates, string? tool, string? project, string where)
    {
        if (string.IsNullOrEmpty(tool) || tool == Backlog) return null;
        var known = Known(templates);
        if (!known.Contains(tool)) throw new FactoryException($"{where}: no tracker {tool}; this toolkit has: {string.Join(", ", known)}");
        // It goes into commands agents run, so it must stand there unquoted.
        if (!ProjectRegex().IsMatch(project ?? ""))
            throw new FactoryException($"{where}: {(string.IsNullOrEmpty(project) ? "no project" : $"'{project}' cannot be the project")} for the {tool} issues; "
                + "give --tracker-project (tracker_project: in the repo doc) as <host>/<owner>/<repo>, letters, digits and . _ - only");
        return new(tool, project!);
    }

    /// <summary>The team tracker a repo doc names, or null for Backlog.md.</summary>
    public static TeamTracker? OfRepoDoc(string templates, string file)
    {
        var text = File.ReadAllText(file);
        return Of(templates, FlatYaml.GetScalar(text, "tracker"), FlatYaml.GetScalar(text, "tracker_project"), $"knowledge/repos/{Path.GetFileName(file)}");
    }

    // Two parts or more, none starting with a dot or a dash.
    [GeneratedRegex(@"^[A-Za-z0-9_][A-Za-z0-9._-]*(/[A-Za-z0-9_][A-Za-z0-9._-]*)+\z")]
    private static partial Regex ProjectRegex();
}
