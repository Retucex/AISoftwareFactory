using System.Globalization;
using System.Text.RegularExpressions;

namespace Factory.Cli.Backlog;

/// <summary>One Backlog.md task file, read for what `factory next` needs.</summary>
public sealed record BacklogTask(
    string Id, string Title, string Status, string Priority, int? Ordinal, string Updated,
    IReadOnlyList<string> Labels, IReadOnlyList<string> Dependencies,
    int AcDone, int AcTotal, string Note, IReadOnlyList<string>? Documentation = null)
{
    /// <summary>high, medium, low, then none, for sorting.</summary>
    public int PriorityRank => Priority.ToLowerInvariant() switch { "high" => 0, "medium" => 1, "low" => 2, _ => 3 };
}

/// <summary>
/// A workspace's Backlog.md board: backlog/config.yml and backlog/tasks/*.md.
/// Reads the files directly, in the format Backlog.md writes (pinned in
/// factory.lock.yml), so it needs no Node start-up. Tasks moved to
/// backlog/completed/ (by `backlog cleanup`) are read too; archived ones
/// (dropped, backlog/archive/) are not.
/// </summary>
public sealed partial class Board
{
    public required IReadOnlyList<string> Statuses { get; init; }
    public required IReadOnlyList<BacklogTask> Tasks { get; init; }

    /// <summary>The text of each task's file, in the order of <see cref="Tasks"/>, so nothing that has the board reads the files again.</summary>
    public required IReadOnlyList<string> Texts { get; init; }

    /// <summary>The status new tasks get: config default_status, else the first status.</summary>
    public required string ToDo { get; init; }

    /// <summary>The last configured status; a task there is finished.</summary>
    public string Done => Statuses[^1];

    /// <summary>A task is in progress when its status is neither to-do nor done.</summary>
    public bool InProgress(BacklogTask t) => !Is(t.Status, ToDo) && !Is(t.Status, Done);

    /// <summary>Dependencies of <paramref name="t"/> that are on the board and not done.</summary>
    public List<string> OpenDependencies(BacklogTask t)
    {
        // Built once: `next` asks for every task on the board.
        byId ??= Tasks.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
        // A dependency not on the board was archived or completed elsewhere: it no longer blocks.
        return t.Dependencies.Where(d => byId.TryGetValue(d, out var dep) && !Is(dep.Status, Done)).ToList();
    }

    Dictionary<string, BacklogTask>? byId;

