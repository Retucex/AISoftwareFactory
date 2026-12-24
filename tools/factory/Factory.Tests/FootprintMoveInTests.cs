using Factory.Cli;
using Factory.Cli.Commands;

namespace Factory.Tests;

/// <summary>`factory footprint &lt;repo&gt; specs` on a repo at none, end to end: the two runs of a move into the repo (change move-footprint, footprint-move spec).</summary>
public sealed class FootprintMoveInTests : FootprintTestBase
{
    const string Branch = "factory-footprint-specs", Record = ".factory/moves/teensypilot", Block = "<!-- groma:start -->\nUse groma.\n<!-- groma:end -->\n";
    string Target => Path.Combine(ws, "targets", Id);

    RunResult ToSpecs(params string[] args) => In(ws, ["footprint", Id, "specs", .. args]);

    /// <summary>The first run, which must succeed, with its record committed in the workspace.</summary>
    RunResult Prepared()
    {
        var r = ToSpecs();
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        CommitAll(ws);
        return r;
    }

    string Stops(string why, params string[] args)
    {
        var before = State();
        var r = ToSpecs(args);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains(why, r.Stderr);
        Assert.Equal(before, State());
        return r.Stdout;
    }

    [Fact]
    public void The_first_run_puts_the_files_on_a_branch_and_the_run_after_the_merge_finishes_the_move()
    {
        if (Skip) return;
        AtNone();
        Put(ws, $"targets/{Id}/groma/.groma-state/.gitignore", "*\n");
        string[] same = ["GLOSSARY.md", "openspec/config.yaml", "openspec/specs/motor/spec.md", "openspec/changes/add-imu/proposal.md", "groma/project.md", "groma/config.json"];
        var texts = same.Select(f => Read(Target, f)).ToList();
        var (refs, remote, exclude) = (Git(repo, "for-each-ref"), Git(origin, "for-each-ref"), Read(repo, ".git/info/exclude"));

        var r = ToSpecs();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        // The workspace has one new file, and the footprint is as it was.
        Assert.Equal(Record, Git(ws, "ls-files", "--others", "--modified", "--deleted", "--exclude-standard").Trim());
        Assert.Contains($"\nbranch {Branch}\n", Read(ws, Record));
        // The repo has a new branch at the default branch's commit, with uncommitted edits.
        Assert.Equal(Branch, Git(repo, "rev-parse", "--abbrev-ref", "HEAD").Trim());
        Assert.Equal(refs.Split('\n').Order(), Git(repo, "for-each-ref").Split('\n').Where(l => !l.EndsWith($"refs/heads/{Branch}")).Order());
        Assert.Equal(remote, Git(origin, "for-each-ref"));
        Assert.Equal(Git(repo, "rev-parse", "main"), Git(repo, "rev-parse", Branch));
        Assert.Contains($"Review branch {Branch} in {repo}", r.Stdout);
        Assert.Contains($"Finish the move:  factory footprint --workspace {ws} {Id} specs", r.Stdout);
        Assert.Equal(texts, same.Select(f => Read(repo, f)));
        Assert.Equal("# Playbook\n\nAsk first.\n", Read(repo, "docs/agents/playbook.md"));
        Assert.Equal(new FootprintLayout(Path.Combine(FactoryRun.ToolkitDir, "templates"), new RegisteredRepo(Id, "TeensyPilot", ws, repo, null), "specs").AgentDocs().Select(d => d.Text),
            new[] { "triage-labels.md", "domain.md", "standards.md" }.Select(f => Read(repo, "docs/agents/" + f)));
        Assert.False(File.Exists(Path.Combine(repo, "docs", "agents", "issue-tracker.md")));
        Assert.False(Directory.Exists(Path.Combine(repo, ".openspec-store")) || Directory.Exists(Path.Combine(repo, "groma", ".groma-state")));
        Assert.Equal(TeamRules + "\n" + Block, Read(repo, "CLAUDE.md"));
        Assert.False(File.Exists(Path.Combine(repo, "AGENTS.md")));
        Assert.Equal(Path.Combine(Target, "groma"), new FileInfo(Path.Combine(repo, ".groma")).LinkTarget);
        Assert.Equal(exclude, Read(repo, ".git/info/exclude"));

        // The workspace is in charge until the merge.
        PassesChecks();
        Assert.Contains("TP-1", In(worktree, "next").Stdout);
        Stops("teensypilot has uncommitted changes");
        CommitAll(repo);
        Stops("the files are not on origin/main yet"); // the record not committed yet
        CommitAll(ws);
        Git(repo, "push", "-q", "origin", Branch);
        Assert.Contains("Merge branch " + Branch, In(ws, "footprint", Id, "specs", "--yes").Stderr);
        Stops("the files are not on origin/main yet");

        Merge(Branch);
        var head = Git(repo, "rev-parse", "HEAD");
        r = ToSpecs();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Equal(["backlog"], Directory.GetFileSystemEntries(Target).Select(Path.GetFileName));
        Assert.Contains($"targets/{Id}/ holds only the repo's board now", r.Stdout);
        Assert.False(File.Exists(Path.Combine(ws, Record)));
        Assert.Equal($"kind: personal\ntoolkit: {version}\nstores: []   # stores\n", Read(ws, "factory.yml"));
        Assert.DoesNotContain($"targets/{Id}/", Read(ws, ".factory/rendered"));
        Assert.Equal("", Read(run.Home, "stores"));
        var doc = Read(ws, Doc);
        Assert.Contains("\ndescription: TeensyPilot: product repo, footprint specs.\n", doc);
        Assert.Contains("\nfootprint: specs\n", doc);
        Assert.DoesNotContain("\nstore:", doc);
        Assert.Contains("are in the repo", doc);
        Assert.DoesNotContain($"targets/{Id}/`", doc);
        // Nothing in the repo changed but the link to the old map.
        Assert.Equal(head, Git(repo, "rev-parse", "HEAD"));
        Assert.Equal("", Git(repo, "status", "--porcelain"));
        Assert.False(Path.Exists(Path.Combine(repo, ".groma")));
        Assert.DoesNotContain(".groma", Read(repo, ".git/info/exclude"));
        Assert.Contains($"Branch {Branch} in {repo} is no longer needed", r.Stdout);
        PassesChecks(atNone: false);
        CommitAll(ws);
        Assert.Contains("is at footprint specs already", ToSpecs().Stdout);

        // And back again: what the two directions leave agrees.
        r = Move();
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Equal(TeamRules, Read(repo, "CLAUDE.md"));
        PassesChecks();
    }

