using System.Text.Json;
using Factory.Cli;
using Factory.Cli.Backlog;
using Factory.Cli.Footprints;

namespace Factory.Tests;

/// <summary>`factory footprint &lt;repo&gt; none|specs` on a repo at full, end to end: its board's tasks and decisions change boards (footprint-move spec).</summary>
public sealed class FootprintBoardTests : FootprintTestBase
{
    string Target => Path.Combine(ws, "targets", Id);

    public FootprintBoardTests()
    {
        if (Skip) return;
        Stub(Path.Combine(bin, "backlog"), BacklogStub.Script);
        // A board of the workspace's own, whose decisions use the numbers the repo's will.
        Directory.Delete(Path.Combine(ws, "backlog"), true);
        Backlog(ws, "init", "ws", "--defaults", "--integration-mode", "none", "--auto-open-browser", "false", "--include-remote", "false");
        var config = Path.Combine(ws, "backlog", "config.yml");
        File.WriteAllText(config, File.ReadAllText(config).Replace("task_prefix: \"task\"", "task_prefix: \"ws\""));
        Backlog(ws, "task", "create", "-l", "global", "--ac", "Done", "--", "The workspace's own");
        Backlog(ws, "task", "create", "-l", "global", "--ac", "Done", "--", "Its second");
        Backlog(ws, "decision", "create", "-s", "accepted", "--", "One workspace");
    }

    string Backlog(string dir, params string[] args)
    {
        var r = run.RunProgram(Path.Combine(bin, "backlog"), dir, null, Env, args);
        Assert.True(r.ExitCode == 0, string.Join(' ', args) + "\n" + r.Stdout + r.Stderr);
        return r.Stdout;
    }

    JsonElement View(string dir, string kind, string id) => JsonDocument.Parse(Backlog(dir, kind, "view", id, "--json")).RootElement.GetProperty(kind);

    string[] Ids(string dir, string kind) => JsonDocument.Parse(Backlog(dir, kind, "list", "--json")).RootElement.GetProperty(kind + "s").EnumerateArray()
        .Select(t => t.GetProperty("id").GetString()!).Order(StringComparer.Ordinal).ToArray();

    /// <summary>The repo's board: TASK-1 is finished, TASK-2 to TASK-4 are open; decision-2 and decision-1 name each other.</summary>
    void AtFull(Action? more = null) => At("full", () =>
    {
        Backlog(repo, "task", "create", "-l", "add-imu", "--ac", "Works", "--", "Wire the bus");
        Backlog(repo, "decision", "create", "-s", "accepted", "--", "The arming gate lives in the core");
        Backlog(repo, "decision", "create", "-s", "proposed", "--", "Fuse in the core");
        Backlog(repo, "task", "create", "-l", "add-imu,ready-for-agent", "--ac", "Reads it", "--", "Read the sensor");
        Backlog(repo, "task", "create", "-l", "add-imu", "--ac", "Logs", "--", "Log it, after TASK-2");
        Backlog(repo, "task", "create", "-p", "TASK-3", "--ac", "Rotates", "--", "Rotate the log");
        Backlog(repo, "task", "edit", "TASK-1", "-s", "Done");
        Backlog(repo, "task", "edit", "TASK-3",
            "-d", "After TASK-1 and TASK-2.\n\n- see [the gate](../decisions/" + Escaped("decision-1 - The-arming-gate-lives-in-the-core.md") + ")\n- \"quoted\" \\n `TASK-2`",
            "--ac", "Reads, as TASK-2 does", "--ac", "Third", "--check-ac", "2", "--dod", "Bench checked", "--check-dod", "1",
            "--plan", "Ask decision-2.", "--notes", "First.\n\nSecond, for [motor](../../openspec/specs/motor/spec.md).", "--priority", "high", "-a", "@kim",
            "--dep", "TASK-1,TASK-2", "--ref", "groma:motor", "--ref", "https://example.com/TASK-2?a=1", "--doc", "openspec/changes/add-imu/proposal.md", "--doc", "main.c",
            "--modified-file", "main.c");
        Backlog(repo, "task", "edit", "TASK-3", "--comment", "Is TASK-2 first?\n\nYes.", "--comment-author", "@kim");
        Backlog(repo, "task", "edit", "TASK-3", "--comment", "Go.", "--comment-author", "@lee");
        Backlog(repo, "decision", "edit", "decision-1", "--context", "Motors.\n\n### Related\n\n- change:old: built it\n- TASK-1: asked for it\n- TASK-2: next\n- decision-2",
            "--decision", "In the core, see [decision-2](" + Escaped("decision-2 - Fuse-in-the-core.md") + ").", "--consequences", "- Safe.");
        Put(repo, "openspec/changes/archive/2026-01-01-old/proposal.md", "## What Changes\n\nDecisions: decision-1.\n");
        Put(repo, "openspec/changes/add-imu/proposal.md", "## Why\n\nFor TASK-3, after TASK-1.\n\n## What Changes\n\nDecisions: none.\n");
        Put(repo, "openspec/specs/motor/spec.md", $"# motor\n\nSee [the gate](../../../backlog/decisions/{Escaped("decision-1 - The-arming-gate-lives-in-the-core.md")}).\n");
        Put(repo, "main.c", "int main() {}\n// decision-1, not decision-12\n");
        more?.Invoke();
    });

