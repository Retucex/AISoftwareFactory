using Factory.Cli.Okf;

namespace Factory.Tests;

// The frontmatter reader: the flat subset docs/conventions.md allows.
public class FrontmatterTests
{
    [Theory]
    [InlineData("description: plain", "plain")]
    [InlineData("description: text # comment", "text")]
    [InlineData("description: a#b", "a#b")]
    [InlineData("description: \"quoted # kept\" after", "quoted # kept")]
    [InlineData("description: 'single'", "single")]
    [InlineData("description: \"never closed", "never closed")]
    [InlineData("description:    padded   ", "padded")]
    [InlineData("description:tight", "tight")]
    public void Reads_a_scalar(string line, string expected) =>
        Assert.Equal(expected, Frontmatter.Parse($"---\n{line}\n---\n").Get("description"));

    [Fact]
    public void Handles_crlf_and_spaced_fences()
    {
        var fm = Frontmatter.Parse("---  \r\ntype: idea\r\n---\r\n");
        Assert.Equal((FrontmatterState.Closed, "idea"), (fm.State, fm.Get("type")));
    }

    [Fact]
    public void A_byte_order_mark_is_not_a_fence() =>
        Assert.Equal(FrontmatterState.Missing, Frontmatter.Parse("﻿---\ntype: idea\n---\n").State);

    [Fact]
    public void Keeps_key_order_and_reads_only_the_first_block()
    {
        var fm = Frontmatter.Parse("---\nb: 1\na: 2\n# note\n\n---\nc: 3\n---\n");
        Assert.Equal(["b", "a"], fm.Keys);
        Assert.Empty(fm.Errors);
    }

    [Theory]
    [InlineData("  indented: first", "indented line before any key:   indented: first")]
    [InlineData("not a key line", "cannot parse frontmatter line: not a key line")]
    [InlineData("tags:\n  plain text", "cannot parse line under tags:   plain text")]
    [InlineData("tags:\n  -", "nested map under tags (only sources may nest)")]
    [InlineData("tags:\n  - b: c", "nested map under tags (only sources may nest)")]
    public void Reports_lines_outside_the_subset(string body, string expected) =>
        Assert.Equal([expected], Frontmatter.Parse($"---\n{body}\n---\n").Errors);

    [Fact]
    public void Reads_the_resource_of_each_source()
    {
        var fm = Frontmatter.Parse("---\nsources:\n  - title: one\n    resource: a.md # note\n  - resource: \"b c.md\"\n"
            + "  - title: none\n    resource:\n  - title: url\n    resource: https://example.com/x#y\nresource: not-a-source.md\n---\n");
        Assert.Equal(["a.md", "b c.md", "https://example.com/x#y"], fm.SourceResources);
        Assert.Equal("not-a-source.md", fm.Get("resource"));
        Assert.Empty(fm.Errors);
    }

    [Theory]
    [InlineData("tags:\n  - a\n  - b")]
    [InlineData("sources:\n  - title: t\n    resource: r")]
    [InlineData("tags: |\n  anything: goes")]
    public void Accepts_lists_sources_and_skips_block_bodies(string body)
    {
        var errors = Frontmatter.Parse($"---\n{body}\n---\n").Errors;
        Assert.All(errors, e => Assert.Contains("block scalar", e));
    }
}
