using Factory.Cli;
using Factory.Cli.Usage;
using Factory.Cli.Usage.ClaudeCode;

namespace Factory.Tests;

/// <summary>A Claude Code session folder written from fake transcript lines.</summary>
sealed class FakeSession : IDisposable
{
    public string Root { get; } = Directory.CreateTempSubdirectory("factory-usage-").FullName;
    public const string Id = "11111111-2222-3333-4444-555555555555";
    public string Transcript => Path.Combine(Root, Id + ".jsonl");

    public FakeSession Main(params string[] lines) { File.WriteAllLines(Transcript, lines); return this; }

    public FakeSession Agent(string id, string? meta, params string[] lines)
    {
        var dir = Path.Combine(Root, Id, "subagents");
        Directory.CreateDirectory(dir);
        File.WriteAllLines(Path.Combine(dir, $"agent-{id}.jsonl"), lines);
        if (meta is not null) File.WriteAllText(Path.Combine(dir, $"agent-{id}.meta.json"), meta);
        return this;
    }

    /// <summary>One assistant entry; Claude Code writes one per content block, all with the same id and usage.</summary>
    public static string Call(string id, string time, string model = "claude-opus-5-5", long input = 2, long w5 = 0,
        long w1 = 0, long read = 0, long output = 10, string content = "[{\"type\":\"text\",\"text\":\"hi\"}]",
        bool sidechain = false) =>
        "{\"type\":\"assistant\",\"timestamp\":\"" + time + "\",\"isSidechain\":" + (sidechain ? "true" : "false")
        + ",\"message\":{\"id\":\"" + id + "\",\"model\":\"" + model + "\",\"content\":" + content
        + ",\"usage\":{\"input_tokens\":" + input + ",\"cache_creation_input_tokens\":" + (w5 + w1)
        + ",\"cache_read_input_tokens\":" + read + ",\"output_tokens\":" + output
        + ",\"cache_creation\":{\"ephemeral_5m_input_tokens\":" + w5 + ",\"ephemeral_1h_input_tokens\":" + w1 + "}}}}";

    public static string Bash(string command) =>
        "[{\"type\":\"tool_use\",\"id\":\"t\",\"name\":\"Bash\",\"input\":{\"command\":\""
        + command.Replace("\"", "\\\"") + "\"}}]";

    public static string CostState(string modelUsage) =>
        "{\"type\":\"cost-state\",\"sessionId\":\"" + Id + "\",\"totalCostUSD\":1,\"modelUsage\":{" + modelUsage + "}}";

    public static string Usage(string model, long input, long write, long read, long output) =>
        "\"" + model + "\":{\"inputTokens\":" + input + ",\"outputTokens\":" + output + ",\"cacheReadInputTokens\":" + read
        + ",\"cacheCreationInputTokens\":" + write + "}";

    public void Dispose()
    {
        try { Directory.Delete(Root, recursive: true); } catch (IOException) { }
    }
}

public class SessionLogTests
{
    [Fact]
    public void Counts_each_response_once_and_reads_subagents()
    {
        using var s = new FakeSession()
            .Main(
                FakeSession.Call("m1", "2026-12-12T10:00:00Z", w1: 100, read: 50),
                FakeSession.Call("m1", "2026-12-12T10:00:01Z", w1: 100, read: 50),
                FakeSession.Call("m2", "2026-12-12T10:00:05Z", read: 150),
                "{not json")
            .Agent("abc", """{"agentType":"Explore","description":"Find things"}""",
                FakeSession.Call("s1", "2026-12-12T10:00:03Z", model: "claude-haiku-5-5", w5: 40));

        var u = SessionLog.Read(s.Transcript);

        Assert.Equal(3, u.Rows.Count);
        Assert.Equal(["m1", "s1", "m2"], u.Rows.Select(r => r.Agent == "main" ? (r.CacheRead == 50 ? "m1" : "m2") : "s1"));
        var sub = Assert.Single(u.Rows, r => r.Agent == "agent-abc");
        Assert.Equal("Explore: Find things", sub.AgentName);
        Assert.Equal(40, sub.CacheWrite5m);
        Assert.Equal(100, u.Rows[0].CacheWrite1h);
        Assert.Contains(u.Notes, n => n.Contains("no cost-state"));
    }

