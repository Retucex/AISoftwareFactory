using System.Text.Json;
using static Factory.Cli.Usage.LogJson;

namespace Factory.Cli.Usage.CopilotCli;

/// <summary>
/// STACK SPECIFIC: the Copilot CLI adapter. Reads one session's log,
/// <c>~/.copilot/session-state/&lt;session&gt;/events.jsonl</c>, into usage rows: one
/// per <c>session.usage_record</c>, which Copilot writes for each model call,
/// subagents' included. Read from Copilot CLI 1.0.129 (docs/usage-report.md §4).
/// </summary>
public static class CopilotLog
{
    const string FileName = "events.jsonl";

    /// <summary>The log of each session, newest first.</summary>
    static IEnumerable<FileInfo> Logs(string configDir, string id = "")
    {
        var dir = new DirectoryInfo(Path.Combine(configDir, "session-state"));
        return dir.Exists
            ? dir.EnumerateDirectories(id + "*").Select(d => new FileInfo(Path.Combine(d.FullName, FileName)))
                .Where(f => f.Exists).OrderByDescending(f => f.LastWriteTimeUtc)
            : [];
    }

    /// <summary>The newest log of a session started in <paramref name="cwd"/>, or null.</summary>
    public static FileInfo? Newest(string cwd, string configDir)
    {
        var here = Folder(cwd);
        return Logs(configDir).FirstOrDefault(f => Start(f.FullName) is { } start
            && start.TryGetProperty("context", out var context) && Str(context, "cwd") is { Length: > 0 } dir
            && string.Equals(Folder(dir), here, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal));
    }

    static string Folder(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    /// <summary>The logs of the sessions whose id starts with <paramref name="id"/>.</summary>
    public static List<string> WithId(string id, string configDir) => Logs(configDir, id).Select(f => f.FullName).ToList();

    /// <summary>Whether <paramref name="file"/> is a Copilot CLI log: its first entry says so.</summary>
    public static bool Is(string file) => Start(file) is not null;

    /// <summary>The data of the <c>session.start</c> entry that opens a log, or null.</summary>
    static JsonElement? Start(string file)
    {
        try
        {
            return File.ReadLines(file).FirstOrDefault() is { } line && Parse(line) is { } e && Str(e, "type") == "session.start"
                && e.TryGetProperty("data", out var data) ? data : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    public static SessionUsage Read(string log)
    {
        var session = Start(log) is { } start ? Str(start, "sessionId") : "";
        var names = new Dictionary<string, string>();
        var tasks = new TaskMarks();
        var seen = new HashSet<(string, long)>();
        var calls = new List<UsageRow>();
        foreach (var line in File.ReadLines(log))
        {
            if (Parse(line) is not { } e || !e.TryGetProperty("data", out var data)) continue;
            var agent = Str(e, "agentId");
            // A subagent's entry is copied into this log: occurredAt is when it happened.
            var time = Time(Str(e, "occurredAt")) ?? Time(Str(e, "timestamp"));
            switch (Str(e, "type"))
            {
                case "subagent.started":
                    names[agent] = string.Join(": ", new[] { Str(data, "agentName"), Str(data, "agentDescription") }.Where(s => s.Length > 0));
                    break;
                case "tool.execution_start" when agent.Length == 0 && time is { } at && data.TryGetProperty("arguments", out var args):
                    tasks.Add(Str(args, "command"), at);
                    break;
                case "session.usage_record" when data.TryGetProperty("usage", out var u):
                    // Replayed entries repeat a call's accounting identity: count each once.
                    if (u.TryGetProperty("accounting", out var id) && !seen.Add((Str(id, "sourceSessionId"), Long(id, "sequence")))) break;
                    long read = Long(u, "cacheReadTokens"), write = Long(u, "cacheWriteTokens");
                    // inputTokens includes both cached parts. Copilot does not say a write's TTL.
                    calls.Add(new UsageRow(session, agent.Length == 0 ? UsageRow.Main : agent, agent.Length == 0 ? UsageRow.Main : agent, "", time,
                        Str(u, "model"), Math.Max(0, Long(u, "inputTokens") - read - write), write, 0, read, Long(u, "outputTokens"), UsageRow.Call));
                    break;
            }
        }
        if (calls.Count == 0)
            throw new FactoryException($"usage: {log} records no model calls; early Copilot CLI versions, such as 1.0.18, do not write them");
        return new SessionUsage(session,
            calls.Select(c => c with { Task = tasks.At(c.Time), AgentName = names.GetValueOrDefault(c.Agent) is { Length: > 0 } n ? n : c.AgentName })
                .OrderBy(c => c.Time).ToList(), [], []);
    }

    static DateTimeOffset? Time(string text) => DateTimeOffset.TryParse(text, out var t) ? t : null;

    static JsonElement? Parse(string line)
    {
        try { return JsonDocument.Parse(line).RootElement is { ValueKind: JsonValueKind.Object } e ? e : null; }
        catch (JsonException) { return null; } // an empty line, or one cut short by a crash
    }
}
