using Factory.Cli.Backlog;

namespace Factory.Tests;

public class BoardTests
{
    [Fact]
    public void Reads_a_task_as_Backlog_md_writes_it()
    {
        var t = Board.ReadTask("""
            ---
            id: TASK-42
            title: >-
              factory next: list resume candidates, in progress first, then ready by
              priority
            status: In Progress
            labels:
              - build
              - 'cli'
            dependencies: [TASK-1, "TASK-6.7"]
            priority: high
            ordinal: 2000
            updated_date: '2026-12-12T20:00:00Z'
            ---

            ## Acceptance Criteria
            <!-- AC:BEGIN -->
            - [x] #1 one
            - [ ] #2 two
            - [X] #3 three
            <!-- AC:END -->

            ## Implementation Notes

            <!-- SECTION:NOTES:BEGIN -->
            2026-12-10: started. Next step: write the parser.

            2026-12-11: parser written, then
            tests.
            <!-- SECTION:NOTES:END -->
            """)!;
        Assert.Equal("factory next: list resume candidates, in progress first, then ready by priority", t.Title);
        Assert.Equal(["build", "cli"], t.Labels);
        Assert.Equal(["TASK-1", "TASK-6.7"], t.Dependencies);
        Assert.Equal((2, 3), (t.AcDone, t.AcTotal));
        Assert.Equal((2000, 0), (t.Ordinal, t.PriorityRank));
        Assert.Equal("2026-12-10: started. Next step: write the parser.", t.Note);
    }

    [Theory]
    [InlineData("a\n\nb next: c\n\nd", "b next: c")]
    [InlineData("a\n\nb\nc", "b c")]
    [InlineData("checks next-step patterns", "checks next-step patterns")] // not a next step, but the last paragraph
    [InlineData("a, the next step is b\n\nc uses next-step words", "a, the next step is b")]
    [InlineData("", "")]
    public void Picks_the_note_to_resume_from(string notes, string expected) => Assert.Equal(expected, Board.LatestNote(notes));

    [Theory]
    [InlineData("title: 'Build: the ''continue'' bench'", "Build: the 'continue' bench")]
    [InlineData("title: \"say \\\"hi\\\"\"", "say \"hi\"")]
    [InlineData("title: plain # not a comment in a title", "plain # not a comment in a title")]
    public void Unquotes_titles(string line, string expected) =>
        Assert.Equal(expected, Board.ReadTask($"---\nid: X-1\n{line}\n---\n")!.Title);

    [Theory]
    [InlineData("---\nid: X-1\ntitle: a\n---\nid: X-2\n\n---\n\nmore\n", "X-1")] // a rule in the body
    [InlineData("---\r\nid: X-1\r\n--- \r\nid: X-2\r\n", "X-1")] // Windows line ends, a space after the fence
    [InlineData("---\nid: X-1\n--- not a fence\n----\nid: X-2\n---\n", "X-2")] // lines that only start like one
    [InlineData("---\nid: X-1\n---", "X-1")]
    [InlineData("---\nid: X-1\n", "X-1")] // never closed
    public void Frontmatter_ends_at_its_closing_fence(string text, string id) => Assert.Equal(id, Board.ReadTask(text)!.Id);

    [Fact]
    public void A_file_without_an_id_is_not_a_task() => Assert.Null(Board.ReadTask("---\ntitle: x\n---\n"));
}

// End to end: the real binary on throwaway boards.
public class NextCommandTests
{
    static string Task(string id, string status, string priority = "", string deps = "[]", string labels = "[]",
        int ordinal = 1000, string updated = "2026-12-01T00:00:00Z", string notes = "") =>
        $"---\nid: {id}\ntitle: Task {id}\nstatus: {status}\nlabels: {labels}\ndependencies: {deps}\n"
        + (priority.Length > 0 ? $"priority: {priority}\n" : "") + $"ordinal: {ordinal}\nupdated_date: '{updated}'\n---\n"
        + (notes.Length > 0 ? $"\n## Implementation Notes\n\n<!-- SECTION:NOTES:BEGIN -->\n{notes}\n<!-- SECTION:NOTES:END -->\n" : "");

    static FactoryRun Board(params (string Id, string Text)[] tasks)
    {
        var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        f.Write("backlog/config.yml", "project_name: \"t\"\ndefault_status: \"To Do\"\nstatuses: [\"To Do\", \"In Progress\", \"Review\", \"Done\"]\n");
        foreach (var (id, text) in tasks) f.Write($"backlog/tasks/{id.ToLowerInvariant()} - x.md", text);
        return f;
    }