    [Fact]
    public void Giving_the_present_footprint_drops_the_prepared_move()
    {
        if (Skip) return;
        AtNone();
        var workspace = Git(ws, "rev-parse", "HEAD^{tree}");
        Assert.Contains("nothing to move", Move().Stdout);
        ToSpecs();

        // At once, with nothing committed.
        var r = Move();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains($"Branch {Branch} in {repo} is no longer needed", r.Stdout);
        Assert.False(Directory.Exists(Path.Combine(ws, ".factory", "moves")));
        Assert.Equal("", Git(ws, "status", "--porcelain"));
        Assert.Contains("nothing to move", Move().Stdout);

        // Later, when both are committed; the next run then prepares again.
        CommitAll(repo);
        Git(repo, "switch", "-q", "main");
        Prepared();
        Assert.Equal(Branch + "-2", Git(repo, "rev-parse", "--abbrev-ref", "HEAD").Trim());
        r = Move();
        Assert.Contains($"Branch {Branch}-2 in {repo} is no longer needed", r.Stdout);
        CommitAll(ws);
        Assert.Equal(workspace, Git(ws, "rev-parse", "HEAD^{tree}"));
        PassesChecks();
    }

    [Fact]
    public void Changes_made_in_the_workspace_meanwhile_are_shown_and_stop_the_finish_until_confirmed()
    {
        if (Skip) return;
        AtNone();
        Prepared();
        Merge(Branch);
        Put(Target, "openspec/specs/motor/spec.md", "# motor, faster\n");
        Put(Target, "openspec/specs/baro/spec.md", "# baro\n");
        File.Delete(Path.Combine(Target, "agents", "playbook.md"));
        CommitAll(ws);

        var shown = Stops("run this again with --yes");
        Assert.Contains("\n-# motor\n+# motor, faster\n", shown);
        Assert.Contains("\n+# baro\n", shown);
        Assert.Contains("\n-Ask first.\n", shown);
        Assert.DoesNotContain("GLOSSARY", shown);

        if (FactoryRun.HasTerminal)
        {
            var before = State();
            var no = run.RunInTerminal("n\n", Env, "footprint", Id, "specs");
            Assert.Equal(1, no.ExitCode);
            Assert.Contains("\n+# motor, faster\n", no.Stdout);
            Assert.Equal(before, State());
            var yes = run.RunInTerminal("y\n", Env, "footprint", Id, "specs");
            Assert.True(yes.ExitCode == 0, yes.Stdout);
        }
        else Assert.Equal(0, ToSpecs("--yes").ExitCode);
        Assert.Equal(["backlog"], Directory.GetFileSystemEntries(Target).Select(Path.GetFileName));
    }

    [Fact]
    public void Yes_finishes_over_the_changes_and_goes_with_nothing_else()
    {
        if (Skip) return;
        AtNone();
        Stops("--yes goes with the run that finishes", "--yes");
        Prepared();
        Merge(Branch);
        Put(Target, "openspec/specs/motor/spec.md", "# motor, faster\n");
        CommitAll(ws);

        var r = ToSpecs("--yes");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("\n+# motor, faster\n", r.Stdout);
        Assert.Contains("\nfootprint: specs\n", Read(ws, Doc));
    }

