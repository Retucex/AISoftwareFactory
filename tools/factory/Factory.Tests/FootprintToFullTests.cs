using System.Text.Json;

namespace Factory.Tests;

/// <summary>`factory footprint &lt;repo&gt; full` on a repo at none or specs, end to end: the repo gets a board in two runs (footprint-move spec).</summary>
public sealed class FootprintToFullTests : FootprintBoardTestBase
{
    const string Branch = "factory-footprint-full", Record = ".factory/moves/teensypilot", Gate = "The arming gate lives in the core";

    /// <summary>
    /// The workspace's board: WS-1, WS-2 and decision-1 are its own. The repo's are WS-3 (finished), WS-4, its
    /// subtask WS-4.1, WS-5, decision-2 and decision-3; WS-6 is the repo's and shop's.
    /// </summary>
    void Items()
    {
        Backlog(ws, "task", "create", "-l", $"{Id},add-imu", "--ac", "Works", "--", "Wire the bus");
        Backlog(ws, "task", "edit", "WS-3", "-s", "Done");
        Backlog(ws, "decision", "create", "-s", "accepted", "--", $"{Id}: {Gate}");
        Backlog(ws, "decision", "create", "-s", "proposed", "--", $"{Id}: Fuse in the core");
        Backlog(ws, "task", "create", "-l", $"{Id},add-imu,ready-for-agent", "--ac", "Reads it", "--", "Read the sensor");
        Backlog(ws, "task", "create", "-l", $"{Id},add-imu", "--ac", "Logs", "--", "Log it, after WS-4");
        Backlog(ws, "task", "create", "-l", $"{Id},shop", "--ac", "Both", "--", "Share the parser");
        Backlog(ws, "task", "create", "-l", Id, "-p", "WS-4", "--ac", "Rotates", "--", "Rotate the log");
        Backlog(ws, "task", "edit", "WS-5",
            "-d", "After WS-3 and WS-4.\n\n- see [the gate](../decisions/" + Escaped($"decision-2 - {Id}-The-arming-gate-lives-in-the-core.md") + ")\n- \"quoted\" \\n `WS-4`",
            "--ac", "Reads, as WS-4 does", "--ac", "Third", "--check-ac", "2", "--plan", "Ask decision-3.",
            "--notes", $"First.\n\nSecond, for [motor](../../targets/{Id}/openspec/specs/motor/spec.md).", "--priority", "high", "-a", "@kim",
            "--dep", "WS-3,WS-4", "--ref", $"groma:{Id}/motor", "--doc", $"targets/{Id}/openspec/changes/add-imu/proposal.md", "--doc", "knowledge/repos/shop.md",
            "--modified-file", "main.c");
        Backlog(ws, "task", "edit", "WS-5", "--comment", "Is WS-4 first?\n\nYes.", "--comment-author", "@kim");
        Backlog(ws, "decision", "edit", "decision-2", "--context", "Motors.\n\n### Related\n\n- change:old: built it\n- WS-3: asked for it\n- WS-4: next\n- decision-3",
            "--decision", "In the core, see [decision-3](" + Escaped($"decision-3 - {Id}-Fuse-in-the-core.md") + ").", "--consequences", "- Safe.");
        Backlog(ws, "decision", "edit", "decision-1", "--context", "### Related\n\n- decision-2: follows");
        Put(ws, "knowledge/repos/shop.md", "---\ntype: repo\ntitle: Shop\ndescription: Shop.\nstatus: active\nresource: https://example.com/acme/shop.git\nfootprint: specs\n---\n");
    }

    void Commits(Action change)
    {
        change();
        In(ws, "index");
        CommitAll(ws);
    }

    /// <summary>The repo at none, with an archived change, and specs that name its tasks and decisions.</summary>
    void WithItemsAtNone()
    {
        AtNone();
        Commits(() =>
        {
            Items();
            Put(Target, "openspec/changes/archive/2026-01-01-old/proposal.md", "## What Changes\n\nDecisions: decision-2.\n");
            Put(Target, "openspec/changes/add-imu/proposal.md", "## Why\n\nFor WS-5, after WS-3.\n\n## What Changes\n\nDecisions: none.\n");
            Put(Target, "openspec/specs/motor/spec.md", $"# motor\n\nSee [the gate](../../../../../backlog/decisions/{Escaped($"decision-2 - {Id}-The-arming-gate-lives-in-the-core.md")}).\n");
        });
    }

    RunResult Runs(string footprint, params string[] args)
    {
        var r = To(footprint, args);
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        return r;
    }

