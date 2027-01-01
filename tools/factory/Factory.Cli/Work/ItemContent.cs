using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Factory.Cli.Backlog;

namespace Factory.Cli.Work;

/// <summary>
/// An item's full text as Markdown, for the work view's content pane. Tasks and
/// decisions come from `backlog ... view --json`, specs and active changes from
/// `openspec show`, groma elements from `groma view --plain`, knowledge docs
/// from their file (the factory's own), and a reference from the file it
/// names in the workspace. An archived change comes from its archive folder,
/// since `openspec show` does not find it (conventions §5.2). Read-only.
/// </summary>
public static partial class ItemContent
{
    /// <param name="find">Where a tool is; by default as every command finds it.</param>
    public static string Load(string ws, WorkItem item, Func<string, string?>? find = null)
    {
        string Tool(string name) => (find ?? LinkCheck.Find)(name) ?? throw new FactoryException($"view: {LinkCheck.Missing(name)}");
        var store = item.StoreIn(ws);
        switch (item.Kind)
        {
            case ItemKind.Task:
                return TaskMarkdown(LinkCheck.Call(Tool("backlog"), store, "task", "view", item.Id, "--json"));
            case ItemKind.Decision:
                return DecisionMarkdown(LinkCheck.Call(Tool("backlog"), store, "decision", "view", item.Id, "--json"));
            case ItemKind.Change when item.Status == WorkGraph.Archived && item.Folder is not null:
                return ArchivedChangeMarkdown(Path.Combine(ws, item.ArchiveDir), item.ArchiveDir);
            case ItemKind.Change when item.Status == WorkGraph.Archived:
                return "*OpenSpec does not show an archived change.* Its files are under `openspec/changes/archive/`.";
            case ItemKind.Spec when item.Status == WorkGraph.Proposed:
                return ProposedSpecMarkdown(store, item.Id);
            case ItemKind.Change or ItemKind.Spec:
                return StripAnsi(LinkCheck.Call(Tool("openspec"), store, "show", item.Id,
                    "--type", item.Kind == ItemKind.Change ? "change" : "spec", "--no-interactive"));
            case ItemKind.Doc or ItemKind.Notice:
                var file = Path.Combine(ws, "knowledge", item.Id + ".md");
                return File.Exists(file) ? DocMarkdown(File.ReadAllText(file)) : $"*No file at knowledge/{item.Id}.md.*";
            case ItemKind.Element when item.Status.Length == 0:
                return "```\n" + LinkCheck.Call(Tool("groma"), store, "view", item.Id, "--plain").TrimEnd() + "\n```\n";
            case ItemKind.Element:
                return $"*groma element {item.Id}: {item.Status}.*";
            case ItemKind.Reference:
                // On a repo's board in targets/, a path from that folder.
                if (item.Repo is not null && WorkLoader.StoreOf(ws, item.Repo) is var target && ReferenceFile(target, item.Id) is not null) return ReferenceMarkdown(target, item.Id);
                // On a repo's own board a path may also name a file of the workspace, as for a task's documentation.
                return ReferenceMarkdown(item.Checkout is { } top && ReferenceFile(top, item.Id) is null && ReferenceFile(ws, item.Id) is not null ? ws : item.Checkout ?? ws, item.Id);
            default:
                return "";
        }
    }

    /// <summary>
    /// An archived change's text from its folder: the proposal, the design if
    /// any, then each delta spec under its spec's name. <paramref name="shown"/>
    /// is the folder as the note names it when there is nothing to show.
    /// </summary>
    public static string ArchivedChangeMarkdown(string dir, string shown)
    {
        var md = new StringBuilder();
        void Part(string heading, string file)
        {
            if (!File.Exists(file)) return;
            md.Append($"# {heading}\n\n").Append(File.ReadAllText(file).Replace("\r\n", "\n").Trim()).Append("\n\n");
        }
        try
        {
            Part("Proposal", Path.Combine(dir, "proposal.md"));
            Part("Design", Path.Combine(dir, "design.md"));
            var specs = Path.Combine(dir, "specs");
            if (Directory.Exists(specs))
                foreach (var spec in Directory.EnumerateDirectories(specs).Select(d => Path.GetFileName(d)!).Order(StringComparer.Ordinal))
                    Part($"Delta: {spec}", Path.Combine(specs, spec, "spec.md"));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return $"*Cannot read {shown}.*\n";
        }
        return md.Length > 0 ? EscapeTags(md.ToString().TrimEnd() + "\n") : $"*No proposal, design or delta spec in {shown}.*\n";
    }

