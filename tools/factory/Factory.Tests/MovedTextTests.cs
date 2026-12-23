using Factory.Cli.Backlog;
using Factory.Cli.Footprints;
using Factory.Cli.Work;

namespace Factory.Tests;

/// <summary>Old numbers and links in texts that change boards, either way.</summary>
public sealed class MovedTextTests
{
    static readonly Dictionary<string, string> Numbers = new(StringComparer.OrdinalIgnoreCase)
        { ["TASK-1"] = "TASK-2", ["TASK-2"] = "TASK-3", ["TASK-2.1"] = "TASK-3.1", ["decision-1"] = "decision-7" };

    [Theory]
    [InlineData("TASK-1, then TASK-2.", "TASK-2, then TASK-3.")] // one pass: an old number may be another's new one
    [InlineData("TASK-2.1/TASK-1 (task-1) Decision-1", "TASK-3.1/TASK-2 (task-2) Decision-7")]
    [InlineData("TASK-12 TASK-1.4 MYTASK-1 TASK-1-x decision-11", "TASK-12 TASK-1.4 MYTASK-1 TASK-1-x decision-11")]
    [InlineData("branch build/task-1 https://x.io/TASK-1", "branch build/task-1 https://x.io/TASK-1")]
    [InlineData("[TASK-1](https://x.io/TASK-1)", "[TASK-2](https://x.io/TASK-1)")]
    public void Mentions_of_moved_items_get_their_new_number(string old, string now) => Assert.Equal(now, new MovedText(Numbers).Apply(old, "a.md", "a.md"));

    [Fact]
    public void Links_lead_to_the_new_place_or_say_where_it_is()
    {
        var text = new MovedText(Numbers, p => p == "backlog/decisions/decision-1 - T.md" ? new("backlog/decisions/decision-7 - pilot-T.md", "decision-7")
            : p == "src/main.c" ? new(null, null, "`src/main.c` in pilot") : null);

        Assert.Equal("[decision-7](../../../backlog/decisions/decision-7%20-%20pilot-T.md#why \"t\") [x](y.md)",
            text.Apply("[decision-1](../backlog/decisions/decision-1%20-%20T.md#why \"t\") [x](y.md)", "openspec/a.md", "targets/pilot/openspec/a.md"));
        Assert.Equal("main (`src/main.c` in pilot)", text.Apply("[main](<../src/main.c>)", "openspec/a.md", "openspec/a.md"));
        Assert.Equal("`backlog/decisions/decision-7 - pilot-T.md`", text.Apply("`backlog/decisions/decision-1 - T.md`", "a.md", "a.md"));
        Assert.Equal("backlog/decisions/decision-7 - pilot-T.md", text.Field("backlog/decisions/decision-1 - T.md"));
        Assert.Equal("TASK-2", text.Field("TASK-1"));
        Assert.Equal("src/main.c", text.Field("src/main.c"));
    }

    [Fact]
    public void A_decision_is_taken_apart_with_or_without_markers_and_loses_nothing()
    {
        Assert.Equal(new DecisionText("a\n\n## Not a section\n\nb", "c", "", ""),
            DecisionText.Of("## Context\n\n<!-- SECTION:CONTEXT:BEGIN -->\na\n\n## Not a section\n\nb\n<!-- SECTION:CONTEXT:END -->\n\n## Decision\n\n<!-- SECTION:DECISION:BEGIN -->\nc\n<!-- SECTION:DECISION:END -->\n"));
        Assert.Equal(new DecisionText("a", "b", "c\n\nintro\n\n## Notes\n\nd", "e"),
            DecisionText.Of("intro\n\n## Context\n\na\n\n## Decision\nb\n\n## Consequences\n\nc\n\n## Notes\n\nd\n\n## Alternatives\n\ne\n"));
    }

    [Fact]
    public void An_archived_change_keeps_the_old_number_and_index_reads_the_new_one()
    {
        string[][] record = [["pilot", "decision-1", "decision-7"], ["shop", "decision-1", "decision-9"]];
        var related = new Dictionary<string, IReadOnlyList<RelatedEntry>>(StringComparer.OrdinalIgnoreCase)
            { ["decision-1"] = [], ["decision-7"] = [new("change:old")], ["decision-9"] = [] };
        IReadOnlyList<string>? Now(string? repo) => DecisionLinks.Renumbered(new("old", repo, ["decision-1"]), related, record).Decisions;

        Assert.Equal(["decision-7"], Now("pilot"));
        Assert.Equal(["decision-9"], Now("shop"));
        Assert.Equal(["decision-1"], Now(null));
        Assert.Equal(["decision-1"], Now("api"));
    }

    [Fact]
    public void Numbers_written_before_any_of_several_moves_resolve()
    {
        // Out, in and out again; within a move one decision's new number is another's old one.
        string[][] record = [["# pilot to none"], ["pilot", "decision-1", "decision-2"], ["pilot", "decision-2", "decision-3"],
            ["# shop to none"], ["shop", "decision-1", "decision-4"],
            ["# pilot to full"], ["pilot", "decision-2", "decision-1"], ["pilot", "decision-3", "decision-2"],
            ["# pilot to none"], ["pilot", "decision-1", "decision-5"], ["pilot", "decision-2", "decision-6"]];

        Assert.Equal(["decision-5", "decision-1"], OldNumbers.Now(record, "pilot", "decision-1"));
        Assert.Equal(["decision-6", "decision-5", "decision-2"], OldNumbers.Now(record, "pilot", "decision-2"));
        Assert.Equal(["decision-6", "decision-3"], OldNumbers.Now(record, "pilot", "decision-3"));
        Assert.Equal(["decision-5"], OldNumbers.Now(record, "pilot", "decision-5"));
        Assert.Equal(["decision-4", "decision-1"], OldNumbers.Now(record, "shop", "decision-1"));
    }
}
