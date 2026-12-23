using System.Text.Json;
using System.Text.RegularExpressions;

namespace Factory.Cli.Footprints;

/// <summary>A task as `backlog task view --json` gives it: what another board can be given.</summary>
public sealed record TaskItem(string Id, string Title, string Priority, string Type, string Project, string DueDate, string Milestone, string Parent,
    IReadOnlyList<string> Assignees, IReadOnlyList<string> Labels, IReadOnlyList<string> Dependencies, IReadOnlyList<string> References,
    IReadOnlyList<string> Documentation, IReadOnlyList<string> ModifiedFiles, string Description, IReadOnlyList<CheckItem> Criteria,
    IReadOnlyList<CheckItem> DefinitionOfDone, string Plan, string Notes, string Summary, IReadOnlyList<TaskComment> Comments);

public sealed record CheckItem(string Text, bool Checked);

public sealed record TaskComment(string Author, string Body);

/// <summary>A decision as `backlog decision view --json` gives it.</summary>
public sealed record DecisionItem(string Id, string Title, string Status, string SupersededBy, string Content);

/// <summary>A decision's text in the four sections `backlog decision edit` can write.</summary>
public sealed partial record DecisionText(string Context, string Decision, string Consequences, string Alternatives)
{
    static readonly string[] Names = ["CONTEXT", "DECISION", "CONSEQUENCES", "ALTERNATIVES"];

    /// <summary>
    /// Takes a decision's content apart, with Backlog.md's section markers or, in one written by hand, by its
    /// headings. Text outside the four sections has no option of its own, so it goes to the end of Consequences.
    /// </summary>
    public static DecisionText Of(string content)
    {
        var parts = Names.Append("").ToDictionary(n => n, _ => new List<string>());
        string? open = null;
        var at = "";
        foreach (var line in content.ReplaceLineEndings("\n").Split('\n'))
        {
            if (open is not null)
            {
                if (line.Trim() == $"<!-- SECTION:{open}:END -->") (open, at) = (null, "");
                else parts[open].Add(line);
            }
            else if (Begin().Match(line) is { Success: true } b && Names.Contains(b.Groups[1].Value)) open = b.Groups[1].Value;
            else if (Heading().Match(line) is { Success: true } h && Names.Contains(h.Groups[1].Value.ToUpperInvariant())) at = h.Groups[1].Value.ToUpperInvariant();
            else
            {
                if (line.StartsWith("## ", StringComparison.Ordinal)) at = "";
                parts[at].Add(line);
            }
        }
        string Text(string name) => string.Join('\n', parts[name]).Trim('\n').TrimEnd();
        var (consequences, rest) = (Text("CONSEQUENCES"), Text("").Trim());
        return new(Text("CONTEXT"), Text("DECISION"), rest.Length == 0 ? consequences : consequences.Length == 0 ? rest : consequences + "\n\n" + rest, Text("ALTERNATIVES"));
    }

    [GeneratedRegex(@"^\s*<!-- SECTION:([A-Z]+):BEGIN -->\s*$")] private static partial Regex Begin();
    [GeneratedRegex(@"^## (\w+)\s*$")] private static partial Regex Heading();
}

/// <summary>One board, read and written through the `backlog` commands alone (conventions §5.2).</summary>
/// <param name="dir">The folder that holds the board's backlog/.</param>
public sealed partial class BoardTool(string backlog, string dir)
{
    readonly ToolReads reads = new();

    public string Dir => dir;

    /// <summary>
    /// The release's backlog. On Windows its .cmd goes through cmd.exe, which cuts an argument at its first line
    /// end, so the program it starts is taken instead.
    /// </summary>
    public static string? Find(Toolkit toolkit)
    {
        var tool = Machine.Tool(toolkit, "backlog");
        if (tool is null || !OperatingSystem.IsWindows()) return tool;
        var modules = Path.Combine(Machine.ReleaseDir(toolkit.Version), "npm", "node_modules");
        return new[] { modules, Path.Combine(modules, "backlog.md", "node_modules") }.Where(Directory.Exists)
            .SelectMany(m => Directory.EnumerateDirectories(m, "backlog.md-windows-*")).Select(d => Path.Combine(d, "backlog.exe")).FirstOrDefault(File.Exists) ?? tool;
    }

