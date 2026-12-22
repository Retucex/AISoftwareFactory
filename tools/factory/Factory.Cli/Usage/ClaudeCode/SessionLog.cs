using System.Text.Json;
using System.Text.RegularExpressions;
using static Factory.Cli.Usage.LogJson;

namespace Factory.Cli.Usage.ClaudeCode;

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
            : Path.Combine(Paths.Home, ".claude");
    }

    /// <summary>The projects folder Claude Code uses for sessions started in <paramref name="cwd"/>.</summary>
    public static string ProjectDir(string configDir, string cwd) =>
        Path.Combine(configDir, "projects", NonWord().Replace(Path.GetFullPath(cwd).TrimEnd('/', '\\'), "-"));

    /// <summary>The newest transcript of a session started in <paramref name="cwd"/>, or null.</summary>
    public static FileInfo? Newest(string cwd, string configDir)
    {
        var dir = ProjectDir(configDir, cwd);
        return Directory.Exists(dir)
            ? new DirectoryInfo(dir).EnumerateFiles("*.jsonl").OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault()
            : null;
    }

    /// <summary>The transcripts, across all projects, of the sessions whose id starts with <paramref name="id"/>.</summary>
    public static List<string> WithId(string id, string configDir)
    {
        var projects = Path.Combine(configDir, "projects");
        return Directory.Exists(projects)
            ? Directory.EnumerateDirectories(projects).SelectMany(d => Directory.EnumerateFiles(d, id + "*.jsonl")).ToList()
            : [];
    }

    public static SessionUsage Read(string transcript)
    {
        var session = Path.GetFileNameWithoutExtension(transcript);
        var notes = new List<string>();
        var calls = new Dictionary<string, Call>(); // by message.id: one response spans several entries
        var taskMarks = new TaskMarks();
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

        var rows = calls.Values
            .OrderBy(c => c.Time).ThenBy(c => c.Agent, StringComparer.Ordinal)
            .Select(c => c.ToRow(session, taskMarks.At(c.Time)))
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
        TaskMarks? taskMarks, ref JsonElement? costState, ref int interrupts)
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

    [GeneratedRegex(@"[^A-Za-z0-9]")]
    private static partial Regex NonWord();

    static void AddTaskMarks(JsonElement message, DateTimeOffset time, TaskMarks marks)
    {
        if (!message.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array) return;
        foreach (var block in content.EnumerateArray())
            if (Str(block, "type") == "tool_use" && Str(block, "name") == "Bash" && block.TryGetProperty("input", out var input))
                marks.Add(Str(input, "command"), time);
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

    sealed record Call(string Agent, string AgentName, DateTimeOffset? Time, string Model,
        long Input, long W5, long W1, long Read, long Output)
    {
        public UsageRow ToRow(string session, string task) =>
            new(session, Agent, AgentName, task, Time, Model, Input, W5, W1, Read, Output, UsageRow.Call);
    }
}
