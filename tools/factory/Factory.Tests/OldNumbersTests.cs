using Factory.Cli.Backlog;
using Factory.Cli.Footprints;
using Factory.Cli.Work;

namespace Factory.Tests;

/// <summary>What the numbers in .factory/renumbered, from moves that recreated tasks and decisions, mean now.</summary>
public sealed class OldNumbersTests
{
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
