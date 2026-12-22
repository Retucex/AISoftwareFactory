using Factory.Cli.Usage;

namespace Factory.Tests;

/// <summary>
/// End to end: `factory usage` on Copilot CLI's logs. The fixture is a session Copilot CLI 1.0.129
/// logged with a mock model that gave the token counts (TASK-178). Entries usage does not read,
/// Copilot's system prompt among them, are left out, and the start folder is renamed to /work/app.
/// Its calls, as input (cached parts included) / cache read / cache write: 1000/0/900, then in task 7
/// 1500/900/500, a subagent's 700/0/600 and 2100/1400/0; each with 50 out.
/// </summary>
public sealed class UsageCopilotTests : IDisposable
{
    const string Id = "347d24ec-ebf8-4466-9f1d-28006f22a805";
    static readonly string Fixture = Path.Combine(FactoryRun.ToolkitDir, "tools", "factory", "Factory.Tests", "Fixtures", "copilot-cli-1.0.129.events.jsonl");

    readonly FactoryRun run = new();

    public void Dispose() => run.Dispose();

    string Copilot => Path.Combine(run.Root, "copilot");

    /// <summary>A session's log, made from the fixture, started in the workspace.</summary>
    string Log(string id = Id, Func<string, string>? change = null)
    {
        var file = Path.Combine(Copilot, "session-state", id, "events.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var text = File.ReadAllText(Fixture).Replace(Id, id).Replace("/work/app", run.Workspace.Replace("\\", "\\\\"));
        File.WriteAllText(file, change is null ? text : change(text));
        return file;
    }

    RunResult Usage(params string[] args) =>
        run.RunWith(run.Workspace, null, [("COPILOT_HOME", Copilot), ("CLAUDE_CONFIG_DIR", Path.Combine(run.Root, "claude"))], ["usage", .. args]);

    static List<UsageRow> Rows(RunResult r)
    {
        Assert.True(r.ExitCode == 0, r.Stderr);
        return UsageRow.ReadTsv(new StringReader(r.Stdout));
    }

    [Fact]
    public void Writes_a_row_per_call_with_the_input_without_its_cached_parts()
    {
        Log();
        var rows = Rows(Usage(Id[..8], "--rows"));
        Assert.Equal([(100, 900, 0, 50), (100, 500, 900, 50), (100, 600, 0, 50), (700, 0, 1400, 50)],
            rows.Select(r => ((int)r.Input, (int)r.CacheWrite5m, (int)r.CacheRead, (int)r.Output)));
        Assert.All(rows, r => Assert.Equal((Id, "claude-sonnet-4.6", 0L, UsageRow.Call), (r.Session, r.Model, r.CacheWrite1h, r.Kind)));
        Assert.Equal(["main", "main", "explore: Look around", "main"], rows.Select(r => r.AgentName));
        Assert.Equal(["", "TASK-7", "TASK-7", "TASK-7"], rows.Select(r => r.Task));
    }

    [Fact]
    public void Reports_the_calls_and_tokens_per_model()
    {
        var log = Log(change: t => string.Concat(t.Split('\n').Where(l => l.Length > 0 && !l.Contains("\"agentId\"")).Select(l => l + "\n")));
        var r = Usage(log);
        Assert.True(r.ExitCode == 0, r.Stderr);
        Assert.Contains($"Session {Id}\n", r.Stdout);
        Assert.Contains("3 calls, 0 subagent(s)", r.Stdout);
        Assert.Matches(@"main  claude-sonnet-4\.6 +3 +900 +1\.40k +2\.30k +150 ", r.Stdout);
    }

    [Fact]
    public void A_replayed_entry_and_a_cut_line_count_for_nothing()
    {
        Log(change: t => t + t.Split('\n').First(l => l.Contains("session.usage_record")) + "\n{\"type\":\"session.usa");
        Assert.Equal(4, Rows(Usage(Id, "--rows")).Count);
    }

    [Fact]
    public void With_no_session_named_takes_the_folders_newest_whichever_tool_ran_it()
    {
        var none = Usage();
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("no Claude Code or Copilot CLI session for this folder", none.Stderr);

        var now = DateTime.UtcNow;
        File.SetLastWriteTimeUtc(Log(), now.AddMinutes(-2));
        var elsewhere = Log("99999999-0000-0000-0000-000000000000", t => t.Replace("\"cwd\":\"", "\"cwd\":\"/elsewhere"));
        File.SetLastWriteTimeUtc(elsewhere, now);
        Assert.Contains($"Session {Id}\n", Usage().Stdout);

        var claude = Path.Combine(Factory.Cli.Usage.ClaudeCode.SessionLog.ProjectDir(Path.Combine(run.Root, "claude"), run.Workspace), "abc.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(claude)!);
        File.WriteAllText(claude, FakeSession.Call("m1", "2026-12-12T10:00:00Z") + "\n");
        File.SetLastWriteTimeUtc(claude, now.AddMinutes(-1));
        Assert.Contains("Session abc\n", Usage().Stdout);
    }

    [Fact]
    public void Says_so_when_an_early_version_wrote_no_calls()
    {
        var log = Log(change: t => t.Replace("session.usage_record", "session.info"));
        var r = Usage(log);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("records no model calls; early Copilot CLI versions", r.Stderr);
    }
}