    [Fact]
    public void Finishes_when_the_merged_change_was_archived_since_but_not_when_the_merge_was_reverted()
    {
        if (Skip) return;
        AtNone();
        Prepared();
        Merge(Branch);
        Git(repo, "rm", "-rq", "openspec", "docs", "GLOSSARY.md", "groma");
        CommitAll(repo);
        Git(repo, "push", "-q");
        Stops("the files are not on origin/main yet");

        Git(repo, "revert", "--no-commit", "HEAD");
        Commit(repo);
        Directory.CreateDirectory(Path.Combine(repo, "openspec", "changes", "archive"));
        Git(repo, "mv", "openspec/changes/add-imu", "openspec/changes/archive/2026-12-23-add-imu");
        CommitAll(repo);
        Git(repo, "push", "-q");
        // The checkout need not have it: the default branch does.
        Git(repo, "switch", "-q", "imu", "--ignore-other-worktrees");

        var r = ToSpecs();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("switch to main and pull", r.Stdout);
        Assert.Equal(["backlog"], Directory.GetFileSystemEntries(Target).Select(Path.GetFileName));
    }

    [Fact]
    public void A_repo_with_no_instructions_file_gets_one_with_the_block()
    {
        if (Skip) return;
        File.Delete(Path.Combine(repo, "CLAUDE.md"));
        AtNone();
        Prepared();
        Assert.Equal("\n" + Block, Read(repo, "AGENTS.md"));
        Assert.False(File.Exists(Path.Combine(repo, "CLAUDE.md")));
    }

    [Fact]
    public void A_repo_with_no_map_on_purpose_moves_without_one_and_keeps_its_tracker()
    {
        if (Skip) return;
        AtNone("--no-map", "--tracker", "github", "--tracker-project", "github.com/acme/TeensyPilot");
        Prepared();
        Assert.Equal(TeamRules, Read(repo, "CLAUDE.md"));
        Assert.False(Directory.Exists(Path.Combine(repo, "groma")));
        Assert.DoesNotContain(ws, Read(repo, "docs/agents/issue-tracker.md"));
        Merge(Branch);

        var r = ToSpecs();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("\nmap: none\n", Read(ws, Doc));
        Assert.Contains("\ntracker: github\ntracker_project: github.com/acme/TeensyPilot\n", Read(ws, Doc));
        PassesChecks(atNone: false);
    }

    [Fact]
    public void Refuses_when_the_repo_has_files_there_or_the_skills_config_was_edited()
    {
        if (Skip) return;
        AtNone();
        Put(Target, "agents/standards.md", Read(Target, "agents/standards.md") + "\nNo globals.\n");
        CommitAll(ws);
        Stops($"\n  targets/{Id}/agents/standards.md\n");
        Git(ws, "revert", "--no-commit", "HEAD");
        Commit(ws);

        File.AppendAllText(Path.Combine(repo, ".git", "info", "exclude"), "docs/\n");
        Put(repo, "docs/agents/playbook.md", "mine\n");
        Stops("has files git ignores where the move puts the workspace's; move them away first. Nothing changed\n  docs/agents/playbook.md");
        File.Delete(Path.Combine(repo, "docs", "agents", "playbook.md"));

        Put(repo, "glossary.md", "ours\n");
        CommitAll(repo);
        Git(repo, "push", "-q");
        Stops("Nothing changed\n  glossary.md");
        Git(repo, "rm", "-q", "glossary.md");
        CommitAll(repo);
        Git(repo, "push", "-q");

        // An ignored folder is no obstacle, but the person must hear that git add leaves it out.
        Assert.Contains("git add leaves them out unless you add them with -f:\n  docs/agents/domain.md", Prepared().Stdout);
    }

    [Fact]
    public void Files_of_the_workspace_that_are_not_part_of_the_move_stay_and_old_paths_are_named()
    {
        if (Skip) return;
        AtNone();
        Put(Target, "notes.md", "mine\n");
        Put(ws, "knowledge/ideas/x.txt", $"see targets/{Id}/openspec/specs/motor/spec.md\n");
        CommitAll(ws);
        Prepared();
        Merge(Branch);

        var r = ToSpecs();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Equal(["backlog", "notes.md"], Directory.GetFileSystemEntries(Target).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.Contains($"targets/{Id}/ still holds files", r.Stdout);
        Assert.Contains("whose files are in the repo now:\n  knowledge/ideas/x.txt\n", r.Stdout);
    }

    [Theory]
    [InlineData("stores:   # stores\n  - id: api\n    path: targets/api\n", "stores: []   # stores\n")]
    [InlineData("stores:\n  - id: shop\n    path: targets/shop\n  - id: api\n    path: targets/api\ntiers: x\n", "stores:\n  - id: shop\n    path: targets/shop\ntiers: x\n")]
    [InlineData("stores:\n- path: targets/api\n  id: api\n\n- id: api-2\n  path: p\n", "stores:\n\n- id: api-2\n  path: p\n")]
    [InlineData("stores: []\n", "stores: []\n")]
    [InlineData("kind: team\n", "kind: team\n")]
    public void Only_the_repos_store_leaves_factory_yml(string before, string after)
    {
        var file = Path.Combine(run.Root, "stores.yml");
        File.WriteAllText(file, before);
        RegisterCommand.RemoveStore(file, "api");
        Assert.Equal(after, File.ReadAllText(file));
    }
}
