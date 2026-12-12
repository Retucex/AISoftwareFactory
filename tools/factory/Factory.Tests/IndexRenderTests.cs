using Factory.Cli.Okf;

namespace Factory.Tests;

public class IndexRenderTests
{
    const string Header = "# Knowledge index\n\n> [!note] Generated\n" +
        "> Rebuilt by `factory index` from each doc's frontmatter. Do not edit by hand.\n";

    [Fact]
    public void Empty_workspace_says_so() =>
        Assert.Equal(Header + "\nNo docs yet.", IndexRender.Render([]));

    [Fact]
    public void Renders_sections_links_and_escapes()
    {
        var page = IndexRender.Render([
            new(1, "knowledge/ideas/offline-mode.md", "idea", "new", "Offline mode", "queue changes | sync later"),
            new(4, "knowledge/repos/billing-api.md", "repo", "active", "", "The billing service."),
            new(5, "architecture/billing.md", "system", "live", "Bill|ing", "Takes payments."),
        ]);
        Assert.Equal(Header +
            "\n## Ideas\n\n| Doc | Status | Description |\n|---|---|---|\n" +
            "| [Offline mode](ideas/offline-mode.md) | new | queue changes \\| sync later |\n" +
            "\n## Repos\n\n| Doc | Status | Description |\n|---|---|---|\n" +
            "| [repos/billing-api](repos/billing-api.md) | active | The billing service. |\n" +
            "\n## Systems\n\n| Doc | Status | Description |\n|---|---|---|\n" +
            "| [Bill\\|ing](../architecture/billing.md) | live | Takes payments. |", page);
    }
}
