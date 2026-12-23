namespace Factory.Cli.Okf;

/// <summary>
/// The OKF frontmatter key registry. Keep in step with docs/conventions.md §4.
/// </summary>
public static class Registry
{
    /// <summary>Doc types, in the order the index lists them.</summary>
    public static readonly string[] Types = ["idea", "question", "research", "retrospective", "notice", "repo", "system", "interface"];

    /// <summary>Heading for each type's section of knowledge/index.md.</summary>
    public static readonly Dictionary<string, string> Headings = new()
    {
        ["idea"] = "Ideas", ["question"] = "Questions", ["research"] = "Research",
        ["retrospective"] = "Retrospectives", ["notice"] = "Notices",
        ["repo"] = "Repos", ["system"] = "Systems", ["interface"] = "Interfaces",
    };

    public const string AllTypes = "all";
    public const string AllButRepo = "allbutrepo";

    /// <summary>Which types may use each key: all, allbutrepo, or a space-separated list.</summary>
    public static readonly Dictionary<string, string> KeyTypes = new()
    {
        ["type"] = AllTypes, ["title"] = AllTypes, ["description"] = AllTypes, ["status"] = AllTypes,
        ["stage"] = AllButRepo, ["priority"] = "idea question", ["tags"] = AllTypes,
        ["repos"] = "idea research question notice", ["resource"] = AllTypes, ["footprint"] = "repo",
        ["store"] = "repo", ["ai_disclosure"] = "repo", ["change"] = AllTypes, ["tasks"] = AllTypes,
        ["stale_after"] = "research", ["superseded_by"] = "research", ["sources"] = "research", ["answer"] = "question",
        ["until"] = "notice", ["expires"] = "notice", ["tracker"] = "repo", ["tracker_project"] = "repo", ["map"] = "repo",
        ["team"] = AllTypes, ["domain"] = AllTypes, ["owner"] = "interface",
        ["consumers"] = "interface", ["kind"] = "interface", ["version"] = "interface",
    };

    public static readonly Dictionary<string, string> Statuses = new()
    {
        ["idea"] = "new exploring promoted dropped",
        ["research"] = "draft stable deprecated",
        ["retrospective"] = "open closed",
        ["notice"] = "active inactive",
        ["question"] = "open answered moot",
        ["repo"] = "active archived",
        ["system"] = "planned live retired",
        ["interface"] = "planned live retired",
    };

    /// <summary>Keys whose value must come from a fixed list.</summary>
    public static readonly Dictionary<string, string> Values = new()
    {
        ["stage"] = "ideation requirements research design build test release operate",
        ["priority"] = "high medium low",
        ["footprint"] = "none specs full",
        ["map"] = "none",
    };

    /// <summary>The folder a type lives in; types not listed may live anywhere.</summary>
    public static readonly Dictionary<string, string> Folders = new()
    {
        ["idea"] = "knowledge/ideas/", ["research"] = "knowledge/research/",
        ["retrospective"] = "knowledge/retros/", ["notice"] = "knowledge/notices/",
        ["question"] = "knowledge/questions/", ["repo"] = "knowledge/repos/",
        ["system"] = "architecture/", ["interface"] = "architecture/",
    };

    public static bool InList(string word, string list) => list.Split(' ').Contains(word);
}