    public static bool Is(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    public static Board Load(string workspace, string command = "next")
    {
        var dir = Path.Combine(workspace, "backlog");
        var config = Path.Combine(dir, "config.yml");
        if (!File.Exists(config)) throw new FactoryException($"{command}: no backlog/config.yml; is this a workspace with a board?");
        var cfg = ReadFrontmatter("---\n" + File.ReadAllText(config) + "\n---\n").Scalars;
        var statuses = ParseInlineList(cfg.GetValueOrDefault("statuses", ""));
        if (statuses.Count < 2) statuses = ["To Do", "In Progress", "Done"];
        var todo = cfg.GetValueOrDefault("default_status", "");
        if (todo.Length == 0) todo = statuses[0];

        var tasks = new List<BacklogTask>();
        var texts = new List<string>();
        foreach (var folder in new[] { "tasks", "completed" })
        {
            var tasksDir = Path.Combine(dir, folder);
            if (!Directory.Exists(tasksDir)) continue;
            foreach (var f in Directory.EnumerateFiles(tasksDir, "*.md"))
            {
                var text = File.ReadAllText(f);
                if (ReadTask(text) is not { } t) continue;
                tasks.Add(t);
                texts.Add(text);
            }
        }
        return new Board { Statuses = statuses, Tasks = tasks, Texts = texts, ToDo = todo };
    }

    /// <summary>A task from its file text; null when it has no id.</summary>
    public static BacklogTask? ReadTask(string text)
    {
        text = text.Replace("\r\n", "\n");
        var (scalars, lists) = ReadFrontmatter(text);
        var id = scalars.GetValueOrDefault("id", "");
        if (id.Length == 0) return null;
        List<string> List(string key) => lists.TryGetValue(key, out var l) ? l : ParseInlineList(scalars.GetValueOrDefault(key, ""));

        var acs = Section(text, "<!-- AC:BEGIN -->", "<!-- AC:END -->");
        var acDone = AcDoneLine().Matches(acs).Count;
        var acTotal = acDone + AcOpenLine().Matches(acs).Count;
        return new BacklogTask(
            id, scalars.GetValueOrDefault("title", ""), scalars.GetValueOrDefault("status", ""),
            scalars.GetValueOrDefault("priority", ""),
            int.TryParse(scalars.GetValueOrDefault("ordinal", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out var o) ? o : null,
            scalars.GetValueOrDefault("updated_date", scalars.GetValueOrDefault("created_date", "")),
            List("labels"), List("dependencies"), acDone, acTotal,
            LatestNote(Section(text, "<!-- SECTION:NOTES:BEGIN -->", "<!-- SECTION:NOTES:END -->")), List("documentation"));
    }

    /// <summary>A frontmatter field of a task file: its scalar value and its list items (block or inline); "" and [] when absent.</summary>
    public static (string Scalar, List<string> List) Field(string text, string key)
    {
        var (scalars, lists) = ReadFrontmatter(text.Replace("\r\n", "\n"));
        var scalar = scalars.GetValueOrDefault(key, "");
        return (scalar, lists.TryGetValue(key, out var l) ? l : ParseInlineList(scalar));
    }

    /// <summary>
    /// The note to resume from: the last paragraph that names a next step, else
    /// the last paragraph. Notes are dated paragraphs, newest last.
    /// </summary>
    public static string LatestNote(string notes)
    {
        var paragraphs = ParagraphBreak().Split(notes.Trim())
            .Select(p => Whitespace().Replace(p, " ").Trim()).Where(p => p.Length > 0).ToList();
        if (paragraphs.Count == 0) return "";
        return paragraphs.LastOrDefault(p => NextStep().IsMatch(p)) ?? paragraphs[^1];
    }

    static string Section(string text, string begin, string end)
    {
        var b = text.IndexOf(begin, StringComparison.Ordinal);
        if (b < 0) return "";
        b += begin.Length;
        var e = text.IndexOf(end, b, StringComparison.Ordinal);
        return e < 0 ? text[b..] : text[b..e];
    }

    /// <summary>Flat frontmatter: `key: value` scalars (quotes removed) and `- item` block lists.</summary>
    static (Dictionary<string, string> Scalars, Dictionary<string, List<string>> Lists) ReadFrontmatter(string text)
    {
        var scalars = new Dictionary<string, string>();
        var lists = new Dictionary<string, List<string>>();
        var lines = Head(text).Split('\n');
        if (lines.Length == 0 || lines[0].TrimEnd() != "---") return (scalars, lists);
        string? cur = null;
        int i;
        for (i = 1; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd('\r');
            if (line.TrimEnd() == "---") break;
            if (line.TrimStart().StartsWith('#') || line.Trim().Length == 0) continue;
            var item = ListItemLine().Match(line);
            if (item.Success && cur is not null)
            {
                var entry = item.Groups[1].Value.Trim();
                // A long item is folded: `- >-`, then its text on the lines indented deeper.
                (lists.TryGetValue(cur, out var l) ? l : lists[cur] = []).Add(
                    BlockScalar().IsMatch(entry) ? Block(entry, line.Length - line.TrimStart().Length) : Unquote(entry));
                continue;
            }
            var kv = KeyValueLine().Match(line);
            if (!kv.Success) { cur = null; continue; }
            cur = kv.Groups[1].Value;
            var value = kv.Groups[2].Value.Trim();
            if (BlockScalar().IsMatch(value))
            {
                scalars[cur] = Block(value, 0);
                continue;
            }
            scalars[cur] = Unquote(value);
        }
        return (scalars, lists);

        // `>` folds the lines below that are indented deeper into one line; `|` keeps their line breaks.
        string Block(string style, int indent)
        {
            var parts = new List<string>();
            while (i + 1 < lines.Length && (lines[i + 1].Trim().Length == 0 || lines[i + 1].Length - lines[i + 1].TrimStart().Length > indent)
                   && lines[i + 1].TrimEnd() != "---")
                parts.Add(lines[++i].Trim());
            return string.Join(style[0] == '>' ? " " : "\n", parts).Trim();
        }
    }

    /// <summary><paramref name="text"/> up to and with the line that closes its frontmatter, so the body is not split into lines; all of it when none does.</summary>
    static string Head(string text)
    {
        for (var at = text.IndexOf("\n---", StringComparison.Ordinal); at >= 0; at = text.IndexOf("\n---", at + 1, StringComparison.Ordinal))
        {
            var end = text.IndexOf('\n', at + 1);
            if (end < 0) return text;
            if (text.AsSpan(at + 1, end - at - 1).TrimEnd().Length == 3) return text[..end];
        }
        return text;
    }

    /// <summary>`[a, "b c"]` → [a, b c]; empty for anything else.</summary>
    static List<string> ParseInlineList(string value)
    {
        value = value.Trim();
        if (!value.StartsWith('[') || !value.EndsWith(']')) return [];
        return value[1..^1].Split(',').Select(s => Unquote(s.Trim())).Where(s => s.Length > 0).ToList();
    }

    /// <summary>YAML quotes off: '' inside single quotes, \" and \\ inside double quotes.</summary>
    static string Unquote(string s)
    {
        if (s.Length >= 2 && s[0] == '\'' && s[^1] == '\'') return s[1..^1].Replace("''", "'");
        if (s.Length >= 2 && s[0] == '"' && s[^1] == '"') return s[1..^1].Replace("\\\"", "\"").Replace("\\\\", "\\");
        return s;
    }

    [GeneratedRegex(@"^([A-Za-z_][A-Za-z0-9_-]*):\s*(.*)$")] private static partial Regex KeyValueLine();
    [GeneratedRegex(@"^\s+-\s+(.*)$")] private static partial Regex ListItemLine();
    [GeneratedRegex(@"^\s*- \[[xX]\]", RegexOptions.Multiline)] private static partial Regex AcDoneLine();
    [GeneratedRegex(@"^\s*- \[ \]", RegexOptions.Multiline)] private static partial Regex AcOpenLine();
    [GeneratedRegex(@"\n\s*\n")] private static partial Regex ParagraphBreak();
    [GeneratedRegex(@"\s+")] private static partial Regex Whitespace();
    [GeneratedRegex(@"\bnext(?: step)?\s*:|\bnext step\b(?!-)", RegexOptions.IgnoreCase)] private static partial Regex NextStep();
    [GeneratedRegex(@"^[>|][-+]?$")] private static partial Regex BlockScalar();
}

/// <summary>TASK-6.7 after TASK-6 and before TASK-10: prefix, then each number.</summary>
public sealed class IdOrder : IComparer<BacklogTask>
{
    public static readonly IdOrder Instance = new();

    public int Compare(BacklogTask? a, BacklogTask? b) => Compare(a?.Id ?? "", b?.Id ?? "");

    /// <summary>Compares two task IDs the same way.</summary>
    public static int Compare(string a, string b)
    {
        var (pa, na) = Split(a);
        var (pb, nb) = Split(b);
        var c = string.Compare(pa, pb, StringComparison.OrdinalIgnoreCase);
        if (c != 0) return c;
        for (var i = 0; i < Math.Min(na.Length, nb.Length); i++)
            if (na[i] != nb[i]) return na[i].CompareTo(nb[i]);
        return na.Length.CompareTo(nb.Length);
    }

    static (string Prefix, long[] Numbers) Split(string id)
    {
        var dash = id.LastIndexOf('-');
        var prefix = dash >= 0 ? id[..dash] : "";
        var nums = id[(dash + 1)..].Split('.')
            .Select(p => long.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : long.MaxValue).ToArray();
        return (prefix, nums);
    }
}
