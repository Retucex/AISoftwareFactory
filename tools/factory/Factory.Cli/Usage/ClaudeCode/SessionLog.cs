using System.Text.Json;
using System.Text.RegularExpressions;

namespace Factory.Cli.Usage.ClaudeCode;

/// <summary>A tool's own running totals for one model, to check transcript sums against.</summary>
public sealed record ToolTotals(string Model, long Input, long CacheWrite, long CacheRead, long Output);

/// <summary>What an adapter read from one session.</summary>
public sealed record SessionUsage(string Session, List<UsageRow> Rows, List<ToolTotals> Totals, List<string> Notes);

/// <summary>
/// STACK SPECIFIC: the Claude Code adapter. Reads one session's transcript,
/// <c>~/.claude/projects/&lt;escaped-cwd&gt;/&lt;session&gt;.jsonl</c>, plus its
/// subagents in <c>&lt;session&gt;/subagents/agent-*.jsonl</c>, into usage rows.
/// The log format is Claude Code's own and undocumented; it was read from
/// Claude Code 2.1.3xx logs (docs/usage-report.md §3).
/// </summary>
public static partial class SessionLog
{
    /// <summary>Claude Code's config folder: CLAUDE_CONFIG_DIR, else ~/.claude.</summary>
    public static string ConfigDir()
    {
        var env = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR");
        return !string.IsNullOrEmpty(env) ? env
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude");
    }

    /// <summary>The projects folder Claude Code uses for sessions started in <paramref name="cwd"/>.</summary>
    public static string ProjectDir(string configDir, string cwd) =>
        Path.Combine(configDir, "projects", NonWord().Replace(Path.GetFullPath(cwd).TrimEnd('/', '\\'), "-"));

    /// <summary>
    /// The transcript for <paramref name="given"/>: a .jsonl path, or a session id
    /// (or its start) searched across all projects. Null: the newest session of <paramref name="cwd"/>.
    /// </summary>
    public static string Find(string? given, string cwd, string configDir)
    {
        if (string.IsNullOrEmpty(given))
        {
            var dir = ProjectDir(configDir, cwd);
            var newest = Directory.Exists(dir)
                ? new DirectoryInfo(dir).EnumerateFiles("*.jsonl").OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault()
                : null;
            return newest?.FullName ?? throw new FactoryException($"usage: no Claude Code session for this folder in {dir}");
        }
        if (given.EndsWith(".jsonl", StringComparison.Ordinal))
            return File.Exists(given) ? Path.GetFullPath(given, cwd) : throw new FactoryException($"usage: no such file: {given}");
        var projects = Path.Combine(configDir, "projects");
        var hits = Directory.Exists(projects)
            ? Directory.EnumerateDirectories(projects)
                .SelectMany(d => Directory.EnumerateFiles(d, given + "*.jsonl")).ToList()
            : [];
        return hits.Count switch
        {
            1 => hits[0],
            0 => throw new FactoryException($"usage: no session {given} in {projects}"),
            _ => throw new FactoryException($"usage: {hits.Count} sessions start with {given}; give more of the id"),
        };
    }

