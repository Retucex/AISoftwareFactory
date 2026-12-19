using System.Text.Json;
using Factory.Cli;
using Factory.Cli.Usage;
using Factory.Cli.Usage.ClaudeCode;

namespace Factory.Tests;

public class ShellDocReadsTests
{
    static string[] Reads(string command) => ShellDocReads.Find(command, "/ws").Select(r => $"{(r.Whole ? "whole" : "section")} {r.Path}").ToArray();

    [Theory]
    [InlineData("cat a.md docs/b.md", "whole /ws/a.md|whole /ws/docs/b.md")]
    [InlineData("cat a.md | head -5; cat b.md | cut -c1-9 | grep x", "section /ws/a.md|section /ws/b.md")]
    [InlineData("cat a.md | wc -c", "whole /ws/a.md")]
    [InlineData("sed -n '1,20p' a.md && head -3 b.md; tail -n +2 c.md", "section /ws/a.md|section /ws/b.md|section /ws/c.md")]
    [InlineData("sed -i 's/a.md/b.md/' a.md; sed s/x/y/ a.md", "")]
    [InlineData("grep -n 'b.md' a.md; grep -rn x --include=*.md docs; awk '/^## 7/{p=1} p' c.md", "section /ws/a.md|section /ws/c.md")]
    [InlineData("grep -n -e x a.md", "section /ws/a.md")]
    [InlineData("eval \"$(tools/factory/factory env)\"; FOO=1 cat \"my doc.md\" 2>/dev/null", "whole /ws/my doc.md")]
    [InlineData("for f in x; do cat $f.md; cat a.md; done; cat docs/*.md \"d/$(ls d | tail -1)\"", "whole /ws/a.md")]
    [InlineData("cd docs; cat a.md; cd - >/dev/null; cat b.md; (cd x && cat c.md); cat /y/d.md e.md", "whole /ws/docs/a.md|whole /ws/b.md|whole /ws/x/c.md|whole /y/d.md|whole /ws/e.md")]
    [InlineData("cat > a.md <<'EOF'\ncat b.md\nEOF\ncat c.md # cat d.md", "whole /ws/c.md")]
    [InlineData("echo \"cat a.md\"; git commit -m 'cat b.md; cat c.md'; echo x > d.md", "")]
    [InlineData("cat 'a.md", "whole /ws/a.md")]
    public void Finds_the_docs_a_command_prints(string command, string expected)
    {
        if (OperatingSystem.IsWindows()) return; // the paths are POSIX ones
        Assert.Equal(expected.Length == 0 ? [] : expected.Split('|'), Reads(command));
    }
}

public class SessionStartsTests
{
    static string Use(string id, string name, string input) =>
        "[{\"type\":\"tool_use\",\"id\":\"" + id + "\",\"name\":\"" + name + "\",\"input\":" + input + "}]";

    static string Result(string id, string text, bool error) =>
        "{\"type\":\"user\",\"message\":{\"role\":\"user\",\"content\":[{\"type\":\"tool_result\",\"tool_use_id\":\"" + id
        + "\",\"is_error\":" + (error ? "true" : "false") + ",\"content\":" + "\"" + JsonEncodedText.Encode(text) + "\"}]}}";

