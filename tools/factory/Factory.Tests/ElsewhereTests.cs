using System.Diagnostics;
using Factory.Cli;
using Factory.Cli.Tui;
using Factory.Cli.Work;

namespace Factory.Tests;

// Tasks in other worktrees and branches (decision-12, TASK-65): the join, then a real git repo.
public class ElsewhereTests
{
    static WorkTask T(string id, string status = "To Do") => new(id, $"Task {id}", status, [], null, [], []);

    static string File(string id, string status, string extra = "") =>
        $"---\nid: {id}\ntitle: Task {id}\nstatus: {status}\nlabels: []\ndependencies: []\n{extra}---\n\nBody of {id}.\n";

    static readonly Place Wa = new("wa", "worktree /x/wa on task-2-wa");
    static readonly Place Br = new("origin/feat", "fetched branch origin/feat");

    [Theory]
    [InlineData("build/task-65-view", "TASK-65")]
    [InlineData("TASK-6.2", "TASK-6.2")]
    [InlineData("task-650", "")]
    [InlineData("task-6.2-x", "TASK-6.2")]
    [InlineData("mytask-65", "")]
    [InlineData("main", "")]
    public void Finds_task_ids_in_names(string name, string id)
    {
        var found = Elsewhere.IdsIn(name, ["TASK-6", "TASK-65", "TASK-6.2"]);
        Assert.Equal(id.Length == 0 ? [] : [id], found);
    }

    [Fact]
    public void A_differing_status_is_a_state_and_an_equal_one_is_not()
    {
        var f = Elsewhere.Merge([T("TASK-1"), T("TASK-2")],
            [new(Wa, [File("TASK-1", "Done"), File("TASK-2", "To Do")])], []);
        var s = Assert.Single(f.States);
        Assert.Equal(("TASK-1", "wa", "Done"), (s.TaskId, s.Place.Name, s.Status));
        Assert.Empty(f.Only);
    }

    [Fact]
    public void A_task_only_elsewhere_is_listed_once_with_a_state_per_place()
    {
        var f = Elsewhere.Merge([T("TASK-1")],
            [new(Wa, [File("TASK-9", "In Progress", "parent_task_id: TASK-1\nreferences:\n  - docs/a.md\n")]),
             new(Br, [File("TASK-9", "Done")])], []);
        var only = Assert.Single(f.Only);
        Assert.Equal(("TASK-9", "In Progress", "wa", "TASK-1"), (only.Id, only.Status, only.OnlyIn, only.Parent));
        Assert.Equal(["docs/a.md"], only.References);
        Assert.Equal(["wa: In Progress", "origin/feat: Done"], f.States.Select(s => $"{s.Place.Name}: {s.Status}"));
        Assert.Contains("Body of TASK-9", f.Texts["TASK-9"]);
    }

    [Fact]
    public void A_place_named_after_a_task_is_shown_against_it_once()
    {
        var f = Elsewhere.Merge([T("TASK-2"), T("TASK-3")], [new(Wa, [File("TASK-2", "Done")])],
            [new(Wa, "wa"), new(Wa, "task-2-wa"), new(Br, "origin/feat"), new(new Place("tp:task-3", "tp: branch task-3"), "tp:task-3")]);
        Assert.Equal(["TASK-2 wa Done", "TASK-3 tp:task-3 "], f.States.Select(s => $"{s.TaskId} {s.Place.Name} {s.Status}"));
    }

    [Fact]
    public void The_view_shows_badges_and_marks_a_task_only_elsewhere()
    {
        var f = Elsewhere.Merge([T("TASK-1"), T("TASK-2")],
            [new(Wa, [File("TASK-1", "Done"), File("TASK-9", "In Progress")])], [new(Br, "origin/task-2")]);
        var m = new ViewModel(new WorkGraph
        {
            Tasks = [T("TASK-1"), T("TASK-2"), .. f.Only], Elsewhere = f.States, ElsewhereText = f.Texts.ToDictionary(t => ((string?)null, t.Key), t => t.Value),
            TaskStatuses = ["To Do", "In Progress", "Done"],
            Decisions = [], Changes = [], Specs = [], Docs = [], DeltaSpecs = _ => [],
        }, _ => "from backlog");
        var c = m.RowColumns();
        Assert.Equal(["TASK-1  To Do        wa: Done          -       Task TASK-1",
                      "TASK-2  To Do        origin/feat       -       Task TASK-2",
                      "TASK-9  In Progress  only wa: In Pro…  -       Task TASK-9"],
            m.Rows.Select(r => m.RowText(r, c with { Badges = 16 })));
        Assert.Equal("only wa: In Progress".Length, c.Badges);

        m.Select(2);
        Assert.Contains("not on this board; read from wa", m.Heading());
        Assert.Contains("in worktree /x/wa on task-2-wa  In Progress", m.Heading());
        Assert.Empty(m.UpdatesFor(m.Selected!));
        Assert.DoesNotContain(m.Heading(), l => l.StartsWith("open ", StringComparison.Ordinal));
        Assert.StartsWith("*Not on this board: read from wa.*", m.Content);
        Assert.Contains("Body of TASK-9", m.Content);

        m.Select(0);
        Assert.NotEmpty(m.UpdatesFor(m.Selected!));
        Assert.Equal("from backlog", m.Content);
    }
}

