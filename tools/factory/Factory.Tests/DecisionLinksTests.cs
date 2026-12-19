using Factory.Cli.Backlog;
using Factory.Cli.Work;
using static Factory.Cli.Backlog.DecisionLinks;

namespace Factory.Tests;

public class DecisionLinksTests
{
    static Dictionary<string, IReadOnlyList<RelatedEntry>> Related(params (string Id, string[] Entries)[] decisions) =>
        decisions.ToDictionary(d => d.Id, d => (IReadOnlyList<RelatedEntry>)d.Entries.Select(e => new RelatedEntry(e)).ToList(),
            StringComparer.OrdinalIgnoreCase);

    [Theory]
    [InlineData("## Why\n\nx\n\n## What Changes\n\nDecisions: decision-14, decision-15.\n\n- a\n", "decision-14,decision-15")]
    [InlineData("## What Changes\nDecisions: none\n", "")]
    [InlineData("## What Changes\n\nDecisions: none. This change follows decision-3.\n", "")]
    [InlineData("## What Changes\n\nDecisions: decision-1. Also see decision-3.\n", "decision-1")]
    [InlineData("## What Changes\n\n**Decisions:** [decision-3](../x.md), `decision-4`\n", "decision-3,decision-4")]
    [InlineData("## What Changes\n\nThe approach is in decision-14.\n\nDecisions: decision-14\n", null)]
    [InlineData("## Why\n\nDecisions: decision-1\n", null)]
    public void Reads_the_line_that_opens_What_Changes(string proposal, string? ids) =>
        Assert.Equal(ids, ParseDecisionsLine(proposal) is { } l ? string.Join(',', l) : null);

    [Fact]
    public void Both_sides_named_is_clean_and_background_mentions_are_ignored()
    {
        // Background mention: decision-8 appears only outside the line, so nothing about it.
        Assert.Null(ParseDecisionsLine("## What Changes\n\nDecisions: decision-14\n\n## Impact\n\nSee decision-8.\n") is { } l && l.Contains("decision-8") ? "" : null);
        Assert.Empty(Check(
            Related(("decision-14", ["TASK-10", "change:referenced-stores"]), ("decision-8", ["TASK-1"])),
            [new("referenced-stores", null, ["decision-14"]), new("other", null, null)]));
    }

    [Fact]
    public void Decision_side_missing()
    {
        Assert.Equal(
            ["change referenced-stores builds decision-14 (its Decisions: line) but decision-14's Related list does not name change:referenced-stores"],
            Check(Related(("decision-14", ["TASK-10"])), [new("referenced-stores", null, ["decision-14"])]));
    }

    [Fact]
    public void Proposal_side_missing()
    {
        Assert.Equal(
            ["decision-14's Related list names change:referenced-stores but change referenced-stores (targets/pilot)'s Decisions: line does not name decision-14"],
            Check(Related(("decision-14", ["change:referenced-stores"])), [new("referenced-stores", "pilot", [])]));
    }

    [Fact]
    public void A_proposal_with_no_line_is_not_reported()
    {
        Assert.Empty(Check(Related(("decision-14", ["change:referenced-stores"])), [new("referenced-stores", null, null)]));
    }

    [Fact]
    public void No_such_decision()
    {
        Assert.Equal(["change x's Decisions: line names decision-99, which does not exist"],
            Check(Related(("decision-1", [])), [new("x", null, ["decision-99"])]));
    }