    [Fact]
    public void Reads_the_first_calls_context_and_the_main_threads_calls_and_docs()
    {
        if (OperatingSystem.IsWindows()) return;
        using var s = new FakeSession().Main(
            """{"type":"user","timestamp":"2026-12-19T10:00:00Z","cwd":"/ws","message":{"role":"user","content":"continue"}}""",
            FakeSession.Call("m0", "2026-12-19T10:00:01Z", model: "<synthetic>", input: 0, output: 0),
            FakeSession.Call("m1", "2026-12-19T10:00:02Z", input: 2, w1: 100, read: 50, content: Use("t1", "Bash", """{"command":"factory next"}""")),
            FakeSession.Call("m2", "2026-12-19T10:00:03Z", read: 900, content: Use("t2", "Read", """{"file_path":"/ws/docs/a.md","offset":3,"limit":9}""")),
            FakeSession.Call("m3", "2026-12-19T10:00:04Z", content: Use("t3", "Read", """{"file_path":"/elsewhere/b.md"}""")),
            FakeSession.Call("m4", "2026-12-19T10:00:05Z", content: Use("t4", "Read", """{"file_path":"/ws/code.cs"}""")),
            FakeSession.Call("m5", "2026-12-19T10:00:06Z", sidechain: true, content: Use("t5", "Read", """{"file_path":"/ws/side.md"}""")));

        var rows = SessionStarts.Read(s.Transcript, DateTimeOffset.Parse("2026-12-19T10:00:00Z"));

        Assert.Equal((StartRow.Start, 152L), (rows[0].Kind, rows[0].Context));
        Assert.Equal(["factory next", "/ws/docs/a.md", "/elsewhere/b.md", "/ws/code.cs"], rows.Where(r => r.Kind == StartRow.Call).Select(r => r.Text));
        Assert.Equal([("docs/a.md", "section"), ("/elsewhere/b.md", "whole")], rows.Where(r => r.Kind == StartRow.Read).Select(r => (r.Text, r.Extent)));
    }

    [Fact]
    public void A_read_that_failed_is_not_a_read()
    {
        if (OperatingSystem.IsWindows()) return;
        using var s = new FakeSession().Main(
            FakeSession.Call("m1", "2026-12-19T10:00:00Z", content: Use("t1", "Bash", """{"command":"cat a.md b.md"}""")),
            Result("t1", "cat: a.md: No such file or directory\n# B", error: true),
            FakeSession.Call("m2", "2026-12-19T10:00:01Z", content: Use("t2", "Read", """{"file_path":"/ws/c.md"}""")),
            Result("t2", "File does not exist.", error: true));

        var rows = SessionStarts.Read(s.Transcript, DateTimeOffset.Parse("2026-12-19T10:00:00Z"));

        Assert.EndsWith("b.md", Assert.Single(rows, r => r.Kind == StartRow.Read).Text);
    }

    [Fact]
    public void A_session_with_no_model_call_has_no_rows()
    {
        using var s = new FakeSession().Main("""{"type":"user","timestamp":"2026-12-19T10:00:00Z","message":{"role":"user","content":"/clear"}}""");
        Assert.Empty(SessionStarts.Read(s.Transcript, DateTimeOffset.Parse("2026-12-19T10:00:00Z")));
    }
}

public class StartRowTests
{
    [Fact]
    public void Rows_round_trip_through_tsv()
    {
        var t = DateTimeOffset.Parse("2026-12-19T10:00:00Z");
        StartRow[] rows =
        [
            new("s", t, StartRow.Start, 152, "", "", ""),
            new("s", t, StartRow.Call, 0, "shell", "", "cat a.md\tb"),
            new("s", t, StartRow.Read, 0, "shell", StartRow.Whole, "a.md"),
        ];
        var back = StartRow.ReadTsv(new StringReader(StartRow.Header + "\n" + string.Join("\n", rows.Select(r => r.ToTsv()))));
        Assert.Equal([rows[0], rows[1] with { Text = "cat a.md b" }, rows[2]], back);
    }

    [Theory]
    [InlineData("s\t2026-12-19T10:00:00Z\tother\t0\t\t\t", "kind must be start, call or read")]
    [InlineData("s\t2026-12-19T10:00:00Z\tread\t0\tx\tsome\ta.md", "extent must be whole or section")]
    [InlineData("s\t\tstart\t1\t\t\t", "time is empty")]
    public void Refuses_bad_rows(string row, string message) =>
        Assert.Contains(message, Assert.Throws<FactoryException>(() => StartRow.ReadTsv(new StringReader(StartRow.Header + "\n" + row))).Message);
}