    [Fact]
    public void Old_sidechain_entries_are_their_own_agent()
    {
        using var s = new FakeSession().Main(
            FakeSession.Call("m1", "2026-12-12T10:00:00Z"),
            FakeSession.Call("x1", "2026-12-12T10:00:01Z", sidechain: true));
        Assert.Equal(["main", "sidechain"], SessionLog.Read(s.Transcript).Rows.Select(r => r.Agent));
    }

    [Fact]
    public void Attributes_calls_to_the_task_in_progress()
    {
        using var s = new FakeSession()
            .Main(
                FakeSession.Call("m1", "2026-12-12T10:00:00Z"),
                FakeSession.Call("m2", "2026-12-12T10:01:00Z",
                    content: FakeSession.Bash("eval x && backlog task edit 27 -s \"In Progress\" >/dev/null")),
                FakeSession.Call("m3", "2026-12-12T10:02:00Z"),
                FakeSession.Call("m4", "2026-12-12T10:03:00Z", content: FakeSession.Bash("backlog task edit pf-4 --status 'In Progress'")),
                FakeSession.Call("m5", "2026-12-12T10:04:00Z", content: FakeSession.Bash("backlog task edit PF-4 -s Done")),
                FakeSession.Call("m6", "2026-12-12T10:05:00Z"))
            .Agent("a", null, FakeSession.Call("s1", "2026-12-12T10:02:30Z"));

        var u = SessionLog.Read(s.Transcript);

        Assert.Equal(["", "TASK-27", "TASK-27", "TASK-27", "PF-4", "", ""], u.Rows.Select(r => r.Task));
        Assert.Equal("agent-a", u.Rows[3].AgentName); // no meta file: the file name
    }

    [Fact]
    public void Puts_what_cost_state_counts_beyond_the_transcript_in_side_rows()
    {
        using var s = new FakeSession().Main(
            FakeSession.Call("m1", "2026-12-12T10:00:00Z", input: 2, w1: 100, read: 1000, output: 50),
            FakeSession.CostState(FakeSession.Usage("claude-opus-5-5", 500, 120, 6000, 57) + ","
                + FakeSession.Usage("claude-haiku-5-5", 1200, 0, 0, 180)));

        var u = SessionLog.Read(s.Transcript);

        var side = u.Rows.Where(r => r.Kind == UsageRow.Side).ToList();
        Assert.Equal(2, side.Count);
        var haiku = side.Single(r => r.Model == "claude-haiku-5-5");
        Assert.Equal((1200L, 180L, 0L), (haiku.Input, haiku.Output, haiku.CacheWrite));
        var opus = side.Single(r => r.Model == "claude-opus-5-5");
        Assert.Equal((498L, 20L, 0L, 5000L, 7L), (opus.Input, opus.CacheWrite1h, opus.CacheWrite5m, opus.CacheRead, opus.Output));
        Assert.Equal(2, u.Totals.Count);
        Assert.Empty(u.Notes);
    }

    [Fact]
    public void Says_why_the_transcript_counts_more_when_a_response_was_interrupted()
    {
        using var s = new FakeSession().Main(
            FakeSession.Call("m1", "2026-12-12T10:00:00Z", read: 1000),
            FakeSession.Call("m2", "2026-12-12T10:00:05Z", read: 1100, output: 4),
            """{"type":"user","message":{"role":"user","content":[{"type":"text","text":"[Request interrupted by user]"}]}}""",
            FakeSession.CostState(FakeSession.Usage("claude-opus-5-5", 2, 0, 1000, 10)));

        var u = SessionLog.Read(s.Transcript);

        Assert.DoesNotContain(u.Rows, r => r.Kind == UsageRow.Side);
        Assert.Contains(u.Notes, n => n.Contains("1 response(s) were interrupted"));
    }

