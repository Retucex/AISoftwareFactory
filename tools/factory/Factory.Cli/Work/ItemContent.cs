using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Factory.Cli.Backlog;

namespace Factory.Cli.Work;

/// <summary>
/// An item's full text as Markdown, for the work view's content pane. Tasks and
/// decisions come from `backlog ... view --json`, specs and active changes from
/// `openspec show`, groma elements from `groma view --plain`, knowledge docs
/// from their file (the factory's own).
/// Read-only.
/// </summary>
public static partial class ItemContent
{
    public static string Load(string ws, WorkItem item)
    {
        switch (item.Kind)
        {
            case ItemKind.Task:
                return TaskMarkdown(LinkCheck.Call(Tool("backlog"), ws, "task", "view", item.Id, "--json"));
            case ItemKind.Decision:
                return DecisionMarkdown(LinkCheck.Call(Tool("backlog"), ws, "decision", "view", item.Id, "--json"));
            case ItemKind.Change when item.Status == WorkGraph.Archived:
                return "*OpenSpec does not show an archived change.* Its files are under `openspec/changes/archive/`.";
            case ItemKind.Change or ItemKind.Spec when item.Status != "proposed":
                var store = item.Repo is null ? ws : Path.Combine(ws, "targets", item.Repo);
                return StripAnsi(LinkCheck.Call(Tool("openspec"), store, "show", item.Id,
                    "--type", item.Kind == ItemKind.Change ? "change" : "spec", "--no-interactive"));
            case ItemKind.Doc:
                var file = Path.Combine(ws, "knowledge", item.Id + ".md");
                return File.Exists(file) ? DocMarkdown(File.ReadAllText(file)) : $"*No file at knowledge/{item.Id}.md.*";
            case ItemKind.Element when item.Status.Length == 0:
                return "```\n" + LinkCheck.Call(Tool("groma"), item.Repo is null ? ws : Path.Combine(ws, "targets", item.Repo),
                    "view", item.Id, "--plain").TrimEnd() + "\n```\n";
            case ItemKind.Element:
                return $"*groma element {item.Id}: {item.Status}.*";
            default:
                return "";
        }
    }

    static string Tool(string name) =>
        LinkCheck.Find(name) ?? throw new FactoryException($"view: {name} is not on PATH (run eval \"$(factory env)\")");

    /// <summary>A task's description, criteria, plan, notes, summary and comments, from `backlog task view --json`.</summary>
    public static string TaskMarkdown(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var t = doc.RootElement.GetProperty("task");
        var md = new StringBuilder();
        Section(md, "Description", Str(t, "description"));
        Checklist(md, "Acceptance criteria", t, "acceptanceCriteria");
        Checklist(md, "Definition of done", t, "definitionOfDone");
        Section(md, "Implementation plan", Str(t, "implementationPlan"));
        Section(md, "Implementation notes", Str(t, "implementationNotes"));
        Section(md, "Final summary", Str(t, "finalSummary"));
        if (t.TryGetProperty("comments", out var comments) && comments.ValueKind == JsonValueKind.Array && comments.GetArrayLength() > 0)
        {
            md.Append("## Comments\n\n");
            foreach (var c in comments.EnumerateArray())
            {
                var who = string.Join(", ", new[] { Str(c, "author"), Str(c, "createdAt") }.Where(s => s.Length > 0));
                if (who.Length > 0) md.Append($"**{who}**\n\n");
                md.Append(Str(c, "body").Trim()).Append("\n\n");
            }
        }
        return md.Length > 0 ? EscapeTags(md.ToString().TrimEnd() + "\n") : "*No description.*\n";
    }

    /// <summary>A decision's body from `backlog decision view --json`, without Backlog.md's section markers.</summary>
    public static string DecisionMarkdown(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return EscapeTags(StripComments(Str(doc.RootElement.GetProperty("decision"), "content")));
    }

    /// <summary>
    /// Escapes `&lt;` outside code, so Backlog.md text such as `factory links &lt;id&gt;`
    /// shows the placeholder instead of being read as an HTML tag and dropped.
    /// </summary>
    public static string EscapeTags(string md)
    {
        var sb = new StringBuilder(md.Length);
        var fenced = false;
        foreach (var line in md.Split('\n'))
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal)) fenced = !fenced;
            if (fenced || line.TrimStart().StartsWith("```", StringComparison.Ordinal)) sb.Append(line);
            else
            {
                var code = false;
                foreach (var c in line)
                {
                    if (c == '`') code = !code;
                    sb.Append(c == '<' && !code ? "\\<" : c.ToString());
                }
            }
            sb.Append('\n');
        }
        return sb.ToString(0, sb.Length - 1);
    }

    /// <summary>A knowledge doc without its frontmatter (the heading already shows title and status).</summary>
    public static string DocMarkdown(string text)
    {
        var t = text.Replace("\r\n", "\n");
        if (t.StartsWith("---\n", StringComparison.Ordinal))
        {
            var end = t.IndexOf("\n---\n", 4, StringComparison.Ordinal);
            if (end >= 0) t = t[(end + 5)..];
        }
        return t.TrimStart('\n');
    }

    static void Section(StringBuilder md, string heading, string body)
    {
        body = StripComments(body).Trim();
        if (body.Length > 0) md.Append($"## {heading}\n\n{body}\n\n");
    }

    static void Checklist(StringBuilder md, string heading, JsonElement t, string key)
    {
        if (!t.TryGetProperty(key, out var items) || items.ValueKind != JsonValueKind.Array || items.GetArrayLength() == 0) return;
        md.Append($"## {heading}\n\n");
        foreach (var i in items.EnumerateArray())
        {
            var done = i.TryGetProperty("checked", out var c) && c.ValueKind == JsonValueKind.True;
            md.Append($"- [{(done ? "x" : " ")}] #{(i.TryGetProperty("index", out var n) ? n.ToString() : "")} {Str(i, "text")}\n");
        }
        md.Append('\n');
    }

    static string Str(JsonElement e, string key) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    static string StripComments(string s) => HtmlComment().Replace(s, "").Replace("\n\n\n", "\n\n").Trim() + "\n";

    static string StripAnsi(string s) => Ansi().Replace(s, "");

    [GeneratedRegex(@"[ \t]*<!--.*?-->[ \t]*\n?", RegexOptions.Singleline)]
    private static partial Regex HtmlComment();

    [GeneratedRegex(@"\x1b\[[0-9;]*[A-Za-z]")]
    private static partial Regex Ansi();
}
