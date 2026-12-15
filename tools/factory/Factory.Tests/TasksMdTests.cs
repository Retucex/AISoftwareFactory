using System.Text.RegularExpressions;
using Factory.Cli;

namespace Factory.Tests;

// End to end: the real binary on throwaway boards and stores.
public class TasksMdTests
{
    // OpenSpec's own task-line pattern (dist/utils/task-progress.js, the pinned
    // release): what `openspec list` and archive count. Only x/X is done.
    static readonly Regex OpenSpecTaskLine = new(@"^\s*(?:[-*+]|\d{1,9}[.)])\s*\[(?:\s*([^\]\s]?)\s*\](?![([])|\s+\])\s*(.*)", RegexOptions.Multiline);

    static (int Done, int Total) OpenSpecCount(string tasksMd)
    {
        var lines = tasksMd.Split('\n').Select(l => OpenSpecTaskLine.Match(l)).Where(m => m.Success).ToList();
        return (lines.Count(m => m.Groups[1].Value is "x" or "X"), lines.Count);
    }

    static string Task(string id, string status, string labels, int? ordinal = null, string title = "") =>
        $"---\nid: {id}\ntitle: {(title.Length > 0 ? title : $"Slice {id}")}\nstatus: {status}\nlabels: {labels}\ndependencies: []\n"
        + (ordinal is { } o ? $"ordinal: {o}\n" : "") + "---\n";

    static FactoryRun Workspace()
    {
        var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        f.Write("backlog/config.yml", "default_status: \"To Do\"\nstatuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        return f;
    }

    [Fact]
    public void Writes_one_checkbox_per_labelled_task_in_ordinal_order_in_the_targets_store()
    {
        using var f = Workspace();
        f.Write("targets/pilot/openspec/changes/add-imu/proposal.md", "## Why\n");
        f.Write("backlog/tasks/t-1 - a.md", Task("T-1", "Done", "[pilot, add-imu]", 3000));
        f.Write("backlog/tasks/t-2 - b.md", Task("T-2", "In Progress", "[add-imu]", 1000, "'Wire the ''IMU'' bus'"));
        f.Write("backlog/tasks/t-10 - c.md", Task("T-10", "To Do", "[ADD-IMU]"));             // no ordinal: last
        f.Write("backlog/tasks/t-3 - d.md", Task("T-3", "Done", "[other-change]", 500));      // not this change
        f.Write("backlog/completed/t-4 - e.md", Task("T-4", "Done", "[add-imu]", 2000));      // moved by backlog cleanup
        f.Write("backlog/archive/tasks/t-5 - f.md", Task("T-5", "To Do", "[add-imu]", 100));  // dropped: not listed

        var r = f.Run("tasks-md", "add-imu");

        Assert.Equal(0, r.ExitCode);
        var path = Path.Combine(f.Workspace, "targets", "pilot", "openspec", "changes", "add-imu", "tasks.md");
        // The workspace comes from the cwd, which the OS gives with links resolved (macOS temp is under a link).
        Assert.Contains("Wrote " + Paths.Real(path) + " (4 tasks, 2 done)", r.Stdout);
        var text = File.ReadAllText(path);
        var tasks = text.Split('\n').Where(l => l.StartsWith("- [")).ToList();
        Assert.Equal([
            "- [ ] T-2 Wire the 'IMU' bus",
            "- [x] T-4 Slice T-4",
            "- [x] T-1 Slice T-1",
            "- [ ] T-10 Slice T-10",
        ], tasks);
        Assert.Equal((2, 4), OpenSpecCount(text)); // the comment and heading count as nothing
    }

    [Fact]
    public void Replaces_a_hand_written_file_whole_and_a_second_run_changes_nothing()
    {
        using var f = Workspace();
        var path = f.Write("openspec/changes/fix-it/tasks.md", "## 1. Old\n\n- [x] 1.1 hand-written\n- [ ] 1.2 another\n");
        f.Write("backlog/tasks/t-1 - a.md", Task("T-1", "To Do", "[fix-it]"));

        Assert.Equal(0, f.Run("tasks-md", "fix-it").ExitCode);
        var first = File.ReadAllText(path);
        Assert.DoesNotContain("hand-written", first);
        Assert.Equal((0, 1), OpenSpecCount(first));
        var stamp = File.GetLastWriteTimeUtc(path);

        var again = f.Run("tasks-md", "fix-it");

        Assert.Equal(0, again.ExitCode);
        Assert.Contains("up to date (1 tasks, 0 done)", again.Stdout);
        Assert.Equal(first, File.ReadAllText(path));
        Assert.Equal(stamp, File.GetLastWriteTimeUtc(path));
    }

    [Fact]
    public void Refuses_when_no_task_is_labelled_and_leaves_the_file()
    {
        using var f = Workspace();
        var path = f.Write("openspec/changes/fix-it/tasks.md", "- [ ] hand-written\n");

        var r = f.Run("tasks-md", "fix-it");

        Assert.Equal(1, r.ExitCode);
        Assert.Contains("no task", r.Stderr);
        Assert.Equal("- [ ] hand-written\n", File.ReadAllText(path));
    }

    [Fact]
    public void A_change_in_two_stores_needs_repo()
    {
        using var f = Workspace();
        f.Write("targets/a/openspec/changes/same/proposal.md", "");
        f.Write("targets/b/openspec/changes/same/proposal.md", "");
        f.Write("backlog/tasks/t-1 - a.md", Task("T-1", "Done", "[same]"));

        var ambiguous = f.Run("tasks-md", "same");
        Assert.Equal(1, ambiguous.ExitCode);
        Assert.Contains("pass --repo", ambiguous.Stderr);

        var r = f.Run("tasks-md", "--repo", "b", "same");
        Assert.Equal(0, r.ExitCode);
        Assert.True(File.Exists(Path.Combine(f.Workspace, "targets/b/openspec/changes/same/tasks.md")));
        Assert.False(File.Exists(Path.Combine(f.Workspace, "targets/a/openspec/changes/same/tasks.md")));
    }

    [Theory]
    [InlineData(new[] { "tasks-md" }, "usage")]
    [InlineData(new[] { "tasks-md", "missing" }, "no OpenSpec change missing")]
    [InlineData(new[] { "tasks-md", "../x" }, "not a change name")]
    [InlineData(new[] { "tasks-md", "--repo", "..", "x" }, "not a repo name")]
    public void Reports_bad_input(string[] args, string message)
    {
        using var f = Workspace();
        var r = f.Run(args);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains(message, r.Stderr);
    }
}
