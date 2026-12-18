using Factory.Cli.Okf;
using static Factory.Tests.FactoryRun;

namespace Factory.Tests;

// Rules for one doc's frontmatter: text in, problems out, no files written.
public class DocCheckTests
{
    public static TheoryData<string, string, string[]> BrokenDocs => new()
    {
        { "knowledge/ideas/unknown-key.md", Doc("type: idea", "description: x", "status: new", "colour: blue"), ["unknown key colour (add it to docs/conventions.md §4 first)"] },
        { "knowledge/ideas/no-type.md", Doc("description: x", "status: new"), ["missing type"] },
        { "knowledge/ideas/no-description.md", Doc("type: idea", "status: new"), ["missing description"] },
        { "knowledge/ideas/bad-status.md", Doc("type: idea", "description: x", "status: draft"), ["status for idea must be one of: new exploring promoted dropped (got draft)"] },
        { "knowledge/ideas/no-status.md", Doc("type: idea", "description: x"), ["missing status"] },
        { "knowledge/ideas/bad-type.md", Doc("type: epic", "description: x", "status: new"), ["type must be one of: idea question research retrospective notice repo system interface (got epic)"] },
        { "knowledge/ideas/wrong-type-key.md", Doc("type: idea", "description: x", "status: new", "footprint: none"), ["key footprint is not used on type idea"] },
        { "knowledge/repos/stage-on-repo.md", Doc("type: repo", "description: x", "status: active", "stage: build"), ["key stage is not used on type repo"] },
        { "knowledge/ideas/bad-priority.md", Doc("type: idea", "description: x", "status: new", "priority: urgent"), ["priority must be one of: high medium low (got urgent)"] },
        { "knowledge/ideas/nested.md", Doc("type: idea", "description: x", "status: new", "tags:", "  colour: blue"), ["nested map under tags (only sources may nest)"] },
        { "knowledge/ideas/dup.md", Doc("type: idea", "description: x", "status: new", "status: new"), ["duplicate key status"] },
        { "knowledge/ideas/long.md", Doc("type: idea", "description: " + new string('0', 121), "status: new"), ["description is over 120 characters"] },
        { "knowledge/ideas/folded.md", Doc("type: idea", "description: >", "  folded text", "status: new"), ["key description uses a block scalar; keep frontmatter flat and on one line", "missing description"] },
        { "knowledge/ideas/Bad_Name.md", Doc("type: idea", "description: x", "status: new"), ["file name must be kebab-case"] },
        { "knowledge/ideas/misplaced.md", Doc("type: question", "description: x", "status: open"), ["a question doc belongs in knowledge/questions/"] },
        { "knowledge/ideas/superseded.md", Doc("type: idea", "description: x", "status: dropped", "superseded_by: b.md"), ["key superseded_by is not used on type idea"] },
        { "knowledge/research/bad-date.md", Doc("type: research", "description: x", "status: draft", "stale_after: soon"), ["stale_after must be a YYYY-MM-DD date"] },
        { "knowledge/ideas/bare.md", "# No frontmatter\n", ["no frontmatter: line 1 must be ---"] },
        { "knowledge/ideas/unclosed.md", "---\ntype: idea\n", ["frontmatter is never closed with ---"] },
        // TASK-34 bug 1: an empty doc used to be skipped without a word.
        { "knowledge/ideas/empty.md", "", ["no frontmatter: line 1 must be ---"] },
        // TASK-34 bug 2: the limit counts characters, not bytes.
        { "knowledge/ideas/long-accents.md", Doc("type: idea", "description: " + new string('é', 121), "status: new"), ["description is over 120 characters"] },
    };

    [Theory, MemberData(nameof(BrokenDocs))]
    public void Reports_its_problems(string path, string text, string[] expected) =>
        Assert.Equal(expected, DocCheck.Check(path, text).Errors);

    [Theory]
    [InlineData("é")]   // 2 bytes in UTF-8
    [InlineData("中")]  // 3 bytes
    [InlineData("😀")]  // 4 bytes, a surrogate pair in UTF-16
    public void Description_of_120_characters_passes_whatever_their_bytes(string ch)
    {
        var description = string.Concat(Enumerable.Repeat(ch, 120));
        var r = DocCheck.Check("knowledge/ideas/a.md", Doc("type: idea", "description: " + description, "status: new"));
        Assert.Empty(r.Errors);
    }

    [Fact]
    public void A_valid_doc_gives_its_index_entry()
    {
        var r = DocCheck.Check("knowledge/ideas/offline-mode.md", Doc("type: idea", "title: Offline mode",
            "description: \"Work without a network: queue changes | sync later.\"", "status: new",
            "stage: ideation", "priority: high", "tags: [sync, mobile]", "repos:", "  - billing-api"));
        Assert.Empty(r.Errors);
        Assert.Equal(new IndexEntry(1, "knowledge/ideas/offline-mode.md", "idea", "new", "Offline mode",
            "Work without a network: queue changes | sync later."), r.Entry);
    }

    [Fact]
    public void Research_may_nest_sources_and_strips_comments()
    {
        var r = DocCheck.Check("knowledge/research/sync-options.md", Doc("type: research", "title: Sync options",
            "description: Which sync engines fit. # trailing comment", "status: draft", "stale_after: 2027-01-01",
            "sources:", "  - title: A paper", "    resource: https://example.com/x#y"));
        Assert.Empty(r.Errors);
        Assert.Equal("Which sync engines fit.", r.Entry!.Description);
    }

    [Fact]
    public void Architecture_types_live_in_architecture()
    {
        Assert.Empty(DocCheck.Check("architecture/billing.md", Doc("type: system", "description: x", "status: live")).Errors);
        Assert.Equal(["a system doc belongs in architecture/"],
            DocCheck.Check("knowledge/billing.md", Doc("type: system", "description: x", "status: live")).Errors);
    }
}