    static string Escaped(string name) => Uri.EscapeDataString(name);

    RunResult To(string footprint, params string[] args) => In(ws, ["footprint", Id, footprint, .. args]);

    [Fact]
    public void Full_to_none_moves_the_open_tasks_and_every_decision_to_the_workspaces_board()
    {
        if (Skip) return;
        AtFull();
        var sha = Git(repo, "rev-parse", "main").Trim();
        Put(ws, "knowledge/ideas/imu.md", "---\ntype: idea\ntitle: IMU\ndescription: One.\nstatus: new\nrepos: [teensypilot]\n---\n\nTASK-3 and TASK-1, decision-1, TeensyPilot's decision-1, WS-2.\n");
        In(ws, "index");
        CommitAll(ws);
        var before = View(repo, "task", "TASK-3");

        var r = To("none");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.DoesNotContain("  warn  WS-", r.Stdout);
        Assert.Contains("TASK-2 is WS-3 now", r.Stdout);
        Assert.Contains("TASK-3 is WS-4 now", r.Stdout);
        Assert.Contains("TASK-3.1 is WS-4.1 now", r.Stdout);
        Assert.Contains("decision-1 is decision-2 now", r.Stdout);
        Assert.Contains("decision-2 is decision-3 now", r.Stdout);
        Assert.Equal(["WS-1", "WS-2", "WS-3", "WS-4", "WS-4.1"], Ids(ws, "task"));

        // One task, before and after, but for its numbers, dates and places.
        var after = View(ws, "task", "WS-4");
        foreach (var key in new[] { "priority", "assignees", "definitionOfDone", "modifiedFiles", "status", "finalSummary" })
            Assert.Equal(before.GetProperty(key).ToString(), after.GetProperty(key).ToString());
        Assert.Equal("Log it, after WS-3", after.GetProperty("title").GetString());
        Assert.Equal("After TASK-1 and WS-3.\n\n- see [the gate](../decisions/" + Escaped("decision-2 - teensypilot-The-arming-gate-lives-in-the-core.md") + ")\n- \"quoted\" \\n `WS-3`",
            after.GetProperty("description").GetString());
        Assert.Equal(["Logs False", "Reads, as WS-3 does True", "Third False"], after.GetProperty("acceptanceCriteria").EnumerateArray().Select(c => $"{c.GetProperty("text")} {c.GetProperty("checked").GetBoolean()}"));
        Assert.Equal("Ask decision-3.", after.GetProperty("implementationPlan").GetString());
        Assert.Equal($"First.\n\nSecond, for [motor](../../targets/{Id}/openspec/specs/motor/spec.md).", after.GetProperty("implementationNotes").GetString());
        Assert.Equal(["@kim: Is WS-3 first?\n\nYes.", "@lee: Go."], after.GetProperty("comments").EnumerateArray().Select(c => $"{c.GetProperty("author")}: {c.GetProperty("body")}"));
        Assert.Equal([Id, "add-imu"], Strings(after, "labels"));
        Assert.Equal(["WS-3"], Strings(after, "dependencies"));
        Assert.Equal([$"groma:{Id}/motor", "https://example.com/TASK-2?a=1"], Strings(after, "references"));
        Assert.Equal([$"targets/{Id}/openspec/changes/add-imu/proposal.md", "main.c"], Strings(after, "documentation"));
        Assert.Equal("WS-4", View(ws, "task", "WS-4.1").GetProperty("parentTaskId").GetString());

        var decision = View(ws, "decision", "decision-2");
        Assert.Equal($"{Id}: The arming gate lives in the core", decision.GetProperty("title").GetString());
        Assert.Equal("accepted", decision.GetProperty("status").GetString());
        Assert.Equal("proposed", View(ws, "decision", "decision-3").GetProperty("status").GetString());
        var content = decision.GetProperty("content").GetString()!;
        Assert.Contains($"\n- change:old: built it\n- {Id}'s TASK-1: asked for it\n- WS-3: next\n- decision-3\n", content);
        Assert.Contains("[decision-3](" + Escaped("decision-3 - teensypilot-Fuse-in-the-core.md") + ")", content);
        Assert.Contains("- Safe.", content);

        // Old numbers, in what moved and in the workspace; not in an archived change, a source file or a web address.
        Assert.Contains("For WS-4, after TASK-1.", Read(Target, "openspec/changes/add-imu/proposal.md"));
        Assert.Contains("(../../../../../backlog/decisions/" + Escaped("decision-2 - teensypilot-The-arming-gate-lives-in-the-core.md") + ")", Read(Target, "openspec/specs/motor/spec.md"));
        Assert.Contains("Decisions: decision-1.", Read(Target, "openspec/changes/archive/2026-01-01-old/proposal.md"));
        Assert.Contains("WS-4 and TASK-1, decision-1, TeensyPilot's decision-2, WS-2.", Read(ws, "knowledge/ideas/imu.md"));
        Assert.Contains("          knowledge/ideas/imu.md:9: WS-4 and", r.Stdout);
        Assert.Equal("int main() {}\n// decision-1, not decision-12\n", Read(repo, "main.c"));
        Assert.Contains("          main.c:2: // decision-1", r.Stdout);

        // The repo has no factory file left, and the doc says where the finished tasks are.
        Assert.Equal([".git", ".groma", "CLAUDE.md", "main.c"], Directory.GetFileSystemEntries(repo).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.False(File.Exists(Path.Combine(Target, "groma", "worksources")));
        Assert.Contains($"the last commit that holds the board is `{sha}`", Read(ws, Doc));
        Assert.Contains("\nfootprint: none\n", Read(ws, Doc));
        Assert.Contains("backlog/tasks/task-1 - Wire-the-bus.md", Git(repo, "grep", "-l", "^status: ", sha, "--", "backlog/tasks", "backlog/completed"));

        PassesChecks("5 task(s) and 2 change(s) agree");
        var next = In(repo, "next");
        Assert.Contains("WS-3", next.Stdout);
        Assert.DoesNotContain("TASK-", next.Stdout.Replace("after TASK-1", ""));

        Merge("factory-footprint-none");
        Assert.Equal(["CLAUDE.md", "main.c"], Git(repo, "ls-files").Split('\n', StringSplitOptions.RemoveEmptyEntries));
        PassesChecks("5 task(s) and 2 change(s) agree");
    }

    static string[] Strings(JsonElement e, string key) => e.GetProperty(key).EnumerateArray().Select(x => x.GetString()!).ToArray();

    [Fact]
    public void Full_to_specs_moves_the_board_alone()
    {
        if (Skip) return;
        AtFull();
        var rules = Read(repo, "CLAUDE.md");

        var r = To("specs");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.False(Directory.Exists(Path.Combine(repo, "backlog")));
        Assert.False(Directory.Exists(Target));
        Assert.Equal("factory-footprint-specs", Git(repo, "rev-parse", "--abbrev-ref", "HEAD").Trim());
        Assert.Contains("See the gate (decision-2, on the workspace's board).", Read(repo, "openspec/specs/motor/spec.md"));
        Assert.Contains("For WS-4, after TASK-1.", Read(repo, "openspec/changes/add-imu/proposal.md"));
        Assert.Contains("A decision goes on the workspace's board", Read(repo, "docs/agents/domain.md"));
        Assert.False(File.Exists(Path.Combine(repo, "docs", "agents", "issue-tracker.md")));
        Assert.Equal("# Playbook\n\nAsk first.\n", Read(repo, "docs/agents/playbook.md"));
        Assert.Equal(rules, Read(repo, "CLAUDE.md"));
        Assert.True(File.Exists(Path.Combine(repo, "groma", "project.md")));
        Assert.False(File.Exists(Path.Combine(repo, "groma", "worksources")));
        var task = View(ws, "task", "WS-4");
        Assert.Equal(["openspec/changes/add-imu/proposal.md", "main.c"], Strings(task, "documentation"));
        Assert.Contains($"motor (`openspec/specs/motor/spec.md` in {Id})", task.GetProperty("implementationNotes").GetString());
        var doc = Read(ws, Doc);
        Assert.Contains("\nfootprint: specs\n", doc);
        Assert.DoesNotContain("\nstore:", doc);
        Assert.Contains("are in the repo; tasks are in this workspace's `backlog/`", doc);
        Assert.Contains("It removes the board", r.Stdout);
        PassesChecks("5 task(s) and 0 change(s) agree");
        Assert.Contains("WS-3", In(repo, "next").Stdout);
    }

    [Fact]
    public void A_task_in_progress_anywhere_stops_the_move_without_the_repos_label()
    {
        if (Skip) return;
        AtFull();
        Backlog(worktree, "task", "edit", "TASK-2", "-s", "In Progress");
        Refuses($"TASK-2 is In Progress in worktree {worktree} on imu");
        Git(worktree, "checkout", "-q", ".");

        // A teammate's, that only the fetch brings.
        var other = Path.Combine(run.Root, "other");
        Git(run.Root, "clone", "-q", origin, other);
        Backlog(other, "task", "edit", "TASK-2", "-s", "In Progress");
        CommitAll(other);
        Git(other, "push", "-q");
        Refuses("TASK-2 is In Progress in fetched branch origin/main");
    }

    [Fact]
    public void Refuses_a_board_the_workspaces_cannot_take()
    {
        if (Skip) return;
        AtFull(() => File.WriteAllText(Path.Combine(repo, "backlog", "config.yml"), Read(repo, "backlog/config.yml").Replace("labels: []", "labels: [\"bug\", \"unused\"]")));
        Assert.Equal(0, To("full").ExitCode);
        Backlog(repo, "task", "create", "-l", "bug", "--ac", "Fixed", "--", "Fix it");
        CommitAll(repo);
        Git(repo, "push", "-q");
        Refuses("the workspace's does not (bug)");

        File.WriteAllText(Path.Combine(ws, "backlog", "config.yml"), Read(ws, "backlog/config.yml").Replace("auto_commit: false", "auto_commit: true"));
        CommitAll(ws);
        Refuses("backlog config set autoCommit false");

        Git(repo, "switch", "-q", "--orphan", "empty");
        Git(repo, "commit", "-q", "--allow-empty", "-m", "x");
        Refuses("switch to main first");
    }

    [Fact]
    public void Says_what_of_the_board_stays_in_history()
    {
        if (Skip) return;
        AtFull(() =>
        {
            Put(repo, "backlog/drafts/draft-1 - Later.md", "---\nid: DRAFT-1\n---\n");
            Put(repo, "backlog/docs/doc-1 - Notes.md", "x\n");
        });

        var r = To("none", "--no-map");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("1 draft(s), 1 doc(s) of the repo's board did not move", r.Stdout);
        Assert.Equal([".git", "CLAUDE.md", "main.c"], Directory.GetFileSystemEntries(repo).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        PassesChecks("5 task(s) and 2 change(s) agree");
    }

    [Fact]
    public void Items_are_recreated_on_a_repos_own_board_too()
    {
        if (Skip) return;
        Backlog(repo, "init", "pilot", "--defaults", "--integration-mode", "none", "--auto-open-browser", "false", "--include-remote", "false");
        Backlog(ws, "task", "create", "-l", $"{Id},add-imu", "-d", "See WS-1 and decision-2.", "--ref", $"groma:{Id}/motor", "--doc", $"targets/{Id}/openspec/x.md", "--", "Read the sensor");
        Backlog(ws, "decision", "create", "-s", "accepted", "--", $"{Id}: The gate");
        Backlog(ws, "decision", "edit", "decision-2", "--context", "### Related\n\n- WS-1\n- WS-3");
        var tool = Path.Combine(bin, "backlog");

        var map = new BoardCopy(new BoardTool(tool, ws), new BoardTool(tool, repo), Id, intoRepo: true,
                p => p.StartsWith($"targets/{Id}/", StringComparison.Ordinal) ? new(p[$"targets/{Id}/".Length..]) : null, new Output(TextWriter.Null))
            .Run(Board.Load(ws).Tasks.Where(t => t.Labels.Contains(Id)).ToList(), ["decision-2"]);

        Assert.Equal([("WS-3", "TASK-1"), ("decision-2", "decision-1")], map.Numbers.Select(n => (n.Key, n.Value)).Order());
        var task = View(repo, "task", "TASK-1");
        Assert.Equal("See WS-1 and decision-1.", task.GetProperty("description").GetString());
        Assert.Equal(["add-imu"], Strings(task, "labels"));
        Assert.Equal(["groma:motor"], Strings(task, "references"));
        Assert.Equal(["openspec/x.md"], Strings(task, "documentation"));
        var decision = View(repo, "decision", "decision-1");
        Assert.Equal("The gate", decision.GetProperty("title").GetString());
        Assert.Contains("- the workspace's WS-1\n- TASK-1", decision.GetProperty("content").GetString());
        Assert.Equal(["WS-1", "WS-2", "WS-3"], Ids(ws, "task"));
    }
}
