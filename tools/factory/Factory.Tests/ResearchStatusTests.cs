using Factory.Cli.Okf;
using static Factory.Tests.FactoryRun;

namespace Factory.Tests;

public class ResearchStatusTests
{
    static readonly DateOnly Today = new(2026, 12, 14);
    const string A = "knowledge/research/a.md";

    static ResearchNote Note(string status = "draft", string stale = "2027-03-01", string superseded = "", params string[] tasks) =>
        new(A, status, stale, superseded, tasks);

    static Citer Decision(string id, string status) => new(id, status, true, [A]);
    static Citer Task(string id, string status, bool cites = true) => new(id, status, false, cites ? [A] : []);

    static List<string> Warn(ResearchNote n, params Citer[] cs) =>
        ResearchStatus.Warnings([n], cs, "Done", Today, p => p == "knowledge/research/b.md");

    [Fact]
    public void A_draft_with_every_citing_decision_accepted_looks_stable() =>
        Assert.Equal([$"{A}: looks stable: every decision citing it is accepted (decision-2, decision-10); set status: stable"],
            Warn(Note(), Decision("decision-10", "accepted"), Decision("decision-2", "accepted"), Task("TASK-1", "To Do")));

    [Fact]
    public void A_proposed_decision_keeps_it_a_draft_and_open_tasks_are_not_consulted() =>
        Assert.Empty(Warn(Note(), Decision("decision-1", "accepted"), Decision("decision-2", "proposed"), Task("TASK-1", "Done")));

    [Fact]
    public void Rejected_and_superseded_decisions_no_longer_count() =>
        Assert.Equal([$"{A}: looks stable: every decision citing it is accepted (decision-1); set status: stable"],
            Warn(Note(), Decision("decision-1", "accepted"), Decision("decision-2", "rejected"), Decision("decision-3", "superseded")));

    [Fact]
    public void With_no_decisions_every_citing_task_done_looks_stable() =>
        Assert.Equal([$"{A}: looks stable: every task citing it is Done (TASK-2, TASK-10); set status: stable"],
            Warn(Note(tasks: "TASK-10"), Task("TASK-2", "Done"), Task("TASK-10", "Done", cites: false)));

    [Fact]
    public void An_open_task_keeps_it_a_draft() =>
        Assert.Empty(Warn(Note(tasks: "TASK-3"), Task("TASK-2", "Done"), Task("TASK-3", "In Progress", cites: false)));

    [Fact]
    public void A_note_nothing_cites_is_left_alone() => Assert.Empty(Warn(Note()));

    [Fact]
    public void A_stable_note_is_not_checked_against_its_citers() =>
        Assert.Empty(Warn(Note("stable"), Decision("decision-1", "proposed")));

    [Theory]
    [InlineData("2026-12-13", "past stale_after (2026-12-13): re-check its findings, then move the date or deprecate it")]
    [InlineData("", "no stale_after: set the date its findings need re-checking")]
    public void Flags_findings_due_a_recheck(string stale, string message) =>
        Assert.Equal([$"{A}: {message}"], Warn(Note("stable", stale)));

    [Fact]
    public void Due_today_is_not_yet_past() => Assert.Empty(Warn(Note("stable", "2026-12-14")));

    [Theory]
    [InlineData("", "deprecated with no superseded_by: its replacement research is not done yet")]
    [InlineData("c.md", "superseded_by names c.md, which does not exist")]
    public void Flags_a_deprecated_note_without_a_replacement(string superseded, string message) =>
        Assert.Equal([$"{A}: {message}"], Warn(Note("deprecated", "", superseded)));

    [Fact]
    public void A_deprecated_note_with_its_replacement_is_quiet_even_when_stale() =>
        Assert.Empty(Warn(Note("deprecated", "2020-01-01", "b.md")));

    [Fact]
    public void Superseded_by_on_a_live_note_is_flagged() =>
        Assert.Equal([$"{A}: has superseded_by but its status is stable: set status: deprecated, or remove the key"],
            Warn(Note("stable", superseded: "b.md")));

    [Theory]
    [InlineData("b.md", "knowledge/research/b.md")]
    [InlineData("./b.md", "knowledge/research/b.md")]
    [InlineData("../ideas/x.md", "knowledge/ideas/x.md")]
    public void Resolves_superseded_by_from_the_note(string target, string expected) =>
        Assert.Equal(expected, ResearchStatus.Resolve(A, target));

    [Fact]
    public void Finds_cited_notes_as_paths_links_and_references()
    {
        var notes = new HashSet<string> { A, "knowledge/research/a-b.md", "knowledge/research/c.md" };
        var text = "See knowledge/research/a.md and [x](../../knowledge/research/a-b.md).\nrefs:\n  - knowledge/research/c\n"
            + "Not knowledge/research/missing.md, nor knowledge/research/a-bc.md.";
        Assert.Equal([A, "knowledge/research/a-b.md", "knowledge/research/c.md"], ResearchStatus.Cited(text, notes));
    }
}

// End to end: the real binary on a workspace with a board and decisions.
public class ResearchStatusCommandTests
{
    static FactoryRun Workspace()
    {
        var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        f.Write("backlog/config.yml", "project_name: \"t\"\ndefault_status: \"To Do\"\nstatuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        f.Write("backlog/decisions/decision-1 - x.md",
            "---\nid: decision-1\ntitle: x\nstatus: accepted\n---\n## Context\n\nFrom knowledge/research/settled.md.\n");
        f.Write("backlog/tasks/task-1 - x.md", "---\nid: TASK-1\ntitle: x\nstatus: Done\n---\n\nSee knowledge/research/done-work.md.\n");
        f.Write("knowledge/research/settled.md", Doc("type: research", "description: x.", "status: draft", "stale_after: 2099-01-01"));
        f.Write("knowledge/research/done-work.md", Doc("type: research", "description: x.", "status: draft", "stale_after: 2000-01-01"));
        f.Write("knowledge/research/old.md", Doc("type: research", "description: x.", "status: deprecated", "superseded_by:"));
        return f;
    }

    [Fact]
    public void Index_warns_without_failing_check()
    {
        using var f = Workspace();
        f.Run("index");
        var r = f.Run("index", "--check");
        Assert.Equal(0, r.ExitCode);
        Assert.Equal([
            "  warn  research: knowledge/research/done-work.md: past stale_after (2000-01-01): re-check its findings, then move the date or deprecate it",
            "  warn  research: knowledge/research/done-work.md: looks stable: every task citing it is Done (TASK-1); set status: stable",
            "  warn  research: knowledge/research/old.md: deprecated with no superseded_by: its replacement research is not done yet",
            "  warn  research: knowledge/research/settled.md: looks stable: every decision citing it is accepted (decision-1); set status: stable",
        ], r.Stdout.Split('\n').Where(l => l.Contains("research:")));
    }

    [Fact]
    public void Next_counts_the_warnings()
    {
        using var f = Workspace();
        var r = f.Run("next");
        Assert.Contains("\nResearch notes: 4 status warning(s); factory index lists them.\n\nDetails:", r.Stdout);
    }

    [Fact]
    public void Next_says_nothing_when_notes_are_in_order()
    {
        using var f = new FactoryRun();
        f.Write("backlog/config.yml", "project_name: \"t\"\n");
        f.Write("knowledge/research/a.md", Doc("type: research", "description: x.", "status: stable", "stale_after: 2099-01-01"));
        Assert.DoesNotContain("Research notes", f.Run("next").Stdout);
    }
}
