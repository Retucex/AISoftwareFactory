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
}
