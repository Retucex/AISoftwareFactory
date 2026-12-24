using Factory.Cli;

namespace Factory.Tests;

/// <summary>`factory footprint &lt;repo&gt; none` on a repo at specs, end to end (change move-footprint, footprint-move spec).</summary>
public sealed class FootprintMoveTests : FootprintTestBase
{
    const string Branch = "factory-footprint-none";
    string Target => Path.Combine(ws, "targets", Id);

    [Fact]
    public void Moves_every_factory_file_to_the_workspace_and_leaves_a_branch_to_review()
    {
        if (Skip) return;
        AtSpecs();
        Assert.Contains("<!-- groma:start -->", Read(repo, "CLAUDE.md"));
        Put(repo, "groma/.groma-state/.gitignore", "*\n");
        var (refs, remote) = (Git(repo, "for-each-ref"), Git(origin, "for-each-ref"));
        var wsHead = Git(ws, "rev-parse", "HEAD");
        string[] moved = ["GLOSSARY.md", "openspec/config.yaml", "openspec/specs/motor/spec.md", "openspec/changes/add-imu/proposal.md", "groma/project.md", "groma/config.json"];
        var texts = moved.Select(f => Read(repo, f)).ToList();

        var r = Move();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        // A new branch at the default branch's commit, with uncommitted edits; nothing else in git moved, here or there.
        Assert.Equal(Branch, Git(repo, "rev-parse", "--abbrev-ref", "HEAD").Trim());
        Assert.Equal(refs.Split('\n').Order(), Git(repo, "for-each-ref").Split('\n').Where(l => !l.EndsWith($"refs/heads/{Branch}")).Order());
        Assert.Equal(remote, Git(origin, "for-each-ref"));
        Assert.Equal(Git(repo, "rev-parse", "main"), Git(repo, "rev-parse", Branch));
        Assert.Equal("", Git(repo, "config", $"branch.{Branch}.merge"));
        Assert.Equal(wsHead, Git(ws, "rev-parse", "HEAD"));
        Assert.NotEqual("", Git(ws, "status", "--porcelain"));
        Assert.Contains($"Review branch {Branch} in {repo}", r.Stdout);
        Assert.Contains($"push -u origin {Branch}) and open a pull request to main", r.Stdout);

        // The repo keeps its own files alone, and the team's rules without groma's block.
        Assert.Equal([".git", ".groma", "CLAUDE.md", "main.c"], Directory.GetFileSystemEntries(repo).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.Equal(TeamRules, Read(repo, "CLAUDE.md"));

        // The workspace has them, unchanged, with the skills' config written for none and the playbook as it was.
        Assert.Equal(texts, moved.Select(f => Read(Target, f)));
        Assert.False(Directory.Exists(Path.Combine(Target, "groma", ".groma-state")));
        Assert.Equal("# Playbook\n\nAsk first.\n", Read(Target, "agents/playbook.md"));
        Assert.Contains("footprint `none`", Read(Target, "agents/domain.md"));
        Assert.Contains("TP-", Read(Target, "agents/issue-tracker.md"));
        Assert.Contains($"ok    targets/{Id}/agents/domain.md is current\n", In(ws, "refresh", "--check").Stdout);
        Assert.Contains("targets/teensypilot/agents/domain.md", Read(ws, ".factory/rendered"));
        Assert.Equal($"kind: personal\ntoolkit: {version}\nstores:   # stores\n  - id: {Id}\n    path: targets/{Id}\n", Read(ws, "factory.yml"));
        var doc = Read(ws, Doc);
        Assert.Contains("\ndescription: TeensyPilot: product repo, footprint none.\n", doc);
        Assert.Contains($"\nfootprint: none\nstore: {Id}\n", doc);
        Assert.Contains($"glossary and the skills' config are in this workspace's `targets/{Id}/`", doc);
        Assert.DoesNotContain("are in the repo", doc);
        Assert.DoesNotContain("\nmap:", doc);
        Assert.Equal(Path.Combine(Target, "groma"), new FileInfo(Path.Combine(repo, ".groma")).LinkTarget);
        Assert.Contains(".groma\n", Read(repo, ".git/info/exclude"));

        // Before the merge, on whichever branch: the workspace's tasks and change, and the guard.
        PassesChecks();
        CommitAll(repo);
        Git(repo, "switch", "-q", "main");
        foreach (var checkout in new[] { repo, worktree })
        {
            var next = In(checkout, "next");
            Assert.Contains("TP-1", next.Stdout);
            Assert.Contains($"  {Id}: {Target}\n", next.Stdout);
            var file = Path.Combine(checkout, "openspec", "specs", "new", "spec.md");
            Assert.Equal(2, run.RunWith(checkout, $$$"""{"tool_input":{"file_path":"{{{file}}}"}}""", Env, "hook", "guard").ExitCode);
        }

        Git(repo, "switch", "-q", Branch);
        Merge(Branch);
        Assert.Equal(["CLAUDE.md", "main.c"], Git(repo, "ls-files").Split('\n', StringSplitOptions.RemoveEmptyEntries));
        PassesChecks();
        CommitAll(ws);
        Assert.Contains("is at footprint none already", Move().Stdout);
    }

    [Fact]
    public void Works_from_the_remotes_default_branch_when_the_local_one_is_behind_and_another_is_checked_out()
    {
        if (Skip) return;
        AtSpecs();
        var other = Path.Combine(run.Root, "other");
        Git(run.Root, "clone", "-q", origin, other);
        Put(other, "openspec/specs/motor/spec.md", "# motor, changed\n");
        CommitAll(other);
        Git(other, "push", "-q");
        Git(repo, "switch", "-q", "-c", "mine");
        Git(repo, "branch", Branch); // the name is taken
        var main = Git(repo, "rev-parse", "main");

        var r = In(repo, "footprint", Id, "none"); // the workspace is found from the repo too

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Equal("# motor, changed\n", Read(Target, "openspec/specs/motor/spec.md"));
        Assert.Equal(main, Git(repo, "rev-parse", "main"));
        Assert.Equal(Branch + "-2", Git(repo, "rev-parse", "--abbrev-ref", "HEAD").Trim());
        Assert.DoesNotContain("does not have", r.Stdout);
    }

    [Fact]
    public void Names_commits_on_the_local_default_branch_that_were_never_pushed()
    {
        if (Skip) return;
        AtSpecs();
        Put(repo, "openspec/specs/motor/spec.md", "# motor, mine\n");
        CommitAll(repo);

        var r = Move();

        Assert.Equal("# motor\n", Read(Target, "openspec/specs/motor/spec.md"));
        Assert.Contains("warn  your local main has 1 commit(s) on these files that origin/main does not have", r.Stdout);
    }

    [Fact]
    public void Stops_when_the_fetch_fails_and_works_from_the_local_branch_without_a_remote()
    {
        if (Skip) return;
        AtSpecs();
        Directory.Move(origin, origin + ".gone");
        Refuses("cannot reach the remote origin");

        // The repo doc's URL goes too: a checkout whose origin is not the doc's does not count.
        Git(repo, "remote", "remove", "origin");
        File.WriteAllText(Path.Combine(ws, Doc), Read(ws, Doc).Replace($"resource: {origin}\n", "resource:\n"));
        CommitAll(ws);
        Git(repo, "switch", "-q", "-c", "mine");
        Put(repo, "main.c", "int main() { return 1; }\n");
        CommitAll(repo);

        var r = Move();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Equal("int main() {}\n", Read(repo, "main.c"));
        Assert.Contains("3. Merge it into main", r.Stdout);
        PassesChecks();
    }

    [Fact]
    public void Refuses_uncommitted_changes_in_the_repo_or_the_workspace()
    {
        if (Skip) return;
        AtSpecs();
        Put(repo, "openspec/changes/draft/proposal.md", "## Why\n");
        Git(repo, "config", "status.showUntrackedFiles", "no");
        Refuses($"teensypilot has uncommitted changes ({repo})");
        CommitAll(repo);

        Put(ws, "knowledge/ideas/x.md", "x\n");
        Refuses($"the workspace has uncommitted changes ({ws})");
    }

    [Fact]
    public void Refuses_a_task_in_progress_here_in_another_worktree_or_on_a_branch()
    {
        if (Skip) return;
        AtSpecs();
        SetTask(Target, "TP-1", "In Progress", "add-imu");
        CommitAll(ws);
        Refuses("TP-1 is In Progress here");
        SetTask(Target, "TP-1", "To Do", "add-imu");
        // In a workspace older than the repos' boards, a task may be on its own.
        SetTask(ws, "WS-1", "In Progress", "teensypilot");
        CommitAll(ws);
        Refuses("WS-1 is In Progress here");
        SetTask(ws, "WS-1", "Done", "teensypilot");
        // Another repo's work does not count.
        SetTask(ws, "WS-2", "In Progress", "other");
        CommitAll(ws);

        var elsewhere = Path.Combine(run.Root, "ws-imu");
        Git(ws, "worktree", "add", "-q", "-b", "build-imu", elsewhere);
        SetTask(Path.Combine(elsewhere, "targets", Id), "TP-1", "In Progress", "add-imu");
        Refuses($"TP-1 is In Progress in worktree {elsewhere} on build-imu");

        CommitAll(elsewhere);
        Git(ws, "worktree", "remove", elsewhere);
        Refuses("TP-1 is In Progress in branch build-imu");

        Git(ws, "branch", "-D", "build-imu");
        Assert.Equal(0, Move().ExitCode);
        Assert.True(File.Exists(Path.Combine(Target, "openspec", "changes", "add-imu", "proposal.md")));
    }

    [Fact]
    public void Refuses_with_no_checkout_another_toolkit_version_or_an_unknown_repo_or_footprint()
    {
        if (Skip) return;
        AtSpecs();
        var before = State();
        var r = In(ws, "footprint", "pilot", "none");
        Assert.Equal((1, $"factory: footprint: no repo pilot is registered in {ws}; registered: {Id}\n"), (r.ExitCode, r.Stderr));
        Assert.Equal(1, In(ws, "footprint", "--no-map", Id, "full").ExitCode);
        Assert.Equal(1, In(ws, "footprint", Id, "half").ExitCode);
        Assert.Contains("nothing to move", In(ws, "footprint", Id, "specs").Stdout);
        Assert.Equal(before, State());

        var checkouts = Path.Combine(run.Home, ".config", "factory", "checkouts");
        var recorded = File.ReadAllText(checkouts);
        File.WriteAllText(checkouts, "");
        Refuses("this machine has no checkout of teensypilot recorded");
        File.WriteAllText(checkouts, recorded);

        File.WriteAllText(Path.Combine(ws, "factory.yml"), Read(ws, "factory.yml").Replace(version, "0.0.1"));
        CommitAll(ws);
        Refuses("run factory refresh");
    }

    [Fact]
    public void Refuses_when_a_place_the_move_needs_is_taken()
    {
        if (Skip) return;
        AtSpecs();
        Put(repo, ".groma", "mine\n");
        File.AppendAllText(Path.Combine(repo, ".git", "info", "exclude"), ".groma\n");
        Refuses(".groma is in the way");
        File.Delete(Path.Combine(repo, ".groma"));

        File.WriteAllText(Path.Combine(run.Home, "stores"), $"{Id}\t{run.Root}/elsewhere\n");
        Refuses($"OpenSpec has a store {Id} on this machine, at {run.Root}/elsewhere");
        File.Delete(Path.Combine(run.Home, "stores"));

        Put(ws, $"targets/{Id}/notes.md", "x\n");
        CommitAll(ws);
        Refuses($"targets/{Id} exists");
    }

    [Fact]
    public void Refuses_when_the_default_branch_has_no_specs_yet()
    {
        if (Skip) return;
        AtSpecs();
        Git(repo, "rm", "-rq", "openspec");
        CommitAll(repo);
        Git(repo, "push", "-q");
        Refuses("merge it first");
    }

    [Fact]
    public void Edited_skills_config_stops_the_move_without_a_terminal_and_is_shown_and_asked_about_in_one()
    {
        if (Skip) return;
        AtSpecs();
        Put(repo, "docs/agents/standards.md", Read(repo, "docs/agents/standards.md") + "\nNo globals.\n");
        CommitAll(repo);
        Git(repo, "push", "-q");
        Refuses("\n  docs/agents/standards.md\n");
        if (!FactoryRun.HasTerminal) return;

        var before = State();
        var r = run.RunInTerminal("n\n", Env, "footprint", Id, "none");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("\n-No globals.\n", r.Stdout);
        Assert.Equal(before, State());

        r = run.RunInTerminal("y\n", Env, "footprint", Id, "none");
        Assert.True(r.ExitCode == 0, r.Stdout);
        Assert.DoesNotContain("No globals", Read(Target, "agents/standards.md"));
    }

    [Fact]
    public void No_map_drops_the_map_and_adds_no_link()
    {
        if (Skip) return;
        AtSpecs();
        var exclude = Read(repo, ".git/info/exclude");

        var r = Move("--no-map");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Equal([".git", "CLAUDE.md", "main.c"], Directory.GetFileSystemEntries(repo).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.Equal(TeamRules, Read(repo, "CLAUDE.md"));
        Assert.Equal(exclude, Read(repo, ".git/info/exclude"));
        Assert.False(Directory.Exists(Path.Combine(Target, "groma")));
        Assert.Contains("\nmap: none\n", Read(ws, Doc));
        PassesChecks();
    }

    [Fact]
    public void A_repo_with_no_map_on_purpose_stays_without_one()
    {
        if (Skip) return;
        AtSpecs("--no-map");
        Put(repo, "groma/rom.c", "the team's own folder\n");
        CommitAll(repo);
        Git(repo, "push", "-q");

        var r = Move();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("\nmap: none\n", Read(ws, Doc));
        Assert.False(Path.Exists(Path.Combine(repo, ".groma")));
        Assert.True(File.Exists(Path.Combine(repo, "groma", "rom.c")));
        PassesChecks();
    }

    [Fact]
    public void Keeps_the_teams_tracker_and_project()
    {
        if (Skip) return;
        AtSpecs("--tracker", "github", "--tracker-project", "github.com/acme/TeensyPilot");

        var r = Move();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("\ntracker: github\ntracker_project: github.com/acme/TeensyPilot\n", Read(ws, Doc));
        Assert.Contains("the team's issue tracker (`github`, `github.com/acme/TeensyPilot`) owns the status", Read(ws, Doc));
        var tracker = Read(Target, "agents/issue-tracker.md");
        Assert.Contains("gh issue create --repo github.com/acme/TeensyPilot", tracker);
        Assert.Contains(ws, tracker);
        PassesChecks();
    }

    [Fact]
    public void Files_git_ignores_are_left_and_named_and_the_owners_words_in_the_repo_doc_stay()
    {
        if (Skip) return;
        AtSpecs("--description", "Flight controller");
        File.AppendAllText(Path.Combine(repo, ".git", "info", "exclude"), "*.local\n");
        Put(repo, "openspec/notes.local", "mine\n");
        var doc = Read(ws, Doc);
        var where = doc[doc.IndexOf("Specs, glossary", StringComparison.Ordinal)..].Split('\n')[0];
        File.WriteAllText(Path.Combine(ws, Doc), doc.Replace("## What it is\n", "## What it is\n\nA quadcopter.\n").Replace(where, "Ask Kim."));
        CommitAll(ws);

        var r = Move();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Equal("mine\n", Read(repo, "openspec/notes.local"));
        Assert.False(File.Exists(Path.Combine(repo, "openspec", "config.yaml")));
        Assert.Contains("openspec/ still holds files git ignores", r.Stdout);
        doc = Read(ws, Doc);
        Assert.Contains("\ndescription: Flight controller\n", doc);
        Assert.Contains("\n\nA quadcopter.\n", doc);
        Assert.Contains("\nAsk Kim.\n", doc);
        Assert.Contains("check its How to get context", r.Stdout);
    }

    const string Block = "<!-- groma:start -->\n## Groma\n<!-- groma:end -->";

    [Theory]
    [InlineData("# Rules\n\n" + Block + "\n", "# Rules\n")]
    [InlineData("# Rules\n\n" + Block + "\n\n## More\n", "# Rules\n\n## More\n")]
    [InlineData(Block + "\n", "")]
    [InlineData("# Rules\n\n" + Block, "# Rules\n")]
    [InlineData("# Rules\n", "# Rules\n")]
    [InlineData("# Rules\n<!-- groma:start -->\nno end\n", "# Rules\n<!-- groma:start -->\nno end\n")]
    public void Only_gromas_block_goes(string before, string after)
    {
        Assert.Equal(after, GromaMap.WithoutBlock(before));
        Assert.Equal(after.Replace("\n", "\r\n"), GromaMap.WithoutBlock(before.Replace("\n", "\r\n")));
    }
}