    string Stops(string why, params string[] args)
    {
        var before = State();
        var r = To("full", args);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains(why, r.Stderr);
        Assert.Equal(before, State());
        return r.Stdout;
    }

    void MergeAndCommit()
    {
        CommitAll(ws);
        Merge(Branch);
    }

    string[] Archive(string kind) => Directory.Exists(Path.Combine(ws, "backlog", "archive", kind))
        ? Directory.GetFiles(Path.Combine(ws, "backlog", "archive", kind)).Select(f => Path.GetFileName(f).Split(" - ")[0]).Order(StringComparer.Ordinal).ToArray() : [];

    /// <summary>An item's text and fields, without what a recreated one cannot keep: its number, dates and place on the board.</summary>
    string Text(string dir, string kind, string id) => string.Join('\n', View(dir, kind, id).EnumerateObject()
        .Where(p => p.Name is not ("id" or "date" or "createdAt" or "updatedAt" or "ordinal" or "comments" or "filePath" or "path" or "file" or "archived"))
        .Select(p => $"{p.Name}: {p.Value}").Append("comments: " + (kind == "task" ? string.Join('\n', View(dir, kind, id).GetProperty("comments").EnumerateArray().Select(c => $"{c.GetProperty("author")}: {c.GetProperty("body")}")) : "")));