    [Theory]
    [InlineData("/home/a/source/My.Repo", "-home-a-source-My-Repo")]
    [InlineData("/home/a/x_y/", "-home-a-x-y")]
    [InlineData(@"C:\Users\a\My.Repo", "C--Users-a-My-Repo")]
    public void Finds_the_project_folder_as_Claude_Code_names_it(string cwd, string folder)
    {
        if (OperatingSystem.IsWindows() != cwd.Contains(':')) return;   // each path is rooted on its own OS only
        Assert.Equal(Path.Combine("/c", "projects", folder), SessionLog.ProjectDir("/c", cwd));
    }
}

public class UsageReportTests
{
    static UsageRow Row(string time, long write = 0, long read = 0, string agent = "main", string model = "claude-opus-5-5") =>
        new("s", agent, agent, "", DateTimeOffset.Parse(time), model, 2, 0, write, read, 10, UsageRow.Call);

    [Fact]
    public void A_miss_is_a_large_write_after_the_agent_sat_idle()
    {
        var rows = new[]
        {
            Row("2026-12-12T10:00:00Z", write: 40_000),            // cold start, not a miss
            Row("2026-12-12T10:04:00Z", write: 50_000),            // large but not idle
            Row("2026-12-12T11:30:00Z", write: 60_000),            // idle and large: miss
            Row("2026-12-12T12:30:00Z", write: 900, read: 60_000), // idle but the cache held
            Row("2026-12-12T12:31:00Z", write: 30_000, agent: "agent-x"), // another agent's first call
        };
        Assert.Equal([rows[2]], UsageReport.Misses(rows));
    }

    [Fact]
    public void Weighs_by_the_model_rates()
    {
        var r = new UsageRow("s", "main", "main", "", null, "claude-opus-5-5", 100, 40, 10, 1000, 20, UsageRow.Call);
        Assert.Equal(100 + 40 * 1.25 + 10 * 2 + 1000 * 0.05 + 20 * 5, ModelRates.For(r.Model)!.Weigh(r));
        Assert.Equal(0.1, ModelRates.For("claude-haiku-5-5")!.CacheRead);
        Assert.Null(ModelRates.For("gpt-x"));
    }

    [Fact]
    public void Sums_context_over_calls_only()
    {
        var call = Row("2026-12-12T10:00:00Z", write: 100, read: 900);
        var side = call with { Kind = UsageRow.Side, Time = null, CacheRead = 5_000 };
        var t = UsageReport.Sum([call, side], new HashSet<UsageRow>());
        Assert.Equal((1, 1002L, 1002L, 5900L), (t.Calls, t.PeakContext, t.MeanContext, t.CacheRead));
    }

    [Theory]
    [InlineData(999, "999")]
    [InlineData(1234, "1.23k")]
    [InlineData(82_700, "82.7k")]
    [InlineData(8_859_180, "8.86M")]
    public void Compacts_numbers(double v, string expected) => Assert.Equal(expected, UsageReport.Compact(v));
}

public class UsageRowTests
{
    [Fact]
    public void Rows_round_trip_through_tsv()
    {
        var rows = new[]
        {
            new UsageRow("s", "agent-1", "Explore: a\tb", "TASK-27", DateTimeOffset.Parse("2026-12-12T10:00:00.5Z"),
                "claude-haiku-5-5", 1, 2, 3, 4, 5, UsageRow.Call),
            new UsageRow("s", "side", "side requests", "", null, "claude-opus-5-5", 6, 0, 7, 8, 9, UsageRow.Side),
        };
        var text = UsageRow.Header + "\n" + string.Join("\n", rows.Select(r => r.ToTsv())) + "\n";
        var back = UsageRow.ReadTsv(new StringReader(text));
        Assert.Equal(rows[0] with { AgentName = "Explore: a b" }, back[0]);
        Assert.Equal(rows[1], back[1]);
    }

