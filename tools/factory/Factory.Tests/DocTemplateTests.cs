using Factory.Cli.Okf;

namespace Factory.Tests;

/// <summary>The limits templates/ states for a doc's writer are the ones factory index checks.</summary>
public class DocTemplateTests
{
    static string Read(params string[] path) =>
        File.ReadAllText(Path.Combine([FactoryRun.ToolkitDir, .. path])).Replace("\r\n", "\n");

    [Theory]
    [InlineData("idea")]
    [InlineData("research")]
    [InlineData("question")]
    public void States_the_limits_its_doc_is_checked_against(string type)
    {
        var template = Read("templates", type + ".md");
        var statuses = Registry.Statuses[type].Split(' ');

        Assert.Contains($"\n# description: one line, at most {DocCheck.MaxDescription} characters\ndescription:\n", template);
        Assert.Contains($"\n# status: {string.Join(", ", statuses)}\nstatus: {statuses[0]}\n", template);

        var fm = Frontmatter.Parse(template);
        Assert.Empty(fm.Errors);
        Assert.Equal("", fm.Get("description")); // the comment is not read as the value
    }

    [Theory]
    [InlineData("idea")]
    [InlineData("research")]
    [InlineData("question")]
    public void Conventions_list_the_same_limits(string type)
    {
        var conventions = Read("docs", "conventions.md");
        Assert.Contains($"one line, ≤ {DocCheck.MaxDescription} chars", conventions);

        var line = Assert.Single(conventions.Split('\n'), l => l.StartsWith($"- **{type}:**"));
        var at = Registry.Statuses[type].Split(' ').Select(s => line.IndexOf($"`{s}`", StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, at);
        Assert.Equal(at.Count, line.Count(c => c == '`') / 2);
    }
}