    [Fact]
    public void A_typo_in_a_change_name_dangles_and_free_text_is_not_checked()
    {
        var known = new HashSet<string>(["change:referenced-stores", "TASK-10", "doc:research/a", "spec:index"], StringComparer.OrdinalIgnoreCase);
        var related = Related(("decision-14", [
            "change:refrenced-stores", "change:referenced-stores", "TASK-10", "TASK-404", "the", "https://example.com", "pilot",
            "groma:pilot/imu", "knowledge/research/a.md", "knowledge/research/gone.md", "spec:index", "decision-2"]));
        related["decision-1"] = [new("Some research", "knowledge/research/missing.md"), new("Other", "https://x.y/knowledge/z.md")];
        Assert.Equal([
            "decision-1's Related list has Some research, which names nothing in the workspace",
            "decision-14's Related list has change:refrenced-stores, which names nothing in the workspace",
            "decision-14's Related list has TASK-404, which names nothing in the workspace",
            "decision-14's Related list has knowledge/research/gone.md, which names nothing in the workspace",
            "decision-14's Related list has decision-2, which names nothing in the workspace",
        ], Dangling(related, known.Contains));
    }
}

// End to end: factory index with stand-in backlog and openspec on PATH.
public class IndexDecisionLinksTests
{
    static FactoryRun Workspace(string related, string decisionsLine)
    {
        var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        f.Write("backlog/config.yml", "statuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        f.Write("openspec/changes/add-imu/proposal.md", $"## Why\n\nx\n\n## What Changes\n\n{decisionsLine}\n\n- a\n");
        f.Write("tasks.json", """{"tasks":[{"id":"T-1","status":"To Do","labels":["add-imu"]}]}""");
        f.Write("decisions.json", """{"decisions":[{"id":"decision-1","title":"Use the BNO055","status":"accepted"}]}""");
        f.Write("decision-1.json", "{\"decision\":{\"id\":\"decision-1\",\"content\":\"## Context\\n\\n### Related\\n\\n" + related + "\"}}");
        f.Write("changes.json", """{"changes":[{"name":"add-imu","archived":false}]}""");
        f.Write("bin/backlog", """
            #!/bin/sh
            case "$1 $2" in
              "task list") cat tasks.json ;;
              "decision list") cat decisions.json ;;
              "decision view") cat "$3.json" ;;
              "config get") [ "$3" = statuses ] && echo "To Do, In Progress, Done" || echo "" ;;
              *) exit 9 ;;
            esac
            """.Replace("\r\n", "\n"));
        f.Write("bin/openspec", """
            #!/bin/sh
            case "$1 $2" in
              "list --all") cat changes.json ;;
              "list --specs") echo '{"specs":[]}' ;;
              validate*) echo '{"items":[]}' ;;
              *) exit 9 ;;
            esac
            """.Replace("\r\n", "\n"));
        if (!OperatingSystem.IsWindows())
            foreach (var tool in new[] { "backlog", "openspec" })
                File.SetUnixFileMode(Path.Combine(f.Workspace, "bin", tool), (UnixFileMode)0b111_101_101);
        return f;
    }

    static RunResult Index(FactoryRun f, params string[] args) =>
        f.RunWith(f.Workspace, null, [("PATH", ToolFreePath.After(Path.Combine(f.Workspace, "bin")))], ["index", .. args]);

    [Fact]
    public void A_one_sided_link_fails_check()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace("- T-1: the slice\\n", "Decisions: decision-1");
        var r = Index(f, "--check");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("  FAIL  links: change add-imu builds decision-1 (its Decisions: line) but decision-1's Related list does not name change:add-imu\n", r.Stdout);
    }

    [Fact]
    public void A_dangling_change_entry_fails_check()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace("- change:add-imu\\n- change:add-imv\\n", "Decisions: decision-1");
        var r = Index(f, "--check");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("  FAIL  links: decision-1's Related list has change:add-imv, which names nothing in the workspace\n", r.Stdout);
        Assert.DoesNotContain("builds decision-1", r.Stdout);
    }

    [Fact]
    public void Both_sides_pass()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace("- change:add-imu\\n- T-1\\n", "Decisions: decision-1");
        Assert.Equal(0, Index(f).ExitCode);
        var r = Index(f, "--check");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  ok    links: 1 decision(s) and their changes name each other\n", r.Stdout);
    }
}