    [Fact]
    public void Reads_columns_by_name_in_any_order()
    {
        var text = "kind\tmodel\tsession\tagent\tagent_name\ttask\ttime\tinput\tcache_write_5m\tcache_write_1h\tcache_read\toutput\textra\n"
            + "call\tsome-model\ts\tmain\tmain\t\t2026-12-12T10:00:00Z\t1\t0\t0\t2\t3\tx\n";
        var r = Assert.Single(UsageRow.ReadTsv(new StringReader(text)));
        Assert.Equal(("some-model", 2L, 3L), (r.Model, r.CacheRead, r.Output));
    }

    [Theory]
    [InlineData("session\tagent\n", "no agent_name column")]
    [InlineData("HEADER\ns\tmain\tmain\t\t\tm\tx\t0\t0\t0\t0\tcall\n", "not a whole number")]
    [InlineData("HEADER\ns\tmain\tmain\t\t\tm\t1\t0\t0\t0\t0\tother\n", "kind must be call or side")]
    public void Refuses_bad_rows(string text, string message)
    {
        text = text.Replace("HEADER", UsageRow.Header);
        var e = Assert.Throws<FactoryException>(() => UsageRow.ReadTsv(new StringReader(text)));
        Assert.Contains(message, e.Message);
    }
}

// End to end: the real binary on a fake session.
public class UsageCommandTests
{
    [Fact]
    public void Reports_a_session_and_writes_rows_that_report_the_same()
    {
        using var s = new FakeSession()
            .Main(
                FakeSession.Call("m1", "2026-12-12T10:00:00Z", w1: 20_000, read: 15_000, output: 300),
                FakeSession.Call("m2", "2026-12-12T10:01:00Z", read: 35_000, output: 100,
                    content: FakeSession.Bash("backlog task edit 27 -s \"In Progress\"")),
                FakeSession.CostState(FakeSession.Usage("claude-opus-5-5", 4, 20_000, 50_000, 400) + ","
                    + FakeSession.Usage("claude-haiku-5-5", 1000, 0, 0, 100)))
            .Agent("abc", """{"agentType":"Explore","description":"Look"}""",
                FakeSession.Call("s1", "2026-12-12T10:00:30Z", model: "claude-haiku-5-5", w5: 9000));
        using var f = new FactoryRun();

        var report = f.Run("usage", s.Transcript);
        Assert.Equal(0, report.ExitCode);
        Assert.Contains($"Session {FakeSession.Id}", report.Stdout);
        Assert.Contains("3 calls, 1 subagent(s)", report.Stdout);
        Assert.Contains("Explore: Look", report.Stdout);
        Assert.Contains("TASK-27", report.Stdout);
        Assert.Contains("side requests  claude-haiku-5-5", report.Stdout);
        Assert.Contains("claude-opus-5-5      transcript", report.Stdout);

        var rows = f.Run("usage", s.Transcript, "--rows");
        Assert.Equal(0, rows.ExitCode);
        Assert.StartsWith(UsageRow.Header + "\n", rows.Stdout);
        Assert.Equal(5, rows.Stdout.TrimEnd('\n').Split('\n').Length); // header, 3 calls, 1 haiku side row
        var file = f.Write("rows.tsv", rows.Stdout);

        var again = f.Run("usage", "--from-rows", file);
        Assert.Equal(0, again.ExitCode);
        var table = (string o) => o[..o.IndexOf("Check against", StringComparison.Ordinal)];
        Assert.Equal(table(report.Stdout), again.Stdout[..table(report.Stdout).Length]);
    }

    [Fact]
    public void Refuses_unknown_options_and_missing_sessions()
    {
        using var f = new FactoryRun();
        var bad = f.Run("usage", "--nope");
        Assert.Equal((1, "factory: usage: unknown option --nope\n"), (bad.ExitCode, bad.Stderr));
        var none = f.Run("usage", "deadbeef");
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("no session deadbeef", none.Stderr);
    }
}