    /// <summary>A spec that is not living yet: what each active change in <paramref name="store"/> proposes for it, after a line that names the change.</summary>
    public static string ProposedSpecMarkdown(string store, string spec)
    {
        var md = new StringBuilder();
        try
        {
            var changes = Path.Combine(store, "openspec", "changes");
            foreach (var change in Directory.Exists(changes) ? Directory.EnumerateDirectories(changes).Order(StringComparer.Ordinal) : Enumerable.Empty<string>())
            {
                var file = Path.Combine(change, "specs", spec, "spec.md");
                if (Path.GetFileName(change) == "archive" || !File.Exists(file)) continue;
                md.Append($"*Proposed by change {Path.GetFileName(change)}; a living spec once that change is archived.*\n\n")
                    .Append(File.ReadAllText(file).Replace("\r\n", "\n").Trim()).Append("\n\n");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return $"*Cannot read the proposed spec {spec}.*\n";
        }
        return md.Length > 0 ? EscapeTags(md.ToString().TrimEnd() + "\n") : $"*No active change proposes {spec} any more.*\n";
    }

    /// <summary>The largest file a reference shows; past it, only a note.</summary>
    const int MaxReference = 512 * 1024;

    /// <summary>
    /// The file a reference names, relative to the workspace: markdown as it is,
    /// other text in a code block. A web link, a path outside the workspace, a
    /// missing, binary or very large file, or a folder gives a short note.
    /// </summary>
    public static string ReferenceMarkdown(string ws, string reference)
    {
        var r = reference.Trim();
        if (r.Contains("://", StringComparison.Ordinal)) return $"*{r} is a web link; open it in a browser.*\n";
        var path = ReferencePath(r);
        var root = Path.GetFullPath(ws);
        var full = Path.GetFullPath(Path.Combine(root, path));
        if (path.Length == 0 || !(full + Path.DirectorySeparatorChar).StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            return $"*{r} is not a file in this workspace.*\n";
        if (Directory.Exists(full)) return $"*{path} is a folder.*\n";
        if (!File.Exists(full)) return $"*No file at {path}.*\n";
        if (new FileInfo(full).Length > MaxReference) return $"*{path} is too large to show here.*\n";
        var bytes = File.ReadAllBytes(full);
        if (Array.IndexOf(bytes, (byte)0) >= 0) return $"*{path} is a binary file.*\n";
        var text = Encoding.UTF8.GetString(bytes).Replace("\r\n", "\n");
        var ext = Path.GetExtension(full).TrimStart('.').ToLowerInvariant();
        if (ext is "md" or "markdown") return DocMarkdown(text);
        // A fence longer than any backtick run in the file, so the file cannot close it.
        var fence = new string('`', Math.Max(3, Backticks().Matches(text).Select(b => b.Length + 1).DefaultIfEmpty(0).Max()));
        return $"{fence}{ext}\n{text.TrimEnd('\n')}\n{fence}\n";
    }

    /// <summary>The path a reference starts with: a `#heading` or `:line` after it names a place in the file, and the whole file is shown.</summary>
    static string ReferencePath(string reference)
    {
        var path = reference.Split('#')[0];
        return Colon().Match(path) is { Success: true } m ? path[..m.Index] : path;
    }

    /// <summary>The file or folder <paramref name="reference"/> names in <paramref name="root"/>, or null.</summary>
    static string? ReferenceFile(string root, string reference) =>
        Path.Combine(root, ReferencePath(reference.Trim())) is var file && Path.Exists(file) ? file : null;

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

    [GeneratedRegex(@":\d+(-\d+)?$")]
    private static partial Regex Colon();

    [GeneratedRegex("`+")]
    private static partial Regex Backticks();

    [GeneratedRegex(@"\x1b\[[0-9;]*[A-Za-z]")]
    private static partial Regex Ansi();
}