    [Fact]
    public void None_to_full_puts_a_board_on_the_branch_and_archives_the_originals_after_the_merge()
    {
        if (Skip) return;
        WithItemsAtNone();
        Commits(() =>
        {
            Put(ws, "knowledge/ideas/imu.md", $"---\ntype: idea\ntitle: IMU\ndescription: One.\nstatus: new\nrepos: [teensypilot]\ntasks: [WS-5]\n---\n\nWS-5 and WS-3, WS-2, TeensyPilot's decision-3, [the gate](../../backlog/decisions/{Escaped($"decision-2 - {Id}-The-arming-gate-lives-in-the-core.md")}).\n");
            Put(ws, "knowledge/retros/2026-12-20-r.md", "---\ntype: retrospective\ntitle: R\ndescription: R.\nstatus: closed\n---\n\n## Findings\n\n| # | Finding |\n|---|---|\n| 1 | Slow |\n\n## Follow-ups\n\n- F1: WS-5\n");
        });
        var board = Snapshot(Path.Combine(ws, "backlog"));

        var r = Runs("full");

        Assert.Contains("WS-4 is TASK-1 now", r.Stdout);
        Assert.Contains("WS-4.1 is TASK-1.1 now", r.Stdout);
        Assert.Contains("WS-5 is TASK-2 now", r.Stdout);
        Assert.Contains("decision-2 is decision-1 now", r.Stdout);
        Assert.Contains("decision-3 is decision-2 now", r.Stdout);
        Assert.Contains("WS-6 stays on the workspace's board, as it is labelled shop too: Share the parser", r.Stdout);
        Assert.Contains("1 finished task(s) of teensypilot stay on", r.Stdout);
        Assert.DoesNotContain("  warn  TASK-", r.Stdout);
        // Nothing in the workspace but the record.
        Assert.Equal(Record, Git(ws, "ls-files", "--others", "--modified", "--deleted", "--exclude-standard").Trim());
        Assert.Equal(board, Snapshot(Path.Combine(ws, "backlog")));
        Assert.Contains("\nnumber WS-5 TASK-2\n", Read(ws, Record));

        // The repo's board, whose items and links hold there.
        Assert.Equal(Branch, Git(repo, "rev-parse", "--abbrev-ref", "HEAD").Trim());
        Assert.Equal(["TASK-1", "TASK-1.1", "TASK-2"], Ids(repo, "task"));
        var task = View(repo, "task", "TASK-2");
        Assert.Equal("Log it, after TASK-1", task.GetProperty("title").GetString());
        Assert.Equal("After WS-3 and TASK-1.\n\n- see [the gate](../decisions/" + Escaped("decision-1 - The-arming-gate-lives-in-the-core.md") + ")\n- \"quoted\" \\n `TASK-1`", task.GetProperty("description").GetString());
        Assert.Equal(["Logs False", "Reads, as TASK-1 does True", "Third False"], task.GetProperty("acceptanceCriteria").EnumerateArray().Select(c => $"{c.GetProperty("text")} {c.GetProperty("checked").GetBoolean()}"));
        Assert.Equal("First.\n\nSecond, for [motor](../../openspec/specs/motor/spec.md).", task.GetProperty("implementationNotes").GetString());
        Assert.Equal(["add-imu"], Strings(task, "labels"));
        Assert.Equal(["TASK-1"], Strings(task, "dependencies"));
        Assert.Equal(["groma:motor"], Strings(task, "references"));
        Assert.Equal(["openspec/changes/add-imu/proposal.md", "knowledge/repos/shop.md"], Strings(task, "documentation"));
        Assert.Equal("TASK-1", View(repo, "task", "TASK-1.1").GetProperty("parentTaskId").GetString());
        var decision = View(repo, "decision", "decision-1");
        Assert.Equal((Gate, "accepted"), (decision.GetProperty("title").GetString(), decision.GetProperty("status").GetString()));
        Assert.Contains("\n- change:old: built it\n- the workspace's WS-3: asked for it\n- TASK-1: next\n- decision-2\n", decision.GetProperty("content").GetString());
        Assert.Contains("For TASK-2, after WS-3.", Read(repo, "openspec/changes/add-imu/proposal.md"));
        Assert.Contains("(../../../backlog/decisions/" + Escaped("decision-1 - The-arming-gate-lives-in-the-core.md") + ")", Read(repo, "openspec/specs/motor/spec.md"));
        Assert.Contains("Decisions: decision-2.", Read(repo, "openspec/changes/archive/2026-01-01-old/proposal.md"));
        Assert.Contains("TASK-", Read(repo, "docs/agents/issue-tracker.md"));
        Assert.Contains("on this repo's board", Read(repo, "docs/agents/domain.md"));
        Assert.True(File.Exists(Path.Combine(repo, "groma", "worksources")));
        Assert.Equal(Path.Combine(Target, "groma"), new FileInfo(Path.Combine(repo, ".groma")).LinkTarget);

        // The workspace is in charge until the merge.
        Assert.Contains("WS-4", In(worktree, "next").Stdout);
        CommitAll(ws);
        CommitAll(repo);
        Stops("the files are not on origin/main yet", "--yes");
        Assert.Empty(Archive("tasks"));

        Merge(Branch);
        r = Runs("full");

        Assert.Contains("WS-5 archived in the workspace: it is TASK-2 on teensypilot's board", r.Stdout);
        Assert.False(Directory.Exists(Target));
        Assert.False(File.Exists(Path.Combine(ws, Record)));
        Assert.Contains("\nfootprint: full\n", Read(ws, Doc));
        Assert.Contains("Specs, glossary, tasks and the skills' config", Read(ws, Doc));
        Assert.Equal(["ws-4", "ws-4.1", "ws-5"], Archive("tasks"));
        Assert.Equal(["decision-2", "decision-3"], Archive("decisions"));
        Assert.Equal(["WS-1", "WS-2", "WS-3", "WS-6"], Ids(ws, "task"));
        Assert.Equal(["decision-1"], Ids(ws, "decision"));
        Assert.Contains($"{Id}\tWS-5\tTASK-2\n", Read(ws, ".factory/renumbered"));
        // In the workspace the new numbers say whose they are; where only an ID may stand, the archived one stays, and is named.
        Assert.Contains($"tasks: [WS-5]\n---\n\n{Id}'s TASK-2 and WS-3, WS-2, TeensyPilot's decision-2, the gate (decision-1, on {Id}'s board).\n", Read(ws, "knowledge/ideas/imu.md"));
        Assert.Contains("- F1: WS-5\n", Read(ws, "knowledge/retros/2026-12-20-r.md"));
        Assert.Contains("          knowledge/ideas/imu.md:7: tasks: [WS-5]", r.Stdout);
        Assert.Contains("          knowledge/retros/2026-12-20-r.md:16: - F1: WS-5", r.Stdout);
        Assert.Contains("- decision-2: follows", r.Stdout);
        Assert.Contains("WS-6 stays on the workspace's board", r.Stdout);
        Assert.False(Path.Exists(Path.Combine(repo, ".groma")));

        PassesChecks("teensypilot: 3 task(s) and 2 change(s) agree");
        Assert.Contains("TASK-1", In(repo, "next").Stdout);
        CommitAll(ws);
        Assert.Contains("is at footprint full already", Runs("full").Stdout);
    }