    public static SessionUsage Read(string transcript)
    {
        var session = Path.GetFileNameWithoutExtension(transcript);
        var notes = new List<string>();
        var calls = new Dictionary<string, Call>(); // by message.id: one response spans several entries
        var taskMarks = new List<(DateTimeOffset Time, string Task)>();
        JsonElement? costState = null;
        var interrupts = 0;

        ReadFile(transcript, UsageRow.Main, UsageRow.Main, calls, taskMarks, ref costState, ref interrupts);

        var subDir = Path.Combine(Path.GetDirectoryName(transcript)!, session, "subagents");
        if (Directory.Exists(subDir))
        {
            foreach (var file in Directory.EnumerateFiles(subDir, "agent-*.jsonl").Order(StringComparer.Ordinal))
            {
                var agent = Path.GetFileNameWithoutExtension(file);
                JsonElement? ignored = null;
                ReadFile(file, agent, AgentName(Path.ChangeExtension(file, ".meta.json"), agent), calls, null, ref ignored, ref interrupts);
            }
        }

        taskMarks.Sort((a, b) => a.Time.CompareTo(b.Time));
        var rows = calls.Values
            .OrderBy(c => c.Time).ThenBy(c => c.Agent, StringComparer.Ordinal)
            .Select(c => c.ToRow(session, TaskAt(taskMarks, c.Time)))
            .ToList();

        var totals = new List<ToolTotals>();
        if (costState is { } cs && cs.TryGetProperty("modelUsage", out var mu) && mu.ValueKind == JsonValueKind.Object)
        {
            foreach (var m in mu.EnumerateObject())
                totals.Add(new ToolTotals(m.Name, Long(m.Value, "inputTokens"), Long(m.Value, "cacheCreationInputTokens"),
                    Long(m.Value, "cacheReadInputTokens"), Long(m.Value, "outputTokens")));
            rows.AddRange(SideRows(session, rows, totals, interrupts, notes).ToList());
        }
        else
        {
            notes.Add("no cost-state entry yet (Claude Code writes it when a session ends); side requests are not counted");
        }
        return new SessionUsage(session, rows, totals, notes);
    }

    /// <summary>
    /// One side row per model for what cost-state counts beyond the transcript:
    /// requests that leave no transcript entry (titles, summaries, classifiers).
    /// </summary>
    static IEnumerable<UsageRow> SideRows(string session, List<UsageRow> rows, List<ToolTotals> totals, int interrupts,
        List<string> notes)
    {
        foreach (var t in totals.OrderBy(t => t.Model, StringComparer.Ordinal))
        {
            var mine = rows.Where(r => r.Model == t.Model).ToList();
            long input = t.Input - mine.Sum(r => r.Input), read = t.CacheRead - mine.Sum(r => r.CacheRead),
                write = t.CacheWrite - mine.Sum(r => r.CacheWrite), output = t.Output - mine.Sum(r => r.Output);
            if (input < 0 || read < 0 || write < 0 || output < 0)
                notes.Add($"{t.Model}: the transcript counts more than cost-state"
                    + (interrupts > 0
                        ? $"; {interrupts} response(s) were interrupted, and cost-state leaves out interrupted calls the transcript logs with partial usage"
                        : "; cause unknown"));
            input = Math.Max(0, input); read = Math.Max(0, read); write = Math.Max(0, write); output = Math.Max(0, output);
            if (input + read + write + output == 0) continue;
            // cost-state does not split writes by TTL: use the TTL this model's transcript calls used most.
            var oneHour = mine.Sum(r => r.CacheWrite1h) >= mine.Sum(r => r.CacheWrite5m) && mine.Count > 0;
            yield return new UsageRow(session, UsageRow.Side, "side requests", "", null, t.Model,
                input, oneHour ? 0 : write, oneHour ? write : 0, read, output, UsageRow.Side);
        }
    }