    /// <summary>Starts reading items that <see cref="Task"/> and <see cref="Decision"/> will be asked for. An item is read once.</summary>
    public void Start(string kind, IEnumerable<string> ids)
    {
        foreach (var id in ids) reads.Start(backlog, dir, kind, "view", id, "--json");
    }

    public TaskItem Task(string id)
    {
        using var doc = Json("task", id);
        var t = doc.RootElement.GetProperty("task");
        return new(Str(t, "id"), Str(t, "title"), Str(t, "priority"), Str(t, "type"), Str(t, "project"), Str(t, "dueDate"), Str(t, "milestone"), Str(t, "parentTaskId"),
            List(t, "assignees"), List(t, "labels"), List(t, "dependencies"), List(t, "references"), List(t, "documentation"), List(t, "modifiedFiles"),
            Str(t, "description"), Checks(t, "acceptanceCriteria"), Checks(t, "definitionOfDone"), Str(t, "implementationPlan"), Str(t, "implementationNotes"),
            Str(t, "finalSummary"), Items(t, "comments").Select(c => new TaskComment(Str(c, "author"), Str(c, "body"))).ToList());
    }

    public DecisionItem Decision(string id)
    {
        using var doc = Json("decision", id);
        var d = doc.RootElement.GetProperty("decision");
        return new(Str(d, "id"), Str(d, "title"), Str(d, "status"), Str(d, "supersededBy"), Str(d, "content"));
    }

    /// <summary>The ids of the board's decisions; archived ones are not among them.</summary>
    public List<string> Decisions()
    {
        try
        {
            using var doc = JsonDocument.Parse(Run("decision", "list", "--json"));
            return Items(doc.RootElement, "decisions").Select(d => Str(d, "id")).ToList();
        }
        catch (JsonException) { throw new FactoryException("backlog decision list --json gave output this toolkit cannot read"); }
    }

    /// <summary>Runs `backlog task create` or `backlog decision create` and returns the new item's id.</summary>
    public string Create(params string[] args)
    {
        var text = Run(args);
        return Created().Match(text) is { Success: true } m ? m.Groups[1].Value
            : throw new FactoryException($"backlog {args[0]} create gave no id: {text.Trim()}");
    }

    public string Run(params string[] args)
    {
        var (code, stdout, stderr) = Machine.RunSplit(backlog, dir, args);
        return code == 0 ? stdout : throw new FactoryException($"backlog {string.Join(' ', args.Take(3))} failed in {dir}: {(stdout + stderr).Trim()}");
    }

    /// <summary>Runs a command that may be refused; returns why, or null when it worked.</summary>
    public string? Try(params string[] args)
    {
        var (code, stdout, stderr) = Machine.RunSplit(backlog, dir, args);
        return code == 0 ? null : (stderr + stdout).Trim().Split('\n')[0].Trim();
    }

    JsonDocument Json(string kind, string id)
    {
        var json = reads.Call(backlog, dir, kind, "view", id, "--json");
        try { return JsonDocument.Parse(json); }
        catch (JsonException) { throw new FactoryException($"backlog {kind} view {id} --json gave output this toolkit cannot read"); }
    }

    static string Str(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? (v.GetString() ?? "").ReplaceLineEndings("\n") : "";

    static IEnumerable<JsonElement> Items(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Array ? v.EnumerateArray().ToList() : [];

    static List<string> List(JsonElement e, string key) =>
        Items(e, key).Where(i => i.ValueKind == JsonValueKind.String).Select(i => i.GetString() ?? "").Where(s => s.Length > 0).ToList();

    static List<CheckItem> Checks(JsonElement e, string key) =>
        Items(e, key).Select(i => new CheckItem(Str(i, "text"), i.TryGetProperty("checked", out var c) && c.ValueKind == JsonValueKind.True)).ToList();

    [GeneratedRegex(@"^Created (?:task|decision) (\S+)\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)] private static partial Regex Created();
}