    [Fact]
    public void Specs_to_full_adds_the_board_and_leaves_the_specs()
    {
        if (Skip) return;
        AtSpecs();
        Commits(Items);
        var (specs, rules) = (Snapshot(Path.Combine(repo, "openspec")), Read(repo, "CLAUDE.md"));

        var r = Runs("full");

        Assert.Contains("WS-6 stays on the workspace's board", r.Stdout);
        Assert.Equal(specs, Snapshot(Path.Combine(repo, "openspec")));
        Assert.Equal(rules, Read(repo, "CLAUDE.md"));
        Assert.Equal("# Playbook\n\nAsk first.\n", Read(repo, "docs/agents/playbook.md"));
        Assert.True(File.Exists(Path.Combine(repo, "docs", "agents", "issue-tracker.md")));
        Assert.True(File.Exists(Path.Combine(repo, "groma", "worksources")));
        Assert.Equal(["TASK-1", "TASK-1.1", "TASK-2"], Ids(repo, "task"));
        Assert.Equal(["decision-1", "decision-2"], Ids(repo, "decision"));
        // Written when the repo was at none.
        Assert.Equal(["openspec/changes/add-imu/proposal.md", "knowledge/repos/shop.md"], Strings(View(repo, "task", "TASK-2"), "documentation"));

        MergeAndCommit();
        // The specs were there before, so they say nothing of the merge.
        Git(repo, "revert", "--no-commit", "HEAD");
        CommitAll(repo);
        Git(repo, "push", "-q");
        Stops("Missing:\n  backlog/config.yml", "--yes");
        Git(repo, "revert", "--no-commit", "HEAD");
        CommitAll(repo);
        Git(repo, "push", "-q");
        r = Runs("full");

        var doc = Read(ws, Doc);
        Assert.Contains("\nfootprint: full\n", doc);
        Assert.DoesNotContain("\nstore:", doc);
        Assert.Equal(["ws-4", "ws-4.1", "ws-5"], Archive("tasks"));
        PassesChecks("teensypilot: 3 task(s) and 1 change(s) agree");
    }