// End to end: the real binary on a fake Claude Code config folder.
public class UsageStartsCommandTests
{
    /// <summary>Writes a session started at <paramref name="day"/> (December 2026) that makes one call.</summary>
    static void Session(string config, string cwd, string id, int day, string command)
    {
        var dir = SessionLog.ProjectDir(config, cwd);
        Directory.CreateDirectory(dir);
        File.WriteAllLines(Path.Combine(dir, id + ".jsonl"),
            [FakeSession.Call("m1", $"2026-12-{day:00}T10:00:00Z", w1: 1000 * day, content: FakeSession.Bash(command))]);
    }

    [Fact]
    public void Starts_reports_the_newest_sessions_and_its_rows_report_the_same()
    {
        using var f = new FactoryRun();
        var config = Path.Combine(f.Root, "claude");
        var cwd = Paths.Real(f.Workspace); // the binary sees its folder with links resolved
        RunResult Usage(params string[] args) => f.RunWith(cwd, null, [("CLAUDE_CONFIG_DIR", config)], ["usage", "--starts", .. args]);

        var none = Usage();
        Assert.Equal(1, none.ExitCode);
        Assert.Contains("no Claude Code session for this folder", none.Stderr);

        for (var d = 1; d <= 25; d++)
            Session(config, cwd, $"s{d:00}", d, d == 25 ? "cd /x && cat /docs/a.md; head -3 /docs/b.md" : "head -5 /docs/a.md");
        var empty = Path.Combine(SessionLog.ProjectDir(config, cwd), "empty.jsonl");
        File.WriteAllText(empty, """{"type":"user","timestamp":"2026-12-30T10:00:00Z"}""" + "\n");

        var all = Usage();
        Assert.Equal(0, all.ExitCode);
        Assert.StartsWith("How 20 session(s) started", all.Stdout);
        Assert.Contains("2026-12-25 10:00  s25  start context 25.0k\n  call 1   Bash: cat /docs/a.md; head -3 /docs/b.md\n", all.Stdout);
        Assert.Contains("  s06  ", all.Stdout);
        Assert.DoesNotContain("  s05  ", all.Stdout);
        if (!OperatingSystem.IsWindows())
        {
            Assert.Contains("  whole    /docs/a.md\n  section  /docs/b.md\n", all.Stdout);
            Assert.Contains("        20      1       19  /docs/a.md\n         1      0        1  /docs/b.md\n", all.Stdout);
        }
        Assert.Contains("Start context: median 15.5k, range 6.00k to 25.0k", all.Stdout);

        Assert.StartsWith("How 2 session(s)", Usage("--sessions", "2").Stdout);
        Assert.StartsWith("How 23 session(s)", Usage("--since", "2026-12-03").Stdout);
        Assert.StartsWith("How 4 session(s)", Usage("--since", "2026-12-03", "--sessions", "4").Stdout);
        Assert.Contains("no sessions with a model call", Usage("--since", "2026-12-26").Stderr);

        var rows = Usage("--rows");
        Assert.StartsWith(StartRow.Header + "\n", rows.Stdout);
        Assert.Equal(all.Stdout, Usage("--from-rows", f.Write("starts.tsv", rows.Stdout)).Stdout);
    }

    [Theory]
    [InlineData("--sessions and --since go with --starts", "--sessions", "3")]
    [InlineData("--sessions needs a number above 0", "--starts", "--sessions", "0")]
    [InlineData("--since needs a date", "--starts", "--since", "yesterday")]
    [InlineData("give no session", "--starts", "9205fda7")]
    [InlineData("do not go with --from-rows", "--starts", "--from-rows", "x.tsv", "--since", "2026-12-01")]
    public void Refuses_options_that_do_not_fit(string message, params string[] args)
    {
        using var f = new FactoryRun();
        var r = f.Run(["usage", .. args]);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains(message, r.Stderr);
    }
}
