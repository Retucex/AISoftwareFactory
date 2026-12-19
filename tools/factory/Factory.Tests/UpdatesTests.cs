using Factory.Cli.Tui;
using Factory.Cli.Work;

namespace Factory.Tests;

// The updates `factory view` offers: which commands of the owning tools they run, and how a failure is taken back.
public class UpdatesTests
{
    static WorkTask T(string id, string status = "To Do", string[]? labels = null, string[]? deps = null, string priority = "") =>
        new(id, $"Task {id}", status, labels ?? [], null, deps ?? [], [], priority, "", ["@sam"]);

    static readonly string[] Statuses = ["To Do", "In Progress", "Done"];

    static Update Named(List<Update> updates, string name) => updates.Single(u => u.Name == name);

    static List<string> Calls(IReadOnlyList<Step> steps) => steps.Select(s => s.Do.Text).ToList();

    [Fact]
    public void A_task_offers_status_labels_assignee_priority_comment_and_archive()
    {
        var updates = Updates.ForTask(T("T-1", labels: ["cli"]), Statuses, []);
        Assert.Equal(["Set status", "Add a label", "Remove a label", "Assign", "Set priority", "Comment", "Archive as wontfix"],
            updates.Select(u => u.Name));
    }

    [Fact]
    public void Each_task_update_is_one_backlog_task_edit()
    {
        var updates = Updates.ForTask(T("T-1", "In Progress", ["cli"], priority: "high"), Statuses, []);
        var status = Named(updates, "Set status");
        Assert.Equal(["To Do", "Done"], status.Choices);
        Assert.Equal(["backlog task edit T-1 -s Done"], Calls(status.Steps("Done")));
        Assert.Equal(["backlog task edit T-1 --add-label needs-info"], Calls(Named(updates, "Add a label").Steps(" needs-info ")));
        Assert.Equal(["cli"], Named(updates, "Remove a label").Choices);
        Assert.Equal(["backlog task edit T-1 --remove-label cli"], Calls(Named(updates, "Remove a label").Steps("cli")));
        Assert.Equal(["medium", "low"], Named(updates, "Set priority").Choices);
        Assert.Equal(["backlog task edit T-1 --priority low"], Calls(Named(updates, "Set priority").Steps("low")));
        Assert.Equal(["backlog task edit T-1 --comment \"Q: which IMU?\""], Calls(Named(updates, "Comment").Steps("Q: which IMU?")));
        Assert.All(updates.Where(u => u.Shown is null).SelectMany(u => u.Steps(u.Choices.FirstOrDefault() ?? "x")),
            s => Assert.Null(s.Do.Repo));
    }

    [Fact]
    public void Assign_starts_from_the_assignees_and_adds_the_at_sign()
    {
        var assign = Named(Updates.ForTask(T("T-1"), Statuses, []), "Assign");
        Assert.Equal("@sam", assign.Initial);
        Assert.Equal(["-a", "@sam,@dana"], assign.Steps("sam, @dana").Single().Do.Args.Skip(3));
        Assert.Equal(["-a", ""], assign.Steps("").Single().Do.Args.Skip(3));
        Assert.Null(Updates.Check(assign, ""));
    }

    [Fact]
    public void A_task_without_labels_has_nothing_to_remove()
    {
        Assert.DoesNotContain(Updates.ForTask(T("T-1"), Statuses, []), u => u.Name == "Remove a label");
    }

    [Fact]
    public void Archive_labels_wontfix_then_archives_behind_a_question()
    {
        var archive = Named(Updates.ForTask(T("T-1"), Statuses, ["T-2"]), "Archive as wontfix");
        Assert.Equal(Ask.Confirm, archive.Ask);
        Assert.Contains("T-1", archive.Question);
        Assert.Contains("still blocks T-2", archive.Question);
        var steps = archive.Steps("");
        Assert.Equal(["backlog task edit T-1 --add-label wontfix", "backlog task archive T-1"], Calls(steps));
        Assert.Equal("backlog task edit T-1 --remove-label wontfix", steps[0].Undo!.Text);
    }

    [Fact]
    public void Archive_keeps_a_wontfix_label_that_was_already_there()
    {
        var archive = Named(Updates.ForTask(T("T-1", labels: ["wontfix"]), Statuses, []), "Archive as wontfix");
        Assert.Null(archive.Steps("")[0].Undo);
        Assert.DoesNotContain("blocks", archive.Question);
    }

    [Fact]
    public void A_change_validates_in_its_store_and_shows_archive_as_commands()
    {
        var updates = Updates.ForChange(new WorkItem(ItemKind.Change, "add-imu", "add-imu", "in-progress", "pilot"));
        var validate = Named(updates, "Validate");
        Assert.False(validate.Writes);
        var call = validate.Steps("").Single().Do;
        Assert.Equal("pilot", call.Repo);
        Assert.Equal("cd targets/pilot && openspec validate add-imu --type change --no-interactive", call.Text);
        var archive = Named(updates, "Archive (shows the commands)");
        Assert.Empty(archive.Steps(""));
        Assert.Contains("factory tasks-md add-imu --repo pilot", archive.Shown);
        Assert.Contains("openspec archive add-imu --store pilot", archive.Shown);
        Assert.Contains("factory relink add-imu --repo pilot", archive.Shown);
    }

