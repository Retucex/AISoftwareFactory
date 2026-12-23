using Factory.Cli.Okf;
using static Factory.Tests.FactoryRun;

namespace Factory.Tests;

// End to end: factory index on a workspace holding one retrospective.
public class RetrospectiveTests
{
    const string Name = "knowledge/retros/2026-12-17-login-session.md";

    /// <summary>templates/retrospective.md, filled in with these follow-up bullets and one finding for each.</summary>
    static string FromTemplate(string[] followUps, int? findings = null, string status = "open")
    {
        var text = File.ReadAllText(Path.Combine(ToolkitDir, "templates", "retrospective.md")).Replace("\r\n", "\n");
        string Put(string s, string old, string with)
        {
            Assert.Contains(old, s);
            return s.Replace(old, with);
        }
        text = Put(text, "title:\n", "title: Login session\n");
        text = Put(text, "description:\n", "description: What was missing while building login.\n");
        text = Put(text, "status: open\n", $"status: {status}\n");
        text = Put(text, "| 1 |  |  |  |  |\n", string.Concat(Enumerable.Range(1, findings ?? followUps.Length)
            .Select(n => $"| {n} | Slicing | No template | Copied T-9 | By hand |\n")));
        return Put(text, "- F1:\n", string.Concat(followUps.Select(b => $"- {b}\n")));
    }

    static FactoryRun Workspace(string doc, string path = Name)
    {
        var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        f.Write(path, doc);
        return f;
    }

    [Fact]
    public void One_written_from_the_template_is_valid_and_listed()
    {
        using var f = Workspace(FromTemplate(["F1: no action: a one-off"]));
        var r = f.Run("index");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("""
            ## Retrospectives

            | Doc | Status | Description |
            |---|---|---|
            | [Login session](retros/2026-12-17-login-session.md) | open | What was missing while building login. |
            """.Replace("\r\n", "\n"), File.ReadAllText(Path.Combine(f.Workspace, "knowledge/index.md")));
    }

    [Theory]
    [InlineData("knowledge/research/2026-12-17-login.md", "a retrospective doc belongs in knowledge/retros/")]
    [InlineData("knowledge/retros/login.md", "a retrospective's file name must be <YYYY-MM-DD>-<topic>.md")]
    public void Its_folder_and_name_are_checked(string path, string problem)
    {
        using var f = Workspace(FromTemplate(["F1: no action: a one-off"]), path);
        var r = f.Run("index");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains($"  FAIL  {path}: {problem}\n", r.Stdout);
    }

    [Fact]
    public void Its_status_is_open_or_closed()
    {
        using var f = Workspace(FromTemplate(["F1: no action: a one-off"], status: "stable"));
        Assert.Contains("status for retrospective must be one of: open closed (got stable)", f.Run("index").Stdout);
    }

    [Fact]
    public void A_finding_with_no_follow_up_fails()
    {
        // F3 has no bullet, F4's is empty.
        using var f = Workspace(FromTemplate(["F1: T-1", "F2: no action: a one-off", "F4:"], findings: 4));
        var r = f.Run("index");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains($"  FAIL  {Name}: finding F3 has no follow-up\n", r.Stdout);
        Assert.Contains($"  FAIL  {Name}: finding F4 has no follow-up\n", r.Stdout);
        Assert.DoesNotContain("F1", r.Stdout);
        Assert.DoesNotContain("F2", r.Stdout);
    }

    [Theory]
    [InlineData("F1: later")]
    [InlineData("F1: no action")]
    [InlineData("F1: no action:")]
    public void A_follow_up_of_another_form_fails(string bullet)
    {
        using var f = Workspace(FromTemplate([bullet]));
        var r = f.Run("index");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains($"{Name}: F1's follow-up must be a task ID, a decision ID or \"no action: <why>\"\n", r.Stdout);
        Assert.DoesNotContain("has no follow-up", r.Stdout);
    }

    [Fact]
    public void Findings_need_a_table_with_one_number_each()
    {
        var doc = FromTemplate(["F1: no action: x"]);
        Assert.Equal(["no table under a Findings heading"], Retrospective.Parse(doc.Replace("## Findings", "## Notes")).Errors());
        Assert.Equal(["two findings are numbered 1"], Retrospective.Parse(doc.Replace("| 1 |", "| 1 | a | b | c | d |\n| 1 |")).Errors());
        Assert.Equal(["a Findings row has no number in its first column (got \"x\")"],
            Retrospective.Parse(doc.Replace("| 1 |", "| x | a | b | c | d |\n| 1 |")).Errors());
    }

    /// <summary>A workspace with a board: T-1 is To Do, T-7 is archived (only `task view` finds it), decision-1 exists.</summary>
    static FactoryRun Board(string doc)
    {
        var f = Workspace(doc);
        f.Write("backlog/config.yml", "statuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        f.Write("bin/backlog", """
            #!/bin/sh
            case "$1 $2" in
              "task list") echo '{"tasks":[{"id":"T-1","status":"To Do","labels":[],"acceptanceCriteriaTotal":1}]}' ;;
              "task view") [ "$3" = T-7 ] ;;
              "decision list") echo '{"decisions":[{"id":"decision-1","title":"Use X","status":"accepted"}]}' ;;
              "decision view") [ "$3" = decision-1 ] || exit 1; echo '{"decision":{"id":"decision-1","content":""}}' ;;
              "config get") [ "$3" = statuses ] && echo "To Do, In Progress, Done" || echo "" ;;
              *) exit 9 ;;
            esac
            """.Replace("\r\n", "\n"));
        if (!OperatingSystem.IsWindows())
            FactoryRun.MakeExecutable(Path.Combine(f.Workspace, "bin", "backlog"));
        return f;
    }

    static RunResult Index(FactoryRun f, params string[] args) =>
        f.RunWith(f.Workspace, null, [("PATH", ToolFreePath.After(Path.Combine(f.Workspace, "bin")))], ["index", .. args]);

    [Fact]
    public void A_follow_up_that_names_nothing_fails_even_without_check()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Board(FromTemplate(["F1: T-999", "F2: decision-9", "F3: T-1"]));
        var r = Index(f);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains($"  FAIL  {Name}: F1's follow-up T-999 names nothing in the workspace\n", r.Stdout);
        Assert.Contains($"  FAIL  {Name}: F2's follow-up decision-9 names nothing in the workspace\n", r.Stdout);
        Assert.DoesNotContain("F3", r.Stdout);
        Assert.DoesNotContain("looks closed", r.Stdout);
    }

    [Fact]
    public void A_settled_open_one_warns_and_passes_check_and_a_closed_one_says_nothing()
    {
        if (OperatingSystem.IsWindows()) return;
        string[] followUps = ["F1: T-1", "F2: [decision-1](../../backlog/decisions/decision-1%20-%20x.md), with a note", "F3: no action: a one-off", "F4: T-7"];
        using var f = Board(FromTemplate(followUps));
        Index(f);
        var r = Index(f, "--check");
        Assert.Contains($"retrospective: {Name}: looks closed: every finding has a follow-up; set status: closed\n", r.Stdout);
        Assert.Equal(0, r.ExitCode);

        f.Write(Name, FromTemplate(followUps, status: "closed"));
        r = Index(f);
        Assert.Equal(0, r.ExitCode);
        Assert.DoesNotContain("looks closed", r.Stdout);
    }
}
