using System.Text.Json.Nodes;
using Factory.Cli;

namespace Factory.Tests;

// End to end: a registered repo with no origin, found by the checkout this machine recorded, its worktrees, and what
// happens when it moves or gets an origin (decision-23 point 4, spec repo-lookup). `notes` is registered at none.
public sealed class LocalRepoTests : RepoTestBase
{
    string Ws => run.Workspace;
    string Notes => Path.Combine(run.Home, "src", "notes");
    string CheckoutList => Path.Combine(run.Home, ".config", "factory", "checkouts");
    string NotesDoc => Path.Combine(Ws, "knowledge", "repos", "notes.md");

    public LocalRepoTests()
    {
        ListWorkspaces(ws2, Ws);
        File.WriteAllText(Path.Combine(Ws, "CLAUDE.md"), "Canary: WS-ALPHA\n");
        Directory.CreateDirectory(Path.Combine(Ws, "backlog", "tasks"));
        File.WriteAllText(Path.Combine(Ws, "backlog", "config.yml"), "default_status: \"To Do\"\nstatuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        File.WriteAllText(Path.Combine(Ws, "backlog", "tasks", "w-1 - x.md"), "---\nid: W-1\ntitle: Sort them\nstatus: To Do\nlabels: [notes, sorting]\ndependencies: []\n---\n");
        Directory.CreateDirectory(Path.Combine(Ws, "knowledge", "notices"));
        File.WriteAllText(Path.Combine(Ws, "knowledge", "notices", "quiet.md"), FactoryRun.Doc("type: notice", "title: Quiet week", "status: active", "repos: [notes]"));
        NewRepo(Notes);
        RepoDoc("notes", "");
        Record("notes", Notes);
    }

    static string NewRepo(string dir, string? origin = null)
    {
        Directory.CreateDirectory(dir);
        Git(dir, "init", "-q");
        if (origin is not null) Git(dir, "remote", "add", "origin", origin);
        return dir;
    }

    void RepoDoc(string id, string url, string footprint = "none") =>
        File.WriteAllText(Path.Combine(Ws, "knowledge", "repos", $"{id}.md"),
            FactoryRun.Doc("type: repo", $"title: {id}", "description: A repo.", "status: active", $"resource: {url}".TrimEnd(), $"footprint: {footprint}"));

    void Record(string id, string path) => File.AppendAllText(CheckoutList, $"{Ws}\t{id}\t{path}\n");

    string[] Recorded() => File.ReadAllLines(CheckoutList);

    string Worktree()
    {
        Git(Notes, "-c", "user.name=t", "-c", "user.email=t@example.com", "commit", "-q", "--allow-empty", "-m", "c");
        var tree = Path.Combine(run.Root, "elsewhere", "tree");
        Git(Notes, "worktree", "add", "-q", tree);
        return tree;
    }

    /// <summary>Moves the folder of notes and returns its new path.</summary>
    string Move()
    {
        var to = Path.Combine(run.Home, "new", "notes");
        Directory.CreateDirectory(Path.GetDirectoryName(to)!);
        Directory.Move(Notes, to);
        return to;
    }

    RunResult In(string dir, params string[] args) => FactoryIn(dir, [], null, args);

    RunResult Hook(string which, string dir, string? file = null) => FactoryIn(run.Root, [], new JsonObject
    {
        ["cwd"] = dir,
        ["tool_input"] = file is null ? null : new JsonObject { ["file_path"] = Path.Combine(dir, file) },
    }.ToJsonString(), "hook", which);

    void AssertFound(string dir)
    {
        var session = Hook("session-start", dir);
        Assert.Equal((0, ""), (session.ExitCode, session.Stderr));
        Assert.StartsWith($"This repo is registered in the factory workspace {Ws} as {NotesDoc} (footprint: none).\n", session.Stdout);
        Assert.Contains("Canary: WS-ALPHA", session.Stdout);
        Assert.Contains("## Quiet week", Hook("notices", dir).Stdout);
        Assert.Contains("## Quiet week", In(dir, "notices").Stdout);

        var next = In(dir, "next");
        Assert.Equal((0, ""), (next.ExitCode, next.Stderr));
        Assert.Contains("  W-1       Sort them", next.Stdout);
        Assert.Contains($"  checkout: {dir}\n", In(dir, "work", "W-1").Stdout);

        var guard = Hook("guard", dir, Path.Combine("openspec", "specs", "a.md"));
        Assert.Equal(2, guard.ExitCode);
        Assert.Contains($"registered at footprint none in {Ws}", guard.Stderr);
        Assert.Equal(0, Hook("guard", dir, "main.c").ExitCode);
    }

    [Fact]
    public void A_repo_with_no_origin_is_found_by_its_recorded_checkout()
    {
        var sub = Directory.CreateDirectory(Path.Combine(Notes, "a", "b")).FullName;
        AssertFound(Notes);
        Assert.Contains("Canary: WS-ALPHA", Hook("session-start", sub).Stdout);
        // Those that write or read the workspace find it too.
        var change = Directory.CreateDirectory(Path.Combine(Ws, "targets", "notes", "openspec", "changes", "sorting")).FullName;
        Assert.Equal($"Wrote {Path.Combine(change, "tasks.md")} (1 tasks, 0 done)\n", In(sub, "tasks-md", "sorting").Stdout);
        if (Skip) return; // index runs the stub tools
        In(sub, "index");
        Assert.True(File.Exists(Path.Combine(Ws, "knowledge", "index.md")));
    }

    [Fact]
    public void A_worktree_of_it_is_the_same_repo() => AssertFound(Worktree());

    [Fact]
    public void Another_repo_with_no_origin_is_not_it()
    {
        var other = NewRepo(Path.Combine(Notes, "inner"));
        Assert.Equal((0, "", ""), Hook("session-start", other) is var r ? (r.ExitCode, r.Stdout, r.Stderr) : default);
        Assert.Equal(0, Hook("guard", other, "GLOSSARY.md").ExitCode);
        // notes is where it was recorded, so it is not offered.
        Assert.Equal($"factory: next: no workspace on this machine registers {other}; add it with: factory register {other}\n", In(other, "next").Stderr);
    }

    [Fact]
    public void Origin_decides_for_a_repo_that_has_one()
    {
        RepoDoc("app", "https://github.com/acme/app");
        var app = NewRepo(Path.Combine(run.Home, "src", "app"), "git@github.com:acme/app.git");
        Assert.Contains("knowledge", Hook("session-start", app).Stdout);
        Assert.Equal(0, In(app, "next").ExitCode);

        // A repo of another origin where app was recorded is not app.
        var fork = NewRepo(Path.Combine(run.Home, "src", "fork"), "git@github.com:other/app.git");
        Record("app", fork);
        Assert.Equal("", Hook("session-start", fork).Stdout);
    }

    [Fact]
    public void A_moved_repo_is_named_by_every_command_that_does_not_find_it()
    {
        RepoDoc("app", "https://github.com/acme/app"); // has a URL, so never the one meant
        Record("app", Path.Combine(run.Home, "gone"));
        var moved = Move();
        var fix = $"\nif it is notes, which was in {Notes}, record where it is now: factory register {moved} --name notes\n";

        foreach (var args in new string[][] { ["next"], ["links", "W-1"], ["notices"], ["index"], ["tasks-md", "x"], ["work", "W-9"] })
        {
            var r = In(moved, args);
            Assert.NotEqual(0, r.ExitCode);
            Assert.Contains(fix, r.Stderr);
            Assert.DoesNotContain("--name app", r.Stderr);
        }
        Assert.Equal((0, ""), Hook("session-start", moved) is var s ? (s.ExitCode, s.Stdout) : default);
        // A task of it is still found, with the way to record the checkout.
        Assert.Contains("factory register <path to its checkout> --name notes", In(moved, "work", "W-1").Stdout);
    }

    [Fact]
    public void Registering_a_moved_repo_by_its_name_only_records_the_path()
    {
        var moved = Move();
        var before = Snapshot(Ws);

        var r = In(run.Home, "register", moved, "--name", "notes");

        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.Equal(before, Snapshot(Ws));
        Assert.Equal([$"{Ws}\tnotes\t{moved}"], Recorded());
        AssertFound(moved);
    }

    [Fact]
    public void Another_project_does_not_take_the_name()
    {
        var other = NewRepo(Path.Combine(run.Home, "other"));
        var cloned = NewRepo(Path.Combine(run.Home, "cloned"), "https://example.com/acme/cloned.git");
        var before = Recorded();

        var r = In(run.Home, "register", other, "--name", "notes");
        Assert.NotEqual(0, r.ExitCode);
        Assert.Contains($"notes is already registered in {Ws} (knowledge/repos/notes.md), and its recorded checkout {Notes} is still there", r.Stderr);

        // One with an origin is not taken for notes, also when notes is gone.
        Move();
        r = In(run.Home, "register", cloned, "--name", "notes");
        Assert.NotEqual(0, r.ExitCode);
        Assert.Contains($"with no origin, and {cloned} has one; if it is the same repo, set resource: https://example.com/acme/cloned.git", r.Stderr);
        Assert.Equal(before, Recorded());
    }

    [Fact]
    public void A_repo_with_an_origin_is_recorded_again_only_with_the_same_one()
    {
        RepoDoc("app", "https://github.com/acme/app");
        var app = NewRepo(Path.Combine(run.Home, "clone"), "git@github.com:acme/app.git");
        var fork = NewRepo(Path.Combine(run.Home, "fork"), "git@github.com:other/app.git");

        // No checkout of it was recorded here, as on a second machine.
        var r = In(run.Home, "register", app, "--name", "app");
        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.Contains($"{Ws}\tapp\t{app}", Recorded());

        foreach (var (dir, why) in new[] { (fork, "not git@github.com:other/app.git"), (NewRepo(Path.Combine(run.Home, "bare")), "has no origin") })
        {
            r = In(run.Home, "register", dir, "--name", "app");
            Assert.NotEqual(0, r.ExitCode);
            Assert.Contains(why, r.Stderr);
        }
        Assert.Contains($"{Ws}\tapp\t{app}", Recorded());
    }

    [Fact]
    public void A_name_two_workspaces_use_needs_the_workspace()
    {
        File.Copy(NotesDoc, Path.Combine(ws2, "knowledge", "repos", "notes.md"));
        var moved = Move();

        Assert.Contains("name the one you mean with --workspace", In(run.Home, "register", moved, "--name", "notes").Stderr);
        Assert.Equal(0, In(run.Home, "register", moved, "--name", "notes", "--workspace", Ws).ExitCode);
        AssertFound(moved);
    }

    [Fact]
    public void A_registered_repo_is_not_registered_a_second_time()
    {
        RepoDoc("app", "https://github.com/acme/app");
        var app = NewRepo(Path.Combine(run.Home, "clone"), "git@github.com:acme/app.git");

        var r = In(run.Home, "register", app, "--workspace", ws2);
        Assert.NotEqual(0, r.ExitCode);
        Assert.Contains($"git@github.com:acme/app.git is already registered in {Ws} (knowledge/repos/app.md); if this is it, record where it is on this machine: factory register {app} --name app\n", r.Stderr);

        r = In(run.Home, "register", Notes, "--workspace", ws2, "--name", "diary");
        Assert.NotEqual(0, r.ExitCode);
        Assert.Contains($"{Notes} is already registered in {Ws} (knowledge/repos/notes.md)\n", r.Stderr);

        // Moved, and registered as if it were new: the way to record it is named.
        var moved = Move();
        r = In(run.Home, "register", moved, "--workspace", Ws);
        Assert.NotEqual(0, r.ExitCode);
        Assert.Contains($"factory register {moved} --name notes\n", r.Stderr);
        Assert.False(File.Exists(Path.Combine(ws2, "knowledge", "repos", "diary.md")));
    }

    [Fact]
    public void Register_warns_that_a_repo_with_no_origin_is_found_by_its_folder()
    {
        if (Skip) return;
        var diary = NewRepo(Path.Combine(run.Home, "diary"));

        var r = In(run.Home, "register", diary, "--workspace", Ws, "--no-map");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("after moving the folder, run: factory register <path> --name diary; once it has an origin, set resource: in knowledge/repos/diary.md", r.Stdout);
        Assert.Contains($"as {Path.Combine(Ws, "knowledge", "repos", "diary.md")} (footprint: none)", Hook("session-start", diary).Stdout);
    }

    [Fact]
    public void An_origin_gained_later_is_reported_with_the_url_to_set()
    {
        if (Skip) return;
        const string Url = "https://example.com/me/notes.git";
        Assert.DoesNotContain("now has an origin", In(Ws, "index").Stdout);
        Git(Notes, "remote", "add", "origin", Url);
        var warning = $"warn  knowledge/repos/notes.md: the repo now has an origin, so sessions and commands find it only by that; set resource: {Url}\n";

        var r = In(Ws, "index", "--check");
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains(warning, r.Stdout);
        Assert.Contains(warning, In(Ws, "index").Stdout);
        var set = $"notes, registered before it had an origin: set resource: {Url} in {NotesDoc}\n";
        Assert.Contains(set, In(Notes, "next").Stderr);
        Assert.Contains($"before it had an origin; set resource: {Url} in {NotesDoc}\n", In(run.Home, "register", Notes, "--workspace", ws2).Stderr);
        Assert.Contains("No unregistered git repos", In(run.Home, "register", "--all", Path.Combine(run.Home, "src")).Stdout);

        RepoDoc("notes", Url);
        Assert.DoesNotContain("now has an origin", In(Ws, "index").Stdout);
        AssertFound(Notes);
    }

    [Fact]
    public void Map_takes_its_path_and_a_worktree_leaves_the_record_alone()
    {
        if (Skip) return;
        StubGroma();
        var before = Recorded();

        foreach (var dir in new[] { Notes, Worktree() })
        {
            var r = In(dir, "map", ".");
            Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
            Assert.Contains($"notes ({dir}, footprint none)", r.Stdout);
        }
        Assert.Equal(before, Recorded());

        var moved = Move();
        Assert.Contains($"factory register {moved} --name notes\n", In(moved, "map", ".").Stderr);
        Assert.Contains("notes: skipped, no checkout known on this machine (run factory register <path to its checkout> --name notes once)", In(Ws, "map").Stdout);
    }
}
