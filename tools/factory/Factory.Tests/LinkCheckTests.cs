using Factory.Cli.Backlog;
using static Factory.Cli.Backlog.LinkCheck;

namespace Factory.Tests;

public class LinkCheckTests
{
    static TaskRow T(string id, string status, params string[] labels) => new(id, status, labels);

    static List<string> Check(TaskRow[] tasks, ChangeRow[] changes, string[]? configured = null, string[]? repos = null, string[]? unreachable = null) =>
        LinkCheck.Check(tasks, "Done", changes, configured ?? [], repos ?? [], unreachable ?? []);

    [Fact]
    public void A_clean_board_has_no_drift()
    {
        var problems = Check(
            [T("T-1", "Done", "add-imu", "pilot", "ready-for-agent"), T("T-2", "To Do", "fix-bus", "build"), T("T-3", "Done", "old-one")],
            [new("add-imu", false), new("fix-bus", false), new("old-one", true)],
            configured: ["build"], repos: ["pilot"]);
        Assert.Empty(problems);
    }

    [Fact]
    public void Reports_a_label_that_names_no_change_with_the_nearest_change()
    {
        var problems = Check(
            [T("T-1", "To Do", "add-imu"), T("T-2", "To Do", "add-imus"), T("T-3", "Done", "add-imus"), T("T-4", "To Do", "renamed-away")],
            [new("add-imu", false)]);
        Assert.Equal([
            "label add-imus on T-2, T-3 names no OpenSpec change, repo or configured label (did you mean add-imu?)",
            "label renamed-away on T-4 names no OpenSpec change, repo or configured label",
        ], problems);
    }

    [Fact]
    public void Reports_an_archived_change_with_open_slices()
    {
        var problems = Check(
            [T("T-1", "Done", "old-one"), T("T-10", "In Progress", "old-one"), T("T-2", "To Do", "old-one")],
            [new("old-one", true)]);
        Assert.Equal(["change old-one is archived but T-2, T-10 labelled with it are not Done"], problems);
    }

    [Fact]
    public void A_name_both_active_and_archived_is_active()
    {
        Assert.Empty(Check([T("T-1", "To Do", "again")], [new("again", true), new("again", false)]));
    }

    [Fact]
    public void Skips_tasks_of_a_repo_whose_store_the_workspace_cannot_read()
    {
        Assert.Empty(Check([T("T-1", "To Do", "web", "some-change")], [], repos: ["web"], unreachable: ["web"]));
    }

    [Fact]
    public void Parses_the_tools_json()
    {
        var tasks = ParseTasks("""
            {"schemaVersion":1,"kind":"task-list","tasks":[
              {"id":"T-1","status":"Done","archived":false,"labels":["a","b"]},
              {"id":"T-2","status":"To Do","archived":true,"labels":["c"]},
              {"id":"T-3","status":"To Do","labels":[]}]}
            """);
        Assert.Equal(["T-1", "T-3"], tasks.Select(t => t.Id));
        Assert.Equal(["a", "b"], tasks[0].Labels);

        var changes = ParseChanges("""
            {"changes":[{"name":"live-one","archived":false},{"name":"2026-12-01-old-one","archived":true}],"root":{}}
            """);
        Assert.Equal([new ChangeRow("live-one", false), new ChangeRow("old-one", true)], changes);
        Assert.Throws<Factory.Cli.FactoryException>(() => ParseChanges("not json"));
    }
}

// End to end: factory index with stand-in backlog and openspec on PATH.
public class IndexLinksTests
{
    static FactoryRun Workspace(string tasksJson)
    {
        var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        f.Write("backlog/config.yml", "statuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        f.Write("knowledge/repos/pilot.md", FactoryRun.Doc("type: repo", "description: A repo.", "status: active", "footprint: none", "store: pilot"));
        f.Write("targets/pilot/openspec/changes/add-imu/proposal.md", "## Why\n");
        f.Write("tasks.json", tasksJson);
        f.Write("targets/pilot/changes.json",
            "{\"changes\":[{\"name\":\"add-imu\",\"archived\":false},{\"name\":\"2026-12-01-old-one\",\"archived\":true}]}");
        // Each stand-in answers from a file in the folder it runs in, as the real ones read their own store.
        f.Write("bin/backlog", """
            #!/bin/sh
            case "$1 $2" in
              "task list") cat tasks.json ;;
              "config get") [ "$3" = statuses ] && echo "To Do, In Progress, Done" || echo "" ;;
              *) exit 9 ;;
            esac
            """.Replace("\r\n", "\n"));
        f.Write("bin/openspec", "#!/bin/sh\ncat changes.json\n");
        if (!OperatingSystem.IsWindows())
            foreach (var tool in new[] { "backlog", "openspec" })
                File.SetUnixFileMode(Path.Combine(f.Workspace, "bin", tool), (UnixFileMode)0b111_101_101);
        return f;
    }

    static RunResult Index(FactoryRun f, params string[] args) =>
        f.RunWith(f.Workspace, null, [("PATH", Path.Combine(f.Workspace, "bin") + ":/usr/bin:/bin")], ["index", .. args]);

    [Fact]
    public void Reports_drift_as_warnings_and_fails_check()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace("""
            {"tasks":[{"id":"T-1","status":"Done","labels":["add-imu","pilot"]},
                      {"id":"T-2","status":"To Do","labels":["add-imv"]},
                      {"id":"T-3","status":"In Progress","labels":["old-one"]}]}
            """);

        var r = Index(f);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  warn  links: label add-imv on T-2 names no OpenSpec change, repo or configured label (did you mean add-imu?)\n", r.Stdout);
        Assert.Contains("  warn  links: change old-one is archived but T-3 labelled with it is not Done\n", r.Stdout);

        var check = Index(f, "--check");
        Assert.Equal(1, check.ExitCode);
        Assert.Contains("  FAIL  links: change old-one", check.Stdout);
    }

    [Fact]
    public void A_clean_board_passes_check()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace("""{"tasks":[{"id":"T-1","status":"Done","labels":["add-imu"]},{"id":"T-2","status":"Done","labels":["old-one"]}]}""");
        Assert.Equal(0, Index(f).ExitCode); // writes the index
        var r = Index(f, "--check");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  ok    links: 2 task(s) and 2 change(s) agree\n", r.Stdout);
    }

    [Fact]
    public void Warns_and_passes_when_backlog_is_missing()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace("""{"tasks":[]}""");
        File.Delete(Path.Combine(f.Workspace, "bin", "backlog"));
        var r = Index(f);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("links: not checked, backlog is not on PATH", r.Stdout);
    }
}
