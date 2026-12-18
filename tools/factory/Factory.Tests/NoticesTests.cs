using Factory.Cli.Okf;

namespace Factory.Tests;

// Reading one notice: text in, effective status out, no files.
public class NoticeTests
{
    static readonly HashSet<string> Done = new(StringComparer.OrdinalIgnoreCase) { "TASK-41" };
    static readonly HashSet<string> Archived = new(StringComparer.OrdinalIgnoreCase) { "migrate" };

    internal static string Text(string title, string body, params string[] keys) =>
        $"---\ntype: notice\ntitle: {title}\n{string.Concat(keys.Select(k => k + "\n"))}---\n\n{body}\n";

    static Notice Read(params string[] keys) =>
        Notices.Read("n", Text("T", "Body.", keys), Done, Archived, new DateOnly(2027, 3, 2))!;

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
    [InlineData("TASK-7", "status: active", "until: TASK-7")] // not done, or not on the board at all
    [InlineData("change:other", "status: active", "until: change:other")]
    [InlineData("2027-03-02", "status: active", "expires: 2027-03-02")] // its last day
    [InlineData("TASK-7, 2027-04-01", "status: active", "until: TASK-7", "expires: 2027-04-01")]
    public void Is_active_and_says_what_it_waits_on(string waitsOn, params string[] keys)
    {
        var n = Read(keys);
        Assert.Null(n.Reason);
        Assert.Equal(waitsOn, n.WaitsOn);
    }

    [Fact]
    public void Its_body_keeps_rules_of_its_own() =>
        Assert.Equal("One.\n\n---\n\nTwo.", Notices.Read("n", Text("T", "One.\n\n---\n\nTwo.", "status: active"), Done, Archived, default)!.Body);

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
        var header = $"# Notices\n\nTemporary instructions, in force now. They take precedence over the workspace and repo instructions. When the owner repeats a temporary rule, propose it as a notice, and write it in {Path.Combine(run.Workspace, "knowledge", "notices")} only after they say yes.\n";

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
        Assert.Contains("no factory.yml here or above", r.Stderr);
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
}