    static void ReadFile(string file, string agent, string agentName, Dictionary<string, Call> calls,
        List<(DateTimeOffset, string)>? taskMarks, ref JsonElement? costState, ref int interrupts)
    {
        foreach (var line in File.ReadLines(file))
        {
            if (line.Length == 0) continue;
            JsonElement e;
            try { e = JsonDocument.Parse(line).RootElement; }
            catch (JsonException) { continue; } // a line cut short by a crash
            var type = Str(e, "type");
            if (type == "cost-state") { costState = e; continue; }
            if (type == "user" && line.Contains("[Request interrupted by user", StringComparison.Ordinal)) { interrupts++; continue; }
            if (type != "assistant" || !e.TryGetProperty("message", out var m) || m.ValueKind != JsonValueKind.Object) continue;
            var time = DateTimeOffset.TryParse(Str(e, "timestamp"), out var t) ? t : (DateTimeOffset?)null;
            if (taskMarks is not null && time is { } tm) AddTaskMarks(m, tm, taskMarks);
            var id = Str(m, "id");
            if (id.Length == 0 || !m.TryGetProperty("usage", out var u) || u.ValueKind != JsonValueKind.Object) continue;
            // A sidechain entry in the main file is a subagent from Claude Code versions before subagents/ files.
            var sidechain = e.TryGetProperty("isSidechain", out var sc) && sc.ValueKind == JsonValueKind.True;
            var (ag, name) = sidechain && agent == UsageRow.Main ? ("sidechain", "sidechain") : (agent, agentName);
            long write = Long(u, "cache_creation_input_tokens"), w5 = write, w1 = 0;
            if (u.TryGetProperty("cache_creation", out var cc) && cc.ValueKind == JsonValueKind.Object)
            {
                w5 = Long(cc, "ephemeral_5m_input_tokens");
                w1 = Long(cc, "ephemeral_1h_input_tokens");
                if (w5 + w1 != write) { w5 = write - w1; } // keep the total; older logs lack the split
            }
            if (!calls.ContainsKey(id) || time < calls[id].Time) // keep the first entry's time
                calls[id] = new Call(ag, name, time, Str(m, "model"), Long(u, "input_tokens"), w5, w1,
                    Long(u, "cache_read_input_tokens"), Long(u, "output_tokens"));
        }
    }

    // `backlog task edit 27 -s "In Progress"` starts a task; any other status ends it.
    [GeneratedRegex(@"backlog\s+task\s+edit\s+([A-Za-z]*-?\d+(?:\.\d+)*)\b[^\n;&|]*?(?:-s|--status)\s+(?:""([^""]+)""|'([^']+)'|(\S+))")]
    private static partial Regex StatusEdit();

    [GeneratedRegex(@"[^A-Za-z0-9]")]
    private static partial Regex NonWord();

    static void AddTaskMarks(JsonElement message, DateTimeOffset time, List<(DateTimeOffset, string)> marks)
    {
        if (!message.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array) return;
        foreach (var block in content.EnumerateArray())
        {
            if (Str(block, "type") != "tool_use" || Str(block, "name") != "Bash") continue;
            if (!block.TryGetProperty("input", out var input)) continue;
            foreach (Match match in StatusEdit().Matches(Str(input, "command")))
            {
                var status = match.Groups[2].Success ? match.Groups[2].Value
                    : match.Groups[3].Success ? match.Groups[3].Value : match.Groups[4].Value;
                var id = match.Groups[1].Value.ToUpperInvariant();
                if (char.IsAsciiDigit(id[0])) id = "TASK-" + id;
                marks.Add((time, status.Equals("In Progress", StringComparison.OrdinalIgnoreCase) ? id : "-" + id));
            }
        }
    }

    /// <summary>The task in progress at <paramref name="time"/>: set by the last start mark, cleared by its end.</summary>
    static string TaskAt(List<(DateTimeOffset Time, string Task)> marks, DateTimeOffset? time)
    {
        var current = "";
        if (time is null) return current;
        foreach (var (t, task) in marks)
        {
            if (t > time) break;
            if (task.StartsWith('-')) { if (task[1..] == current) current = ""; }
            else current = task;
        }
        return current;
    }

    static string AgentName(string metaPath, string fallback)
    {
        try
        {
            var meta = JsonDocument.Parse(File.ReadAllText(metaPath)).RootElement;
            var type = Str(meta, "agentType");
            var desc = Str(meta, "description");
            return type.Length > 0 && desc.Length > 0 ? $"{type}: {desc}" : type.Length > 0 ? type : desc.Length > 0 ? desc : fallback;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
        {
            return fallback;
        }
    }

    internal static string Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()! : "";

    internal static long Long(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number
            && v.TryGetInt64(out var n) ? n : 0;

    sealed record Call(string Agent, string AgentName, DateTimeOffset? Time, string Model,
        long Input, long W5, long W1, long Read, long Output)
    {
        public UsageRow ToRow(string session, string task) =>
            new(session, Agent, AgentName, task, Time, Model, Input, W5, W1, Read, Output, UsageRow.Call);
    }
}
