namespace Factory.Tests;

/// <summary>`factory footprint` with a repo's own board, end to end: it moves whole, with every ID (footprint-move spec, decision-24).</summary>
public sealed class FootprintBoardTests : FootprintBoardTestBase
{
    const string Branch = "factory-footprint-full", Record = ".factory/moves/teensypilot";

    /// <summary>
    /// The repo's board in <paramref name="dir"/>: TP-1 is finished, TP-2, its subtask TP-2.1 and TP-3 are open, TP-4 is
    /// archived; decision-1 has the number of one of the workspace's. <paramref name="agents"/> is where the skills' config is.
    /// </summary>
    void Items(string dir, string agents)
    {
        Backlog(dir, "task", "create", "-l", "add-imu", "--ac", "Works", "--", "Wire the bus");
        Backlog(dir, "task", "edit", "TP-1", "-s", "Done");
        Backlog(dir, "task", "create", "-l", "add-imu", "--ac", "Reads", "--ref", "groma:motor", "--ref", "https://example.com/TP-2", "--doc", $"{agents}/playbook.md",
            "--doc", "openspec/changes/add-imu/proposal.md", "--doc", "main.c", "-d", "After TP-1, as [motor](../../openspec/specs/motor/spec.md) says.", "--", "Read the sensor");
        Backlog(dir, "task", "create", "-p", "TP-2", "--ac", "Rotates", "--", "Rotate the log");
        Backlog(dir, "task", "create", "--ac", "Logs", "--dep", "TP-2", "--", "Log it");
        Backlog(dir, "task", "create", "--ac", "Never", "--", "Dropped");
        Backlog(dir, "task", "archive", "TP-4");
        Backlog(dir, "decision", "create", "-s", "accepted", "--", "The arming gate lives in the core");
        Backlog(dir, "decision", "edit", "decision-1", "--context", "### Related\n\n- change:old: built it\n- TP-1: asked for it");
    }

    /// <summary>Every file of a board, by path, without empty folders, which git does not keep. Only TP-2 has paths that a move changes.</summary>
    static string[] Files(string dir) => Snapshot(Path.Combine(dir, "backlog")).Where(l => !l.EndsWith("->  ", StringComparison.Ordinal) && !l.StartsWith(".locks", StringComparison.Ordinal) && !l.Contains("tp-2 - ") && !l.Contains(".items/TP-2/")).ToArray();

    void AtFull(Action? more = null) => At("full", () =>
    {
        Items(repo, "docs/agents");
        Put(repo, "openspec/changes/archive/2026-01-01-old/proposal.md", "## What Changes\n\nDecisions: decision-1.\n");
        more?.Invoke();
    });

    /// <summary>The repo at none with its board; <paramref name="more"/> adds to the workspace before all is committed.</summary>
    void WithBoardAtNone(Action? more = null)
    {
        AtNone();
        Items(Target, "agents");
        Put(Target, "openspec/changes/archive/2026-01-01-old/proposal.md", "## What Changes\n\nDecisions: decision-1.\n");
        more?.Invoke();
        In(ws, "index");
        CommitAll(ws);
    }

    RunResult Runs(string footprint, params string[] args)
    {
        var r = To(footprint, args);
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        return r;
    }

    string Stops(string footprint, string why, params string[] args)
    {
        var before = State();
        var r = To(footprint, args);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains(why, r.Stderr);
        Assert.Equal(before, State());
        return r.Stdout;
    }

    void Push()
    {
        CommitAll(repo);
        Git(repo, "push", "-q");
    }

    string[] Docs(string dir) => Strings(View(dir, "task", "TP-2"), "documentation").Order(StringComparer.Ordinal).ToArray();

