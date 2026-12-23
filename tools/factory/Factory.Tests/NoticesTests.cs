using Factory.Cli.Okf;

namespace Factory.Tests;

// Reading one notice: text in, effective status out, no files.
public class NoticeTests
{
    static HashSet<string> Set(params string[] names) => new(names, StringComparer.OrdinalIgnoreCase);
    static readonly NoticeTargets Targets = new(Set("TASK-7", "TASK-41"), Set("TASK-41"), Set("migrate", "other"), Set("migrate"));

    internal static string Text(string title, string body, params string[] keys) =>
        $"---\ntype: notice\ntitle: {title}\n{string.Concat(keys.Select(k => k + "\n"))}---\n\n{body}\n";

    static Notice Read(params string[] keys) =>
        Notices.Read("n", Text("T", "Body.", keys), Targets, new DateOnly(2027, 3, 2))!;

    [Theory]
    [InlineData("switched off", "status: inactive")]
    [InlineData("switched off", "status: inactive", "until: TASK-41")]
    [InlineData("TASK-41 done", "status: active", "until: TASK-41")]
    [InlineData("change:migrate archived", "status: active", "until: change:migrate")]
    [InlineData("expired 2027-03-01", "status: active", "expires: 2027-03-01")]
    [InlineData("expired 2027-03-01", "status: active", "until: TASK-7", "expires: 2027-03-01")]
    public void Is_inactive_with_its_reason(string reason, params string[] keys) => Assert.Equal(reason, Read(keys).Reason);

    [Theory]
    [InlineData("none", "status: active")]
    [InlineData("TASK-7", "status: active", "until: TASK-7")]
    [InlineData("change:other", "status: active", "until: change:other")]
    [InlineData("2027-03-02", "status: active", "expires: 2027-03-02")] // its last day
    [InlineData("TASK-7, 2027-04-01", "status: active", "until: TASK-7", "expires: 2027-04-01")]
    public void Is_active_and_says_what_it_waits_on(string waitsOn, params string[] keys)
    {
        var n = Read(keys);
        Assert.Null(n.Reason);
        Assert.Equal(waitsOn, n.WaitsOn);
    }

    [Theory]
    [InlineData(false, "until: TASK-7")]
    [InlineData(false, "until: task-41")]
    [InlineData(false, "until: change:other")]
    [InlineData(false, "until: change:migrate")]
    [InlineData(false, "expires: 2027-04-01")]
    [InlineData(false, "until: soon")] // the form check reports it
    [InlineData(true, "until: TASK-4l")]
    [InlineData(true, "until: change:gone")]
    public void Knows_when_its_until_names_nothing(bool missing, string key)
    {
        var n = Read("status: active", key);
        Assert.Equal(missing, n.UntilMissing);
        if (missing) Assert.True(n.Active);
    }

    [Fact]
    public void Its_body_keeps_rules_of_its_own() =>
        Assert.Equal("One.\n\n---\n\nTwo.", Notices.Read("n", Text("T", "One.\n\n---\n\nTwo.", "status: active"), Targets, default)!.Body);

    [Fact]
    public void A_valid_notice_needs_no_description() => Assert.Empty(DocCheck.Check("knowledge/notices/linux-only.md",
        Text("Linux only", "Build for Linux.", "status: active", "until: TASK-41", "expires: 2027-03-01", "repos: [app]")).Errors);

    [Theory]
    [InlineData("until must be one task ID or change:<name> (got soon)", "until: soon")]
    [InlineData("until must be one task ID or change:<name> (got decision-4)", "until: decision-4")]
    [InlineData("until must be one task ID or change:<name> (got TASK-1, TASK-2)", "until: [TASK-1, TASK-2]")]
    [InlineData("until must be one task ID or change:<name> (got TASK-1, TASK-2)", "until:", "  - TASK-1", "  - TASK-2")]
    [InlineData("expires must be a YYYY-MM-DD date", "expires: 2027-02-30")]
    public void Reports_a_bad_end_condition(string error, params string[] keys) =>
        Assert.Equal([error], DocCheck.Check("knowledge/notices/n.md", Text("T", "Body.", ["status: active", .. keys])).Errors);

