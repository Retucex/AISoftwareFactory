using System.Globalization;
using System.Text.Json;

namespace Factory.Cli.Usage.ClaudeCode;

/// <summary>
/// STACK SPECIFIC: how Claude Code sessions started, as start rows: the first
/// model call's context, the main thread's tool calls and the docs they read.
/// Subagents are left out (docs/usage-report.md §3.4).
/// </summary>
public static class SessionStarts
{
    /// <summary>Longest call text a row keeps: enough to see what ran, without whole scripts.</summary>
    const int MaxText = 300;

    /// <summary>
    /// Rows of the newest sessions started in <paramref name="cwd"/>, newest first: at most
    /// <paramref name="sessions"/> of them, none started before <paramref name="since"/>.
    /// A session with no model call is passed over.
    /// </summary>
    public static List<StartRow> ForFolder(string cwd, string configDir, int? sessions, DateTimeOffset? since)
    {
        var dir = SessionLog.ProjectDir(configDir, cwd);
        if (!Directory.Exists(dir)) throw new FactoryException($"usage: no Claude Code session for this folder in {dir}");
        var files = Directory.EnumerateFiles(dir, "*.jsonl")
            .Select(f => (File: f, Started: Started(f)))
            .Where(f => f.Started is { } t && (since is null || t >= since))
            .OrderByDescending(f => f.Started);
        var rows = new List<StartRow>();
        var taken = 0;
        foreach (var (file, started) in files)
        {
            if (taken == sessions) break;
            var read = Read(file, started!.Value);
            if (read.Count == 0) continue;
            taken++;
            rows.AddRange(read);
        }
        return rows;
    }

    /// <summary>One session's rows, its <c>start</c> row first; none when it has no model call.</summary>
    public static List<StartRow> Read(string transcript, DateTimeOffset started)
    {
        var session = Path.GetFileNameWithoutExtension(transcript);
        var rows = new List<StartRow>();
        long context = 0;
        string? folder = null;
        var pending = new Dictionary<string, List<(DocRead Read, StartRow Row)>>(); // by tool call, until its result
        foreach (var e in Entries(transcript))
        {
            var cwd = SessionLog.Str(e, "cwd");
            if (cwd.Length > 0) folder ??= cwd;
            if (SessionLog.Str(e, "type") == "user") { DropFailed(e, pending, rows); continue; }
            if (SessionLog.Str(e, "type") != "assistant" || !e.TryGetProperty("message", out var m) || m.ValueKind != JsonValueKind.Object) continue;
            if (e.TryGetProperty("isSidechain", out var sc) && sc.ValueKind == JsonValueKind.True) continue;
            // Claude Code writes its own messages (an API error, say) as a response with no tokens.
            if (context == 0 && m.TryGetProperty("usage", out var u))
                context = SessionLog.Long(u, "input_tokens") + SessionLog.Long(u, "cache_creation_input_tokens") + SessionLog.Long(u, "cache_read_input_tokens");
            if (!m.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array) continue;
            foreach (var block in content.EnumerateArray())
            {
                if (SessionLog.Str(block, "type") != "tool_use" || !block.TryGetProperty("input", out var input)) continue;
                var tool = SessionLog.Str(block, "name");
                var text = Text(input);
                rows.Add(new StartRow(session, started, StartRow.Call, 0, tool, "", text.Length > MaxText ? text[..MaxText] : text));
                var reads = DocReads(tool, input, Base(cwd.Length > 0 ? cwd : folder))
                    .Select(r => (Read: r, Row: new StartRow(session, started, StartRow.Read, 0, tool,
                        r.Whole ? StartRow.Whole : StartRow.Section, Shown(r.Path, folder)))).ToList();
                if (reads.Count == 0) continue;
                rows.AddRange(reads.Select(r => r.Row));
                pending[SessionLog.Str(block, "id")] = reads;
            }
        }
        if (context == 0) return [];
        rows.Insert(0, new StartRow(session, started, StartRow.Start, context, "", "", ""));
        return rows;
    }

    /// <summary>Takes out the reads a tool result says failed: a doc that was not there was not read.</summary>
    static void DropFailed(JsonElement entry, Dictionary<string, List<(DocRead Read, StartRow Row)>> pending, List<StartRow> rows)
    {
        if (!entry.TryGetProperty("message", out var m) || m.ValueKind != JsonValueKind.Object
            || !m.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array) return;
        foreach (var block in content.EnumerateArray())
        {
            if (SessionLog.Str(block, "type") != "tool_result" || !pending.Remove(SessionLog.Str(block, "tool_use_id"), out var reads)) continue;
            var error = block.TryGetProperty("is_error", out var err) && err.ValueKind == JsonValueKind.True;
            var said = !block.TryGetProperty("content", out var c) ? ""
                : c.ValueKind == JsonValueKind.String ? c.GetString()!
                : c.ValueKind == JsonValueKind.Array ? string.Join('\n', c.EnumerateArray().Select(b => SessionLog.Str(b, "text"))) : "";
            // A shell call can fail in one command and print docs in the others, so there only the missing file counts.
            foreach (var (read, row) in reads)
                if (row.Tool == "Read" ? error : said.Contains($"{read.Named}: No such file", StringComparison.Ordinal))
                    rows.RemoveAt(rows.FindIndex(r => ReferenceEquals(r, row)));
        }
    }

    /// <summary>The folder paths are resolved against: the session's, or the root when the log gives none or one of another OS.</summary>
    static string Base(string? cwd) => cwd is not null && Path.IsPathFullyQualified(cwd) ? cwd : Path.GetFullPath("/");

    static List<DocRead> DocReads(string tool, JsonElement input, string cwd)
    {
        if (tool == "Bash") return ShellDocReads.Find(SessionLog.Str(input, "command"), cwd);
        var path = SessionLog.Str(input, "file_path");
        if (tool != "Read" || !path.EndsWith(".md", StringComparison.OrdinalIgnoreCase)) return [];
        var part = input.TryGetProperty("offset", out _) || input.TryGetProperty("limit", out _);
        return [new DocRead(Path.GetFullPath(path, cwd), path, !part)];
    }

    /// <summary>What a person would call the tool call: its command, file, pattern or description.</summary>
    static string Text(JsonElement input)
    {
        foreach (var key in (string[])["command", "file_path", "pattern", "skill", "query", "description"])
            if (SessionLog.Str(input, key) is { Length: > 0 } s) return s;
        return "";
    }

    /// <summary>A path inside the session's folder relative to it, with forward slashes; any other as it is.</summary>
    static string Shown(string path, string? folder)
    {
        if (folder is null) return path;
        var rel = Path.GetRelativePath(folder, path);
        return rel.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(rel) ? path : rel.Replace('\\', '/');
    }

    static DateTimeOffset? Started(string transcript)
    {
        foreach (var e in Entries(transcript))
            if (DateTimeOffset.TryParse(SessionLog.Str(e, "timestamp"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t)) return t;
        return null;
    }

    static IEnumerable<JsonElement> Entries(string transcript)
    {
        foreach (var line in File.ReadLines(transcript))
        {
            if (line.Length == 0) continue;
            JsonElement e;
            try { e = JsonDocument.Parse(line).RootElement; }
            catch (JsonException) { continue; } // a line cut short by a crash
            yield return e;
        }
    }
}