    [Fact]
    public void Full_to_none_carries_the_whole_board_and_changes_no_id()
    {
        if (Skip) return;
        AtFull();
        var files = Files(repo);

        var r = Runs("none");

        Assert.Equal(files, Files(Target));
        Assert.Equal(["TP-1", "TP-2", "TP-2.1", "TP-3"], Ids(Target, "task"));
        Assert.Contains($"ok    targets/{Id}/backlog/ (", r.Stdout);
        Assert.Contains("references and documentation of 1 open task(s) updated", r.Stdout);
        Assert.Equal(["agents/playbook.md", "main.c", "openspec/changes/add-imu/proposal.md"], Docs(Target));
        Assert.Equal("After TP-1, as [motor](../../openspec/specs/motor/spec.md) says.", View(Target, "task", "TP-2").GetProperty("description").GetString());
        Assert.Equal(["WS-1", "WS-2"], Ids(ws, "task"));
        Assert.Contains("The new ID (`TP-<n>`)", Read(Target, "agents/issue-tracker.md"));
        Assert.Equal([".git", ".groma", "CLAUDE.md", "main.c"], Directory.GetFileSystemEntries(repo).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.False(File.Exists(Path.Combine(ws, ".factory", "renumbered")));

        // Before the merge already.
        PassesChecks("6 task(s) and 2 change(s) agree");
        Assert.Contains("TP-2", In(repo, "next").Stdout);
        Assert.Contains("2 decision(s) and their changes name each other", In(ws, "index", "--check").Stdout);
        Merge("factory-footprint-none");
        Assert.Equal(["CLAUDE.md", "main.c"], Git(repo, "ls-files").Split('\n', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public void Full_to_specs_moves_the_board_alone_and_back()
    {
        if (Skip) return;
        AtFull();
        var (files, specs, rules) = (Files(repo), Snapshot(Path.Combine(repo, "openspec")), Read(repo, "CLAUDE.md"));

        var r = Runs("specs");

        Assert.False(Directory.Exists(Path.Combine(repo, "backlog")));
        Assert.Equal(["backlog"], Directory.GetFileSystemEntries(Target).Select(Path.GetFileName));
        Assert.Equal(files, Files(Target));
        Assert.Equal(specs, Snapshot(Path.Combine(repo, "openspec")));
        Assert.Equal(rules, Read(repo, "CLAUDE.md"));
        Assert.Contains("A decision goes on this repo's board: `backlog decision create`, run from `targets/teensypilot/`", Read(repo, "docs/agents/domain.md"));
        Assert.False(File.Exists(Path.Combine(repo, "docs", "agents", "issue-tracker.md")));
        Assert.Equal("# Playbook\n\nAsk first.\n", Read(repo, "docs/agents/playbook.md"));
        Assert.False(File.Exists(Path.Combine(repo, "groma", "worksources")));
        // The skills' config is still in the repo.
        Assert.Contains("docs/agents/playbook.md", Docs(Target));
        Assert.Contains("\nfootprint: specs\n", Read(ws, Doc));
        Assert.Contains("It removes the board", r.Stdout);
        PassesChecks("6 task(s) and 0 change(s) agree");
        Assert.Contains("TP-2", In(repo, "next").Stdout);

        CommitAll(ws);
        Merge("factory-footprint-specs");
        Runs("full");
        Assert.Equal(files, Files(repo));
        Assert.Equal(specs, Snapshot(Path.Combine(repo, "openspec")));
        Assert.True(File.Exists(Path.Combine(repo, "groma", "worksources")));
        Assert.Contains("The new ID (`TP-<n>`)", Read(repo, "docs/agents/issue-tracker.md"));
        CommitAll(ws);
        CommitAll(repo);
        // The specs were there before, so they say nothing of the merge.
        Stops("full", "the files are not on origin/main yet", "--yes");
        Merge(Branch);
        Runs("full");
        Assert.False(Directory.Exists(Target));
        PassesChecks($"{Id}: 4 task(s) and 2 change(s) agree");
    }

    [Fact]
    public void None_to_full_to_none_keeps_every_task_and_decision_with_its_id()
    {
        if (Skip) return;
        WithBoardAtNone();
        var (files, docs, board) = (Files(Target), Docs(Target), Snapshot(Path.Combine(ws, "backlog")));

        Runs("full");

        // Nothing in the workspace but the record, and the workspace is in charge until the merge.
        Assert.Equal(Record, Git(ws, "ls-files", "--others", "--modified", "--deleted", "--exclude-standard").Trim());
        Assert.Equal(files, Files(repo));
        Assert.Equal(["docs/agents/playbook.md", "main.c", "openspec/changes/add-imu/proposal.md"], Docs(repo));
        Assert.True(File.Exists(Path.Combine(repo, "groma", "worksources")));
        Assert.Contains("TP-2", In(worktree, "next").Stdout);
        CommitAll(ws);
        CommitAll(repo);
        Stops("full", "the files are not on origin/main yet", "--yes");
        Merge(Branch);

        var r = Runs("full");

        Assert.Contains($"ok    targets/{Id}/ removed", r.Stdout);
        Assert.False(Directory.Exists(Target));
        Assert.Contains("\nfootprint: full\n", Read(ws, Doc));
        Assert.Equal(board, Snapshot(Path.Combine(ws, "backlog")));
        PassesChecks($"{Id}: 4 task(s) and 2 change(s) agree");
        CommitAll(ws);
        Assert.Contains("is at footprint full already", Runs("full").Stdout);

        Runs("none");
        Assert.Equal(files, Files(Target));
        Assert.Equal(docs, Docs(Target));
        Assert.Equal(["groma:motor", "https://example.com/TP-2"], Strings(View(Target, "task", "TP-2"), "references"));
        PassesChecks("6 task(s) and 2 change(s) agree");
    }

    [Fact]
    public void Paths_and_elements_written_for_the_workspaces_root_are_updated()
    {
        if (Skip) return;
        WithBoardAtNone(() => Backlog(Target, "task", "edit", "TP-3", "--add-ref", $"groma:{Id}/motor", "--add-doc", $"targets/{Id}/agents/playbook.md", "--add-doc", $"targets/{Id}/GLOSSARY.md"));

        Runs("full");

        var task = View(repo, "task", "TP-3");
        Assert.Equal(["groma:motor"], Strings(task, "references"));
        Assert.Equal(["GLOSSARY.md", "docs/agents/playbook.md"], Strings(task, "documentation").Order(StringComparer.Ordinal));
    }

    // A workspace from before each repo had a board.
    [Theory]
    [InlineData("none")]
    [InlineData("specs")]
    public void What_an_older_workspace_has_on_its_own_board_stays_there_and_is_named(string from)
    {
        if (Skip) return;
        if (from == "none") AtNone();
        else AtSpecs();
        Directory.Delete(Path.Combine(Target, "backlog"), true);
        Backlog(ws, "task", "create", "-l", $"{Id},add-imu", "--ac", "Reads", "--", "Read the sensor");
        Backlog(ws, "task", "create", "-l", Id, "--ac", "Old", "--", "Long done");
        Backlog(ws, "task", "edit", "WS-4", "-s", "Done");
        Backlog(ws, "decision", "create", "-s", "accepted", "--", $"{Id}: The gate");
        var doc = Path.Combine(ws, Doc);
        File.WriteAllText(doc, File.ReadAllText(doc).Replace($"are on the repo's own board, in this workspace's `targets/{Id}/backlog/`", $"are in this workspace's `backlog/`, labelled `{Id}`"));
        if (from == "none") Put(Target, "agents/issue-tracker.md", Read(Target, "agents/issue-tracker.md").Replace("TP-", "TASK-").Replace("tp-", "task-"));
        In(ws, "index");
        CommitAll(ws);
        var board = Snapshot(Path.Combine(ws, "backlog"));

        var r = Runs("full");

        Assert.Contains("ok    product repo: backlog/ (task IDs TP-1, -2, ...)", r.Stdout);
        Assert.Contains("warn  WS-3 stays on the workspace's board: Read the sensor", r.Stdout);
        Assert.DoesNotContain("WS-4 stays", r.Stdout);
        Assert.Contains($"warn  1 decision(s) of {Id} stay on the workspace's board: decision-2", r.Stdout);
        Assert.Empty(Ids(repo, "task"));
        CommitAll(ws);
        Merge(Branch);
        r = Runs("full");
        Assert.Equal(board, Snapshot(Path.Combine(ws, "backlog")));
        Assert.Contains("Specs, glossary, tasks and the skills' config (`docs/agents/`) are in the repo.", Read(ws, Doc));
        Assert.DoesNotContain("check its How to get context", r.Stdout);
        Assert.Contains("WS-3", In(repo, "next").Stdout + In(ws, "next").Stdout);
    }

    [Fact]
    public void A_board_with_the_workspaces_prefix_keeps_it_and_is_named()
    {
        if (Skip) return;
        // The team had the board before it registered the repo.
        Backlog(repo, "init", "pilot", "--defaults", "--integration-mode", "none", "--auto-open-browser", "false", "--include-remote", "false", "--task-prefix", "ws");
        At("full", () => { });
        Backlog(repo, "task", "create", "--ac", "Reads", "--", "Read the sensor");
        Push();

        var r = Runs("none");

        Assert.Contains("teensypilot's board keeps its prefix WS, which the workspace's board has too", r.Stdout);
        Assert.Equal(["WS-1"], Ids(Target, "task"));
        Assert.Equal(["WS-1", "WS-2"], Ids(ws, "task"));
    }

    [Fact]
    public void Changes_on_the_board_meanwhile_are_shown_and_stop_the_finish_until_confirmed()
    {
        if (Skip) return;
        WithBoardAtNone();
        Runs("full");
        CommitAll(ws);
        // Renamed in review: another file name, the same task.
        Backlog(repo, "task", "edit", "TP-3", "-t", "Log it all");
        Merge(Branch);
        Backlog(Target, "task", "edit", "TP-2", "-s", "Done");
        Backlog(Target, "task", "create", "--ac", "New", "--", "Came later");
        CommitAll(ws);

        var shown = Stops("full", "run this again with --yes");
        Assert.Contains("\n-status: To Do\n+status: Done\n", shown);
        Assert.Contains("Came later", shown);

        Runs("full", "--yes");
        Assert.False(Directory.Exists(Target));
    }

    [Fact]
    public void A_board_file_the_default_branch_lacks_stops_the_finish()
    {
        if (Skip) return;
        WithBoardAtNone();
        Runs("full");
        CommitAll(ws);
        File.Delete(Directory.GetFiles(Path.Combine(repo, "backlog", "tasks"), "tp-3 - *").Single());
        Merge(Branch);
        Stops("full", "Missing:\n  backlog/tasks/tp-3 - Log-it.md");
    }

    [Fact]
    public void Giving_the_present_footprint_drops_the_move_and_one_an_earlier_version_prepared_is_not_finished()
    {
        if (Skip) return;
        WithBoardAtNone();
        var before = Snapshot(Target);
        Runs("full");
        File.AppendAllText(Path.Combine(ws, Record), "number WS-5 TASK-2\n");
        CommitAll(ws);
        Merge(Branch);
        Stops("full", "an earlier toolkit version prepared this move");

        var r = Move();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains($"Branch {Branch} in {repo} is no longer needed", r.Stdout);
        Assert.Equal(before, Snapshot(Target));
        Assert.False(File.Exists(Path.Combine(ws, Record)));
    }

    [Theory]
    [InlineData("none", "move it to specs, which keeps the tracker: factory footprint teensypilot specs")]
    [InlineData("specs", "it stays at specs, which keeps the tracker")]
    public void A_repo_with_the_teams_tracker_does_not_go_to_full(string footprint, string says)
    {
        if (Skip) return;
        string[] tracker = ["--tracker", "github", "--tracker-project", "github.com/acme/TeensyPilot"];
        if (footprint == "none") AtNone(tracker);
        else AtSpecs(tracker);
        Stops("full", says);
    }

    [Fact]
    public void Refuses_a_repo_with_a_backlog_folder_an_edited_config_or_a_board_that_commits_by_itself()
    {
        if (Skip) return;
        AtSpecs();
        Put(repo, "backlog/ours.md", "x\n");
        Push();
        Stops("full", "Nothing changed\n  backlog/ours.md");
        Git(repo, "rm", "-q", "backlog/ours.md");
        Put(repo, "docs/agents/standards.md", "Ours.\n");
        Push();
        Stops("full", "\n  docs/agents/standards.md");
        Git(repo, "revert", "--no-commit", "HEAD");
        Push();
        var config = Path.Combine(Target, "backlog", "config.yml");
        File.WriteAllText(config, File.ReadAllText(config).Replace("auto_commit: false", "auto_commit: true"));
        CommitAll(ws);
        Stops("full", "backlog config set autoCommit false");
    }

    [Fact]
    public void Refuses_a_board_that_cannot_leave_the_repo()
    {
        if (Skip) return;
        AtFull();
        Put(Target, "backlog/config.yml", "task_prefix: \"x\"\n");
        CommitAll(ws);
        Refuses("is there already, where the repo's board goes");
        Git(ws, "rm", "-rq", $"targets/{Id}");
        CommitAll(ws);

        var config = Path.Combine(repo, "backlog", "config.yml");
        File.WriteAllText(config, File.ReadAllText(config).Replace("auto_commit: false", "auto_commit: true"));
        Push();
        Refuses("backlog config set autoCommit false");

        Git(repo, "switch", "-q", "--orphan", "empty");
        Git(repo, "commit", "-q", "--allow-empty", "-m", "x");
        Refuses("switch to main first");
    }

    [Fact]
    public void A_task_in_progress_anywhere_stops_the_move()
    {
        if (Skip) return;
        AtFull();
        Backlog(worktree, "task", "edit", "TP-2", "-s", "In Progress");
        Refuses($"TP-2 is In Progress in worktree {worktree} on imu");
        Git(worktree, "checkout", "-q", ".");

        // A teammate's, that only the fetch brings.
        var other = Path.Combine(run.Root, "other");
        Git(run.Root, "clone", "-q", origin, other);
        Backlog(other, "task", "edit", "TP-2", "-s", "In Progress");
        CommitAll(other);
        Git(other, "push", "-q");
        Refuses("TP-2 is In Progress in fetched branch origin/main");
    }
}