// The same, read by git from a real repo: a worktree with uncommitted edits, a local and a fetched branch.
public sealed class ElsewhereGitTests : IDisposable
{
    readonly string root = Directory.CreateTempSubdirectory("factory-elsewhere-").FullName;

    public void Dispose() => FactoryRun.DeleteTree(root);

    static string Git(string dir, params string[] args)
    {
        var psi = new ProcessStartInfo("git") { WorkingDirectory = dir, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        psi.Environment["GIT_AUTHOR_NAME"] = psi.Environment["GIT_COMMITTER_NAME"] = "t";
        psi.Environment["GIT_AUTHOR_EMAIL"] = psi.Environment["GIT_COMMITTER_EMAIL"] = "t@example.com";
        using var p = Process.Start(psi)!;
        var output = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        Assert.True(p.ExitCode == 0, $"git {string.Join(' ', args)}: {p.StandardError.ReadToEnd()}");
        return output;
    }

    static void Task(string ws, string id, string status) =>
        System.IO.File.WriteAllText(Path.Combine(ws, "backlog", "tasks", $"{id.ToLowerInvariant()} - x.md"),
            $"---\nid: {id}\ntitle: Task {id}\nstatus: {status}\n---\n");

    static WorkTask T(string id, string status) => new(id, $"Task {id}", status, [], null, [], []);

    /// <param name="sub">The workspace's folder in the repo: "" when the repo is the workspace (footprint full).</param>
    [Theory]
    [InlineData("")]
    [InlineData("workspace")]
    public void Reads_worktrees_and_unmerged_branches_and_skips_merged_ones(string sub)
    {
        if (OperatingSystem.IsWindows()) return;
        var repo = Path.Combine(root, "repo");
        var ws = Path.Combine(repo, sub);
        Directory.CreateDirectory(Path.Combine(ws, "backlog", "tasks"));
        Git(repo, "init", "-q", "-b", "main");
        System.IO.File.WriteAllText(Path.Combine(ws, "backlog", "config.yml"), "statuses: [To Do, In Progress, Done]\n");
        Task(ws, "TASK-1", "To Do");
        Task(ws, "TASK-2", "To Do");
        Task(ws, "TASK-3", "To Do");
        Git(repo, "add", "-A");
        Git(repo, "commit", "-qm", "board");

        // A merged branch with an old state: not shown.
        Git(repo, "branch", "old");
        // A local branch that moves TASK-2 on.
        Git(repo, "switch", "-qc", "feat");
        Task(ws, "TASK-2", "Done");
        Git(repo, "commit", "-qam", "2 done");
        // A "fetched" branch (a remote-tracking ref) with a new task.
        Git(repo, "switch", "-qc", "other", "main");
        Task(ws, "TASK-8", "In Progress");
        Git(repo, "add", "-A");
        Git(repo, "commit", "-qm", "8");
        Git(repo, "update-ref", "refs/remotes/origin/other", "HEAD");
        Git(repo, "switch", "-q", "main");
        Git(repo, "branch", "-D", "other");
        // Main moves TASK-3 on after the branches split: they did not change it, so no old state shows.
        Task(ws, "TASK-3", "Done");
        Git(repo, "commit", "-qam", "3 done");

        // A worktree on a branch named after TASK-3, with an uncommitted edit and a new, untracked task.
        var wt = Path.Combine(root, "wa");
        Git(repo, "worktree", "add", "-q", "-b", "task-3-fix", wt);
        var wtWs = Path.Combine(wt, sub);
        Task(wtWs, "TASK-1", "In Progress");
        Task(wtWs, "TASK-9", "To Do");

        var found = Elsewhere.Load(ws, [T("TASK-1", "To Do"), T("TASK-2", "To Do"), T("TASK-3", "Done")]);
        Assert.Equal(
            ["TASK-1 wa In Progress", "TASK-9 wa To Do", "TASK-2 feat Done", "TASK-8 origin/other In Progress", "TASK-3 wa "],
            found.States.Select(s => $"{s.TaskId} {s.Place.Name} {s.Status}"));
        Assert.Equal(["TASK-9", "TASK-8"], found.Only.Select(t => t.Id));
        Assert.Contains("on task-3-fix", found.States[0].Place.Detail);

        var watched = Elsewhere.WatchFolders(ws);
        Assert.Contains(Paths.Real(Path.Combine(wtWs, "backlog")), watched);   // git names worktrees with links resolved
    }

    [Fact]
    public void Outside_git_finds_nothing()
    {
        var found = Elsewhere.Load(root, [T("TASK-1", "To Do")]);
        Assert.Empty(found.States);
        Assert.Empty(found.Only);
        Assert.Empty(Elsewhere.WatchFolders(root));
    }
}
