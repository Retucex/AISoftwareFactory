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

    [Fact]
    public void Reports_an_active_change_whose_slices_are_all_done()
    {
        var messages = Finished(
            [T("T-1", "Done", "ready"), T("T-2", "done", "ready"), T("T-3", "Done", "open-one"), T("T-4", "In Progress", "open-one"),
             T("T-5", "Done", "old-one")],
            "Done",
            [new("ready", false), new("open-one", false), new("no-slices", false), new("old-one", true)]);
        Assert.Equal(["change ready has all 2 slice(s) Done: release it with factory tasks-md ready, openspec archive ready, then factory relink ready"], messages);
    }

    [Fact]
    public void Parses_validation_keeping_only_rejected_items_and_their_errors()
    {
        var items = ParseValidation("""
            {"items":[
              {"id":"motor","type":"spec","valid":false,"issues":[
                {"level":"WARNING","message":"Purpose section is too brief"},
                {"level":"ERROR","message":"Requirement must have at least one scenario"},
                {"level":"ERROR","message":"Second error"}]},
              {"id":"good","type":"change","valid":true,"issues":[]}],
             "summary":{}}
            """);
        Assert.Equal("motor", Assert.Single(items).Id);
        Assert.Equal(["Requirement must have at least one scenario", "Second error"], items[0].Errors);
        Assert.Throws<Factory.Cli.FactoryException>(() => ParseValidation("{}"));
    }

    [Fact]
    public void Names_each_rejected_item_with_its_store_and_first_error()
    {
        var messages = Invalid("targets/pilot", [
            new InvalidItem("spec", "motor", ["No scenario", "Other"]),
            new InvalidItem("change", "add-imu", ["Missing proposal"])]).ToList();
        Assert.Equal([
            "change add-imu in targets/pilot does not validate: Missing proposal",
            "spec motor in targets/pilot does not validate: No scenario (and 1 more error(s); run openspec validate motor --type spec there)",
        ], messages);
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
              "decision list") echo '{"decisions":[]}' ;;
              "config get") [ "$3" = statuses ] && echo "To Do, In Progress, Done" || echo "" ;;
              *) exit 9 ;;
            esac
            """.Replace("\r\n", "\n"));
        // validate exits 1 with JSON on stdout when an item fails, as the real one does.
        f.Write("bin/openspec", """
            #!/bin/sh
            case "$1" in
              list) [ "$2" = --specs ] && echo '{"specs":[]}' || cat changes.json ;;
              validate) if [ -f validate.json ]; then cat validate.json; exit 1; else echo '{"items":[]}'; fi ;;
              *) exit 9 ;;
            esac
            """.Replace("\r\n", "\n"));
        if (!OperatingSystem.IsWindows())
            foreach (var tool in new[] { "backlog", "openspec" })
                FactoryRun.MakeExecutable(Path.Combine(f.Workspace, "bin", tool));
        return f;
    }

    static RunResult Index(FactoryRun f, params string[] args) =>
        f.RunWith(f.Workspace, null, [("PATH", ToolFreePath.After(Path.Combine(f.Workspace, "bin")))], ["index", .. args]);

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
        Assert.Contains("  ok    openspec: 1 store(s) validate\n", r.Stdout);
        // add-imu's only slice is Done: reported, and --check still passes.
        Assert.Contains("  warn  openspec: change add-imu has all 1 slice(s) Done: release it with factory tasks-md add-imu, openspec archive add-imu, then factory relink add-imu\n", r.Stdout);
    }

    [Fact]
    public void Reports_a_store_that_does_not_validate_and_fails_check()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace("""{"tasks":[{"id":"T-1","status":"Done","labels":["add-imu"]}]}""");
        f.Write("targets/pilot/validate.json",
            """{"items":[{"id":"motor","type":"spec","valid":false,"issues":[{"level":"ERROR","message":"Requirement must have at least one scenario"}]}]}""");

        var r = Index(f);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  warn  openspec: spec motor in targets/pilot does not validate: Requirement must have at least one scenario\n", r.Stdout);

        var check = Index(f, "--check");
        Assert.Equal(1, check.ExitCode);
        Assert.Contains("  FAIL  openspec: spec motor in targets/pilot", check.Stdout);
    }

    // Each scenario of the index spec's "Tasks with no acceptance criteria reported".
    [Fact]
    public void Warns_about_open_tasks_with_no_criteria_and_passes_check()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace("""
            {"tasks":[{"id":"TASK-10","status":"In Progress","labels":["pilot"],"acceptanceCriteriaCount":0},
                      {"id":"TASK-7","status":"To Do","labels":[],"acceptanceCriteriaCount":0},
                      {"id":"TASK-8","status":"To Do","labels":[],"acceptanceCriteriaCount":2},
                      {"id":"TASK-9","status":"Done","labels":[],"acceptanceCriteriaCount":0},
                      {"id":"TASK-11","status":"To Do","labels":["map"],"acceptanceCriteriaCount":0},
                      {"id":"TASK-12","status":"To Do","labels":["research"],"acceptanceCriteriaCount":0},
                      {"id":"TASK-13","status":"To Do","labels":["prototype"],"acceptanceCriteriaCount":0},
                      {"id":"TASK-14","status":"To Do","labels":["pilot","grilling"],"acceptanceCriteriaCount":0},
                      {"id":"TASK-15","status":"To Do","labels":["task"],"acceptanceCriteriaCount":0},
                      {"id":"TASK-16","status":"To Do","labels":["needs-triage"],"acceptanceCriteriaCount":0}]}
            """);
        Assert.Equal(0, Index(f).ExitCode); // writes the index

        var r = Index(f, "--check");
        Assert.Equal(0, r.ExitCode);
        Assert.Equal([
            "  warn  tasks: TASK-7 has no acceptance criteria; add one with backlog task edit TASK-7 --ac \"<criterion>\"",
            "  warn  tasks: TASK-10 has no acceptance criteria; add one with backlog task edit TASK-10 --ac \"<criterion>\"",
        ], r.Stdout.Split('\n').Where(l => l.Contains("acceptance criteria")));
    }

    static IEnumerable<string> OwnerLines(RunResult r) => r.Stdout.Split('\n').Where(l => l.Contains(" names no repo ") || l.Contains(" do not combine"));

    // Each scenario of the index spec's "Unassigned tasks reported"; "Repo at full" is in IndexFullRepoTests.
    const string Owned = """
        {"tasks":[{"id":"TASK-10","status":"In Progress","labels":["ready-for-agent"]},
                  {"id":"TASK-7","status":"To Do","labels":["global","pilot"]},
                  {"id":"TASK-8","status":"To Do","labels":["global"]},
                  {"id":"TASK-9","status":"To Do","labels":["Pilot"]},
                  {"id":"TASK-11","status":"Done","labels":[]},
                  {"id":"TASK-12","status":"Done","labels":["global","pilot"]}]}
        """;

    [Fact]
    public void Warns_about_open_tasks_with_no_owner_or_two_kinds_and_passes_check()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace(Owned);
        Assert.Equal(0, Index(f).ExitCode); // writes the index

        var r = Index(f, "--check");
        Assert.Equal(0, r.ExitCode);
        Assert.Equal([
            "  warn  tasks: TASK-7 is labelled global and pilot, which do not combine; remove global, or the repo when it belongs to none, with backlog task edit TASK-7 --remove-label <label>",
            "  warn  tasks: TASK-10 names no repo and is not global; add its repo's name, or global when it belongs to none, with backlog task edit TASK-10 --add-label <label>",
        ], OwnerLines(r));
        Assert.DoesNotContain("label global on", r.Stdout);
    }

    [Fact]
    public void A_workspace_with_no_registered_repo_has_no_unassigned_task()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace(Owned.Replace("\"pilot\"", "\"build\"").Replace("\"Pilot\"", "\"build\""));
        File.Delete(Path.Combine(f.Workspace, "knowledge", "repos", "pilot.md"));

        var r = Index(f);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("label build on", r.Stdout); // the board was read
        Assert.DoesNotContain("label global on", r.Stdout);
        Assert.Empty(OwnerLines(r));
    }

    [Fact]
    public void Warns_and_passes_when_backlog_is_missing()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace("""{"tasks":[]}""");
        File.Delete(Path.Combine(f.Workspace, "bin", "backlog"));
        var r = Index(f);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("links: not checked: ", r.Stdout);
        Assert.Contains("backlog", r.Stdout);
    }
}