    [Fact]
    public void An_archived_change_has_no_updates()
    {
        Assert.Empty(Updates.ForChange(new WorkItem(ItemKind.Change, "old", "old", WorkGraph.Archived)));
    }

    [Fact]
    public void An_element_takes_a_tag_through_groma()
    {
        var tag = Named(Updates.ForElement(new WorkItem(ItemKind.Element, "imu-driver", "", "", "pilot")), "Add a tag");
        Assert.Equal("cd targets/pilot && groma edit imu-driver --add-tags add-imu", tag.Steps(" add-imu").Single().Do.Text);
        Assert.Equal("Nothing was entered.", Updates.Check(tag, "  "));
    }

    [Fact]
    public void A_notice_is_switched_through_factory_notices()
    {
        static string Call(string status, string name)
        {
            var u = Assert.Single(Updates.ForNotice(new WorkItem(ItemKind.Notice, "notices/linux-only", "Linux only", status)));
            Assert.Equal((name, Ask.Nothing, true), (u.Name, u.Ask, u.Writes));
            return Assert.Single(u.Steps("")).Do.Text;
        }
        Assert.Equal("factory notices deactivate linux-only", Call("active", "Deactivate"));
        Assert.Equal("factory notices activate linux-only", Call("inactive", "Activate"));
    }

    [Fact]
    public void A_choice_must_be_one_of_the_choices()
    {
        var status = Named(Updates.ForTask(T("T-1"), Statuses, []), "Set status");
        Assert.NotNull(Updates.Check(status, "Blocked"));
        Assert.Null(Updates.Check(status, "Done"));
    }

    [Fact]
    public void The_model_offers_updates_for_tasks_changes_and_elements_only()
    {
        var graph = new WorkGraph
        {
            Tasks = [T("T-1"), T("T-2", deps: ["T-1"]), T("T-3", "Done", deps: ["T-1"])],
            TaskStatuses = Statuses,
            Decisions = [new("decision-1", "D", "accepted")],
            Changes = [new("add-imu", "in-progress", false, null)],
            Specs = [new("imu", null)],
            Docs = [],
            DeltaSpecs = _ => [],
        };
        var m = new ViewModel(graph);
        var task = m.Rows.First(r => r.Id == "T-1");
        // Only open dependents are blocked by an archived task.
        var question = Named(m.UpdatesFor(task), "Archive as wontfix").Question;
        Assert.Contains("still blocks T-2.", question.Replace(": drop", "."));
        Assert.DoesNotContain("T-3", question);
        Assert.NotEmpty(m.UpdatesFor(new WorkItem(ItemKind.Change, "add-imu", "add-imu", "in-progress")));
        Assert.Empty(m.UpdatesFor(new WorkItem(ItemKind.Spec, "imu", "imu", "")));
        Assert.Empty(m.UpdatesFor(new WorkItem(ItemKind.Decision, "decision-1", "D", "accepted")));
    }

    [Fact]
    public void Run_gives_the_tools_output_when_every_step_passes()
    {
        var ran = new List<string>();
        var outcome = Updates.Run([new(new("backlog", null, ["a"])), new(new("backlog", null, ["b"]))],
            c => { ran.Add(c.Text); return (0, $"did {c.Args[0]}\n", ""); });
        Assert.True(outcome.Ok);
        Assert.Equal("did a\ndid b", outcome.Message);
        Assert.Equal(["backlog a", "backlog b"], ran);
    }

    [Fact]
    public void A_failed_step_stops_the_rest_and_takes_back_the_ones_before()
    {
        var ran = new List<string>();
        var archive = Named(Updates.ForTask(T("T-1"), Statuses, []), "Archive as wontfix");
        var outcome = Updates.Run(archive.Steps(""), c =>
        {
            ran.Add(c.Text);
            return c.Args[1] == "archive" ? (1, "", "Task T-1 not found") : (0, "ok", "");
        });
        Assert.False(outcome.Ok);
        Assert.Contains("backlog task archive T-1 failed (exit 1)", outcome.Message);
        Assert.Contains("Task T-1 not found", outcome.Message);
        Assert.Equal(["backlog task edit T-1 --add-label wontfix", "backlog task archive T-1", "backlog task edit T-1 --remove-label wontfix"], ran);
    }

    [Fact]
    public void A_first_step_that_fails_runs_nothing_else()
    {
        var ran = 0;
        var outcome = Updates.Run(Named(Updates.ForTask(T("T-1"), Statuses, []), "Archive as wontfix").Steps(""),
            _ => { ran++; return (2, "", "no backlog here"); });
        Assert.False(outcome.Ok);
        Assert.Equal(1, ran);
        Assert.DoesNotContain("Taking back", outcome.Message);
    }

    [Fact]
    public void Task_list_json_gives_assignees()
    {
        var tasks = WorkLoader.ParseTasks("""{"tasks":[{"id":"T-1","title":"x","status":"To Do","assignees":["@sam"],"labels":[]}]}""");
        Assert.Equal(["@sam"], tasks[0].Assignees);
    }
}