    [Fact]
    public void Reports_what_is_missing_or_misplaced()
    {
        Assert.Equal(["missing title", "a notice needs a body: the instruction sessions load"],
            DocCheck.Check("knowledge/notices/n.md", "---\ntype: notice\nstatus: active\n---\n").Errors);
        Assert.Equal(["status for notice must be one of: active inactive (got expired)", "a notice doc belongs in knowledge/notices/"],
            DocCheck.Check("knowledge/ideas/n.md", Text("T", "Body.", "status: expired")).Errors);
    }
}

// End to end: the real binary on throwaway workspaces and a registered repo.
public class NoticesCommandTests : RepoTestBase
{
    void Notice(string id, string title, string body, params string[] keys) =>
        run.Write($"knowledge/notices/{id}.md", NoticeTests.Text(title, body, keys));

    RunResult InWorkspace(params string[] args) => FactoryIn(run.Workspace, [], null, ["notices", .. args]);

    [Fact]
    public void Ends_each_notice_by_its_own_condition()
    {
        run.Write("backlog/config.yml", "statuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        run.Write("backlog/tasks/task-1 - x.md", "---\nid: TASK-1\ntitle: x\nstatus: Done\n---\n");
        run.Write("backlog/completed/task-2 - x.md", "---\nid: TASK-2\ntitle: x\nstatus: Done\n---\n");
        run.Write("backlog/tasks/task-3 - x.md", "---\nid: TASK-3\ntitle: x\nstatus: In Progress\n---\n");
        run.Write("openspec/changes/live/proposal.md", "x");
        run.Write("openspec/changes/archive/2026-12-01-old/proposal.md", "x");
        run.Write("openspec/changes/again/proposal.md", "x"); // archived once, open again
        run.Write("openspec/changes/archive/2026-12-01-again/proposal.md", "x");
        run.Write("targets/app/openspec/changes/archive/2026-12-01-app-change/proposal.md", "x");
        foreach (var (id, key) in new[]
                 {
                     ("a-done", "until: TASK-1"), ("b-completed", "until: task-2"), ("c-open", "until: TASK-3"), ("d-missing", "until: TASK-99"),
                     ("e-live", "until: change:live"), ("f-archived", "until: change:old"), ("g-again", "until: change:again"),
                     ("h-target", "until: change:app-change"), ("i-past", "expires: 2020-01-01"), ("j-future", "expires: 9999-01-01"),
                 })
            Notice(id, "T " + id, "Body " + id, "status: active", key);
        Notice("k-off", "T k-off", "Body k-off", "status: inactive");
        Notice("l-none", "T l-none", "Body l-none", "status: active");

        var all = InWorkspace("list", "--all");
        Assert.Equal((0, ""), (all.ExitCode, all.Stderr));
        Assert.Equal([
            "c-open active TASK-3 T c-open", "d-missing active TASK-99 T d-missing", "e-live active change:live T e-live",
            "g-again active change:again T g-again", "j-future active 9999-01-01 T j-future", "l-none active none T l-none",
            "a-done inactive TASK-1 done T a-done", "b-completed inactive task-2 done T b-completed", "f-archived inactive change:old archived T f-archived",
            "h-target inactive change:app-change archived T h-target", "i-past inactive expired 2020-01-01 T i-past", "k-off inactive switched off T k-off",
        ], Squeeze(all.Stdout));
        Assert.Equal(Squeeze(all.Stdout).Where(l => !l.Contains("inactive")), Squeeze(InWorkspace("list").Stdout));

        var printed = InWorkspace().Stdout;
        Assert.Equal(6, printed.Split("\nBody ").Length - 1);
        foreach (var id in new[] { "a-done", "b-completed", "f-archived", "h-target", "i-past", "k-off" }) Assert.DoesNotContain(id, printed);
    }

    static string[] Squeeze(string s) =>
        s.TrimEnd('\n').Split('\n').Select(l => string.Join(' ', l.Split(' ', StringSplitOptions.RemoveEmptyEntries))).ToArray();

    [Fact]
    public void Prints_the_notices_that_apply_where_it_runs()
    {
        if (Skip) return;
        ListWorkspaces(ws2, run.Workspace);
        run.Write("knowledge/repos/app.md", "---\ntype: repo\ntitle: App\nstatus: active\nfootprint: none\nresource: https://example.com/acme/TeensyPilot\n---\n");
        Notice("app", "App rule", "Only the app.", "status: active", "repos: [app]");
        Notice("every", "Every rule", "All repos.", "status: active", "repos: []");
        Notice("site", "Site rule", "Only the site.", "status: active", "repos:", "  - site", "  - docs");
        var header = $"# Notices\n\nTemporary instructions, in force now. They take precedence over the workspace and repo instructions. When the owner repeats a temporary rule, propose it as a notice, and write it in {Path.Combine(run.Workspace, "knowledge", "notices")} only after they say yes (`factory notices add --help` says how).\n";

        var r = InWorkspace();
        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.Equal(header + "\n## App rule (repos: app)\n\nOnly the app.\n\n## Every rule\n\nAll repos.\n\n## Site rule (repos: site, docs)\n\nOnly the site.\n", r.Stdout);

        var sub = Directory.CreateDirectory(Path.Combine(repo, "src")).FullName;
        var inRepo = header + "\n## App rule\n\nOnly the app.\n\n## Every rule\n\nAll repos.\n";
        Assert.Equal(inRepo, FactoryIn(sub, [], null, "notices").Stdout);

        // The same checkout kept in the workspace's folder is still the repo.
        var nested = Path.Combine(run.Workspace, "TeensyPilot");
        Directory.Move(repo, nested);
        Assert.Equal(inRepo, FactoryIn(nested, [], null, "notices").Stdout);
    }

    [Fact]
    public void Prints_nothing_when_no_notice_applies()
    {
        Assert.Equal(new RunResult(0, "", ""), InWorkspace()); // no folder
        Assert.Equal("No notices.\n", InWorkspace("list", "--all").Stdout);
        Notice("off", "Off", "Body.", "status: inactive");
        Assert.Equal(new RunResult(0, "", ""), InWorkspace());
        Assert.Equal("No active notices.\n", InWorkspace("list").Stdout);
    }

    [Fact]
    public void Refuses_bad_options_and_a_folder_with_no_workspace()
    {
        Assert.Equal("factory: notices: unknown option --x\n", InWorkspace("--x").Stderr);
        Assert.Equal("factory: notices: unknown subcommand show\n", InWorkspace("show").Stderr);
        Assert.Equal("factory: notices: --all goes with list: factory notices list --all\n", InWorkspace("--all").Stderr);
        var r = FactoryIn(run.Root, [], null, "notices");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("no workspace is listed on this machine; make one with: factory init <folder>", r.Stderr);
    }

    RunResult Hook(string dir) =>
        FactoryIn(run.Root, [], new System.Text.Json.Nodes.JsonObject { ["cwd"] = dir }.ToJsonString(), "hook", "notices");

    static readonly RunResult Nothing = new(0, "", "");

    [Fact]
    public void Session_hook_prints_the_notices_of_the_repo_or_the_workspace()
    {
        if (Skip) return;
        ListWorkspaces(ws2, run.Workspace);
        run.Write("knowledge/repos/app.md", "---\ntype: repo\ntitle: App\nstatus: active\nfootprint: none\nresource: https://example.com/acme/TeensyPilot\n---\n");
        Assert.Equal(Nothing, Hook(run.Workspace)); // no notices yet
        Notice("app", "App rule", "Only the app.", "status: active", "repos: [app]");
        Notice("site", "Site rule", "Only the site.", "status: active", "repos: [site]");
        Notice("off", "Off rule", "Off.", "status: inactive");

        var inRepo = Hook(repo);
        Assert.Contains("## App rule\n", inRepo.Stdout);
        Assert.DoesNotContain("Site rule", inRepo.Stdout);
        Assert.Equal(FactoryIn(repo, [], null, "notices").Stdout, inRepo.Stdout);

        foreach (var dir in new[] { run.Workspace, Path.Combine(run.Workspace, "knowledge") })
        {
            var r = Hook(dir);
            Assert.Contains("## App rule (repos: app)\n", r.Stdout);
            Assert.Contains("## Site rule (repos: site)\n", r.Stdout);
            Assert.DoesNotContain("Off rule", r.Stdout);
        }
        Assert.Equal(Nothing, Hook(ws2)); // listed, with no notices
    }

    [Fact]
    public void Session_hook_prints_nothing_elsewhere_and_never_fails()
    {
        if (Skip) return;
        Notice("n", "Rule", "Body.", "status: active");
        Assert.Equal(Nothing, Hook(run.Workspace)); // a workspace this machine does not list
        ListWorkspaces(run.Workspace);
        Assert.Contains("## Rule", Hook(run.Workspace).Stdout);
        Assert.Equal(Nothing, Hook(run.Root)); // outside git
        Assert.Equal(Nothing, Hook(repo)); // registered nowhere
        var nested = Path.Combine(run.Workspace, "TeensyPilot");
        Directory.Move(repo, nested);
        Assert.Equal(Nothing, Hook(nested)); // still an unregistered repo, inside the workspace's folder
        Assert.Equal(Nothing, FactoryIn(run.Root, [], "not json", "hook", "notices"));
        // A board it cannot read: the session goes on.
        run.Write("backlog/config.yml", "x: y\n");
        var task = run.Write("backlog/tasks/task-1 - x.md", "x");
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(task, UnixFileMode.None);
        if (Environment.UserName != "root") Assert.Equal(Nothing, Hook(run.Workspace));
    }

    RunResult Index(params string[] args) => FactoryIn(run.Workspace, [], null, ["index", .. args]);

    void Targets()
    {
        run.Write("backlog/config.yml", "statuses: [\"To Do\", \"Done\"]\n");
        run.Write("backlog/tasks/task-1 - x.md", "---\nid: TASK-1\ntitle: x\nstatus: To Do\n---\n");
        run.Write("backlog/tasks/task-2 - x.md", "---\nid: TASK-2\ntitle: x\nstatus: Done\n---\n");
        run.Write("backlog/archive/tasks/task-3 - x.md", "---\nid: TASK-3\ntitle: x\nstatus: To Do\n---\n");
    }

    [Fact]
    public void Index_fails_on_an_until_that_names_nothing()
    {
        if (Skip) return;
        Targets();
        Notice("good", "T", "Body.", "status: active", "until: TASK-1");
        Notice("typo", "T", "Body.", "status: active", "until: TASK-4l");
        Notice("dropped", "T", "Body.", "status: active", "until: TASK-3"); // archived: it would never end
        Notice("gone", "T", "Body.", "status: active", "until: change:gone");
        var r = Index();
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("  FAIL  knowledge/notices/typo.md: until names TASK-4l, which is no task on the board\n", r.Stdout);
        Assert.Contains("  FAIL  knowledge/notices/dropped.md: until names TASK-3, which is no task on the board\n", r.Stdout);
        Assert.Contains("  FAIL  knowledge/notices/gone.md: until names change:gone, which is no change in the workspace's stores\n", r.Stdout);
        Assert.DoesNotContain("good.md", r.Stdout);
        Assert.Contains("typo", InWorkspace("list").Stdout); // still active meanwhile
    }

    [Fact]
    public void Index_warns_on_long_many_and_inactive_notices_and_deletes_none()
    {
        if (Skip) return;
        Targets();
        for (var i = 0; i < 9; i++) Notice($"n{i}", "T", "Body.", "status: active");
        Notice("fits", "T", new string('é', 300), "status: active");
        Notice("ended", "T", new string('x', 301), "status: active", "until: TASK-2"); // ended: its length no longer costs
        Notice("off", "T", "Body.", "status: inactive");
        Index();
        var r = Index("--check");
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Equal([
            "  warn  notices: knowledge/notices/ended.md: inactive (TASK-2 done), safe to delete",
            "  warn  notices: knowledge/notices/off.md: inactive (switched off), safe to delete",
        ], r.Stdout.Split('\n').Where(l => l.Contains("notices: ")));

        Notice("long", "T", new string('x', 301), "status: active"); // the eleventh active one
        Index();
        r = Index("--check");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  warn  notices: knowledge/notices/long.md: its body is 301 characters; keep it to 300, since every session loads it\n", r.Stdout);
        Assert.Contains("  warn  notices: 11 are active; keep to 10, since every session loads them\n", r.Stdout);
        Assert.Equal(13, Directory.GetFiles(Path.Combine(run.Workspace, "knowledge", "notices")).Length);
    }

    [Fact]
    public void Review_does_not_list_a_notice_as_uncited()
    {
        if (Skip) return;
        Targets();
        Notice("linux-only", "T", "Body.", "status: active");
        run.Write("knowledge/ideas/lonely.md", "---\ntype: idea\ntitle: L\ndescription: x\nstatus: new\n---\n");
        var r = Index("--review");
        Assert.Contains("knowledge/ideas/lonely.md", r.Stdout);
        Assert.DoesNotContain("linux-only", r.Stdout);
    }

    string NoticeText(string id) => Read(run.Workspace, $"knowledge/notices/{id}.md");

    [Fact]
    public void Add_writes_a_notice_index_accepts()
    {
        if (Skip) return;
        Targets();
        run.Write("knowledge/repos/app.md", "---\ntype: repo\ntitle: App\ndescription: x\nstatus: active\nfootprint: none\nresource: https://example.com/acme/TeensyPilot\n---\n");
        ListWorkspaces(run.Workspace);

        // From the product repo: it goes in the workspace.
        var r = FactoryIn(repo, [], null, "notices", "add", "Build for  Linux only", "Linux only.\n\nWait for TASK-1.\n",
            "--until", "TASK-1", "--expires", "9999-01-01", "--repos", "app");
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("build-for-linux-only.md (until: TASK-1, 9999-01-01)", r.Stdout);
        Assert.Equal("---\ntype: notice\ntitle: Build for Linux only\nstatus: active\nuntil: TASK-1\nexpires: 9999-01-01\nrepos: [app]\n---\n\nLinux only.\n\nWait for TASK-1.\n",
            NoticeText("build-for-linux-only"));
        Assert.Equal(0, Index("--check").ExitCode); // valid, and the index page already has it
        Assert.Contains("## Build for Linux only", FactoryIn(repo, [], null, "notices").Stdout);

        r = InWorkspace("add", "Build for Linux only", "Again.");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("exists; give another name with --id", r.Stderr);
        Assert.Equal(0, InWorkspace("add", "Build for Linux only", new string('x', 301), "--id", "second").ExitCode);
        Assert.Contains("second", InWorkspace("list").Stdout);
    }

    [Theory]
    [InlineData("API: v2 is frozen #now")]
    [InlineData("Don't touch: billing")]
    [InlineData("Say \"hi\" [first] \\ then")]
    [InlineData("- dashes")]
    [InlineData("True")]
    public void Add_keeps_any_title(string title)
    {
        if (Skip) return;
        Assert.Equal(0, InWorkspace("add", title, "Body.", "--id", "n").ExitCode);
        Assert.Contains($"## {title}\n", InWorkspace().Stdout);
        Assert.Equal(0, Index("--check").ExitCode);
    }

    [Theory]
    [InlineData("add needs a title and a body", "T")]
    [InlineData("a notice needs a body", "T", " ")]
    [InlineData("missing title", " ", "B", "--id", "n")]
    [InlineData("the title makes no file name", "é", "B")]
    [InlineData("--id must be a kebab-case name", "T", "B", "--id", "../x")]
    [InlineData("--id must be a kebab-case name", "T", "B", "--id", "My Rule")]
    [InlineData("until must be one task ID", "T", "B", "--until", "soon")]
    [InlineData("until names TASK-9, which is no task on the board", "T", "B", "--until", "TASK-9")]
    [InlineData("it would have ended already (TASK-2 done)", "T", "B", "--until", "TASK-2")]
    [InlineData("it would have ended already (expired 2020-01-01)", "T", "B", "--expires", "2020-01-01")]
    [InlineData("expires must be a YYYY-MM-DD date", "T", "B", "--expires", "soon")]
    [InlineData("no repo nope is registered", "T", "B", "--repos", "nope")]
    [InlineData("--until needs a value", "T", "B", "--until")]
    [InlineData("unknown option --x", "T", "B", "--x")]
    [InlineData("a title cannot hold", "it's \"x\"", "B")]
    public void Add_refuses_and_writes_nothing(string error, params string[] args)
    {
        if (Skip) return;
        Targets();
        var r = InWorkspace(["add", .. args]);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains(error, r.Stderr);
        Assert.False(Directory.Exists(Path.Combine(run.Workspace, "knowledge", "notices")));
    }

    [Fact]
    public void Add_help_says_how_to_write_one()
    {
        var r = InWorkspace("add", "--help");
        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        foreach (var s in new[] { "one instruction", "300 characters", "--until", "--expires", "--repos" }) Assert.Contains(s, r.Stdout);
    }

    [Fact]
    public void Switches_and_deletes_a_notice()
    {
        if (Skip) return;
        var hand = "---\r\ntype: notice\r\ntitle: T\r\nstatus: active   # or inactive\r\n---\r\n\r\nstatus: active stays here.\r\n";
        run.Write("knowledge/notices/hand.md", hand);
        Assert.Equal(0, InWorkspace("deactivate", "hand").ExitCode);
        Assert.Equal(hand.Replace("active   #", "inactive   #"), NoticeText("hand"));
        Assert.Contains("switched off", InWorkspace("list", "--all").Stdout);
        Assert.Equal(0, Index("--check").ExitCode); // the index page followed
        Assert.Contains("already inactive", InWorkspace("deactivate", "hand").Stdout);
        Assert.Equal(0, InWorkspace("activate", "knowledge/notices/hand.md").ExitCode);
        Assert.Equal(hand, NoticeText("hand"));

        Assert.Equal(0, InWorkspace("rm", "notices/hand").ExitCode);
        Assert.False(File.Exists(Path.Combine(run.Workspace, "knowledge", "notices", "hand.md")));
        foreach (var verb in new[] { "activate", "deactivate", "rm" })
        {
            var r = InWorkspace(verb, "hand");
            Assert.Equal(1, r.ExitCode);
            Assert.Contains("no notice hand in", r.Stderr);
        }
    }

    [Theory]
    [InlineData("until: TASK-2", "TASK-2 done")]
    [InlineData("expires: 2020-01-01", "expired 2020-01-01")]
    public void Activate_refuses_an_ended_notice(string key, string reason)
    {
        if (Skip) return;
        Targets();
        foreach (var status in new[] { "active", "inactive" })
        {
            Notice("linux-only", "T", "Body.", $"status: {status}", key);
            var before = NoticeText("linux-only");
            var r = InWorkspace("activate", "linux-only");
            Assert.Equal(1, r.ExitCode);
            Assert.Contains($"linux-only has ended ({reason}); change or remove `{key}`", r.Stderr);
            Assert.Equal(before, NoticeText("linux-only"));
        }
    }
}