    [Fact]
    public void None_to_full_to_none_gives_the_same_text_back_and_so_does_a_second_time()
    {
        if (Skip) return;
        WithItemsAtNone();
        // A dependency on a finished task does not move, so one is the only thing that would not come back.
        Commits(() => Backlog(ws, "task", "edit", "WS-5", "--dep", "WS-4"));
        string[] files = ["GLOSSARY.md", "openspec/config.yaml", "openspec/specs/motor/spec.md", "openspec/changes/add-imu/proposal.md", "openspec/changes/archive/2026-01-01-old/proposal.md", "agents/playbook.md", "agents/issue-tracker.md", "agents/domain.md"];
        List<string> All(string first, string second, string sub, string gate, string fuse)
        {
            string Same(string s)
            {
                // The new numbers as they were; the longest first.
                foreach (var (now, was) in new[] { (sub, "WS-4.1"), (first, "WS-4"), (second, "WS-5"), (gate, "decision-2"), (fuse, "decision-3") })
                    s = s.Replace(now, was);
                return s;
            }
            return [Same(Text(ws, "task", first)), Same(Text(ws, "task", second)), Same(Text(ws, "task", sub)), Same(Text(ws, "decision", gate)), Same(Text(ws, "decision", fuse)),
                .. files.Select(f => f.Contains("/archive/") || f.StartsWith("agents/") ? Read(Target, f) : Same(Read(Target, f)))];
        }
        var before = All("WS-4", "WS-5", "WS-4.1", "decision-2", "decision-3");

        void ThereAndBack()
        {
            Runs("full");
            MergeAndCommit();
            Runs("full");
            CommitAll(ws);
            Runs("none");
            CommitAll(ws);
            CommitAll(repo);
            Git(repo, "push", "-q", "origin", "HEAD:main");
            Git(repo, "switch", "-q", "main");
            Git(repo, "pull", "-q", "--ff-only");
            Git(repo, "branch", "-q", "-D", Branch, "factory-footprint-none");
            // The archived change still names decision-2, whatever that is called now.
            PassesChecks("7 task(s) and 2 change(s) agree");
        }
        ThereAndBack();
        Assert.Equal(before, All("WS-7", "WS-8", "WS-7.1", "decision-4", "decision-5"));

        ThereAndBack();
        Assert.Equal(before, All("WS-9", "WS-10", "WS-9.1", "decision-6", "decision-7"));
        Assert.Equal(["CLAUDE.md", "main.c"], Git(repo, "ls-files").Split('\n', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public void Tasks_and_decisions_changed_meanwhile_are_shown_and_stop_the_finish_until_confirmed()
    {
        if (Skip) return;
        WithItemsAtNone();
        Runs("full");
        MergeAndCommit();
        Backlog(ws, "task", "edit", "WS-4", "-s", "Done");
        Backlog(ws, "task", "edit", "WS-5", "-t", "Log it all");
        Backlog(ws, "decision", "edit", "decision-3", "--consequences", "- Hot.");
        Backlog(ws, "task", "create", "-l", Id, "--ac", "New", "--", "Came later");
        Backlog(ws, "task", "edit", "WS-1", "-d", "Not the repo's.");
        CommitAll(ws);

        var shown = Stops("run this again with --yes");
        Assert.Contains("\n-status: To Do\n+status: Done\n", shown);
        Assert.Contains("+title: ", shown);
        Assert.Contains("\n+- Hot.\n", shown);
        Assert.Contains("Came later", shown);
        Assert.DoesNotContain("Not the repo's", shown);
        // A renamed file is one change, not a file gone and another new.
        Assert.DoesNotContain("-id: WS-5", shown);

        var r = Runs("full", "--yes");

        Assert.Contains("WS-7 archived in the workspace: it was made after the move was prepared", r.Stdout);
        Assert.Equal(["ws-4", "ws-4.1", "ws-5", "ws-7"], Archive("tasks"));
        Assert.Equal(["decision-2", "decision-3"], Archive("decisions"));
    }

    [Fact]
    public void Finishes_when_an_item_was_renamed_in_review_or_archived_in_the_workspace_but_not_when_one_is_missing()
    {
        if (Skip) return;
        WithItemsAtNone();
        Runs("full");
        CommitAll(ws);
        Backlog(repo, "task", "edit", "TASK-1", "-t", "Read the IMU");
        File.Delete(Directory.GetFiles(Path.Combine(repo, "backlog", "tasks"), "task-1.1 - *").Single());
        Merge(Branch);
        Assert.DoesNotContain("task-1 -", Stops("Missing:\n  backlog/tasks/task-1.1 - Rotate-the-log.md"));

        Backlog(ws, "task", "archive", "WS-4.1");
        CommitAll(ws);
        Stops("run this again with --yes");
        Runs("full", "--yes");
        Assert.Equal(["ws-4", "ws-4.1", "ws-5"], Archive("tasks"));
    }

    [Fact]
    public void Giving_the_present_footprint_drops_the_move_and_leaves_the_board_as_it_was()
    {
        if (Skip) return;
        WithItemsAtNone();
        var before = Snapshot(Path.Combine(ws, "backlog"));
        Runs("full");

        var r = Move();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains($"Branch {Branch} in {repo} is no longer needed", r.Stdout);
        Assert.Equal(before, Snapshot(Path.Combine(ws, "backlog")));
        Assert.Equal("", Git(ws, "status", "--porcelain"));
        Assert.False(File.Exists(Path.Combine(ws, ".factory", "renumbered")));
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
        Stops(says);
    }

    [Fact]
    public void Refuses_a_repo_with_a_backlog_folder_an_edited_config_or_a_board_that_commits_by_itself()
    {
        if (Skip) return;
        AtSpecs();
        void Push()
        {
            CommitAll(repo);
            Git(repo, "push", "-q");
        }
        Put(repo, "backlog/ours.md", "x\n");
        Push();
        Stops("Nothing changed\n  backlog/ours.md");
        Git(repo, "rm", "-q", "backlog/ours.md");
        Put(repo, "docs/agents/standards.md", "Ours.\n");
        Push();
        Stops("\n  docs/agents/standards.md");
        Git(repo, "revert", "--no-commit", "HEAD");
        CommitAll(repo);
        Git(repo, "push", "-q");
        File.WriteAllText(Path.Combine(ws, "backlog", "config.yml"), Read(ws, "backlog/config.yml").Replace("auto_commit: false", "auto_commit: true"));
        CommitAll(ws);
        Stops("backlog config set autoCommit false");
    }

    [Fact]
    public void Names_what_the_new_board_does_not_know_and_numbers_that_mean_another_item_there()
    {
        if (Skip) return;
        AtNone();
        Commits(() =>
        {
            Items();
            var config = Path.Combine(ws, "backlog", "config.yml");
            File.WriteAllText(config, File.ReadAllText(config).Replace("labels: []", "labels: [\"bug\"]"));
            Backlog(ws, "task", "create", "-l", $"{Id},bug", "--ac", "Fixed", "--dep", "WS-1", "--", "Fix it");
            Backlog(ws, "decision", "edit", "decision-3", "--context", "As decision-1 says.");
        });

        var r = Runs("full");

        Assert.Contains("label bug on TASK-3 names no OpenSpec change, repo or configured label", r.Stdout);
        Assert.Contains("do not go across boards: WS-7 depends on WS-1", r.Stdout);
        Assert.Contains("by a number that is another item's on teensypilot's", r.Stdout);
        Assert.Contains(": As decision-1 says.", r.Stdout);
    }
}