    [Fact]
    public void Lists_work_in_progress_then_ready_tasks_by_priority()
    {
        using var f = Board(
            ("T-1", Task("T-1", "Done")),
            ("T-2", Task("T-2", "In Progress", "medium", notes: "2026-12-10: Next step: the timeout test.")),
            ("T-3", Task("T-3", "To Do", "high", ordinal: 3000)),
            ("T-4", Task("T-4", "To Do", "low", deps: "[T-1]")),
            ("T-5", Task("T-5", "To Do", "high", deps: "[T-2]")),         // blocked by work in progress
            ("T-6", Task("T-6", "To Do", "high", ordinal: 500)),          // high, earlier ordinal: before T-3
            ("T-7", Task("T-7", "Review", "high", deps: "[T-3]")),        // a custom status counts as in progress
            ("T-8", Task("T-8", "To Do", deps: "[T-99]")),                // T-99 is archived: not blocking
            ("T-10", Task("T-10", "To Do", "high", ordinal: 500)));       // same rank as T-6: by id, 6 before 10

        var r = f.Run("next");

        Assert.Equal(0, r.ExitCode);
        var lines = r.Stdout.Split('\n');
        Assert.Equal("In progress (2): resume one of these first", lines[0]);
        Assert.StartsWith("  T-2 ", lines[1]);
        Assert.Equal("      note: 2026-12-10: Next step: the timeout test.", lines[2]);
        Assert.StartsWith("  T-7 ", lines[3]); // blocked: last
        Assert.Equal("      waits on: T-3 (not Done)", lines[4]);
        Assert.Equal("Ready to start, by priority (5)", lines[6]);
        Assert.Equal(["T-6", "T-10", "T-3", "T-4", "T-8"], lines[7..12].Select(l => l.Trim().Split(' ')[0]));
        Assert.DoesNotContain("T-5 ", r.Stdout);
    }

    [Fact]
    public void Filters_by_label_and_limits_the_ready_list()
    {
        using var f = Board(
            ("A-1", Task("A-1", "To Do", "high", labels: "[api]")),
            ("A-2", Task("A-2", "To Do", "low", labels: "[web]")),
            ("A-3", Task("A-3", "To Do", "low", labels: "[api, web]")));

        var r = f.Run("next", "--label", "api", "--limit", "1");

        Assert.Contains("In progress labelled api: none", r.Stdout);
        Assert.Contains("Ready to start labelled api, by priority (2, first 1)", r.Stdout);
        Assert.Contains("  A-1 ", r.Stdout);
        Assert.DoesNotContain("A-3", r.Stdout);
    }

    [Fact]
    public void Lists_changes_ready_to_archive_and_changes_with_no_slices()
    {
        using var f = Board(
            ("T-1", Task("T-1", "Done", labels: "[login]")),
            ("T-2", Task("T-2", "done", labels: "[Login]")),
            ("T-3", Task("T-3", "Done", labels: "[billing]")),
            ("T-4", Task("T-4", "In Progress", labels: "[billing]")),
            ("T-5", Task("T-5", "Done", labels: "[pay, shop]")),
            ("T-6", Task("T-6", "Done", labels: "[old]")));
        foreach (var c in new[] { "login", "billing", "search", "archive/2026-12-01-old" })
            f.Write($"openspec/changes/{c}/proposal.md", "## Why\n");
        foreach (var c in new[] { "pay", "cart" }) f.Write($"targets/shop/openspec/changes/{c}/proposal.md", "## Why\n");

        var r = f.Run("next");

        Assert.Equal(0, r.ExitCode);
        Assert.Contains("""
            Changes ready to archive, all slices Done (2)
              login: factory tasks-md login, openspec archive login, then factory relink login
              pay: factory tasks-md pay --repo shop, openspec archive pay --store shop, then factory relink pay --repo shop

            Changes with no slices yet (2)
              search
              cart  [shop]

            Details:
            """, r.Stdout);

        // --label: a repo's own changes, or the change it names.
        var shop = f.Run("next", "--label", "shop").Stdout;
        Assert.Contains("Changes ready to archive labelled shop, all slices Done (1)\n  pay:", shop);
        Assert.Contains("Changes with no slices yet labelled shop (1)\n  cart", shop);
        Assert.Contains("(1)\n  search\n", f.Run("next", "--label", "search").Stdout);
    }

    [Fact]
    public void Leaves_out_the_change_sections_when_every_change_has_an_open_slice()
    {
        using var f = Board(("T-1", Task("T-1", "In Progress", labels: "[login]")));
        f.Write("openspec/changes/login/proposal.md", "## Why\n");
        Assert.DoesNotContain("Changes ", f.Run("next").Stdout);
    }

    [Fact]
    public void Refuses_bad_options_and_a_workspace_without_a_board()
    {
        using var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        Assert.Equal("factory: next: no backlog/config.yml; is this a workspace with a board?\n", f.Run("next").Stderr);
        Assert.Equal("factory: next: --limit must be a whole number of at least 1, not 0\n", f.Run("next", "--limit", "0").Stderr);
        Assert.Equal("factory: next: unknown option --x\n", f.Run("next", "--x").Stderr);
    }
}
