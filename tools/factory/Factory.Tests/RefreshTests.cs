using System.Diagnostics;
using Factory.Cli;

namespace Factory.Tests;

/// <summary>
/// `factory refresh` end to end: a git workspace with one repo at footprint none, its rendered
/// files made current first, then aged or edited by hand to reach each case.
/// </summary>
public sealed class RefreshTests : IDisposable
{
    readonly FactoryRun run = new();
    readonly string ws, version;
    const string Triage = "targets/teensypilot/agents/triage-labels.md";
    const string Standards = "targets/teensypilot/agents/standards.md";

    public RefreshTests()
    {
        ws = run.Workspace;
        version = Toolkit.Load(FactoryRun.ToolkitDir).Version;
        run.Write("targets/teensypilot/backlog/config.yml", "task_prefix: \"tp\"\n");
        File.WriteAllText(Path.Combine(ws, "factory.yml"), $"kind: personal\ntoolkit: {version}\nstores: []\n");
        run.Write("knowledge/repos/teensypilot.md", FactoryRun.Doc("type: repo", "title: TeensyPilot", "footprint: none"));
        Git("init", "-q", "-b", "main");
    }

    public void Dispose() => run.Dispose();

    // git runs through the shell-free API, but merge and diff need git; the CLI tests skip on Windows like register's.
    static bool Skip => OperatingSystem.IsWindows();

    RunResult Refresh(string? stdin, params string[] args) =>
        run.RunWith(ws, stdin, [("FACTORY_HOME", Path.Combine(run.Root, "fh"))], ["refresh", "--workspace", ws, .. args]);

    string Git(params string[] args)
    {
        var psi = new ProcessStartInfo("git") { WorkingDirectory = ws, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var stdout = p.StandardOutput.ReadToEnd();
        p.StandardError.ReadToEnd();
        p.WaitForExit();
        Assert.True(p.ExitCode == 0, $"git {string.Join(' ', args)} failed");
        return stdout.Trim();
    }

    void Commit()
    {
        Git("add", "-A");
        Git("-c", "user.name=t", "-c", "user.email=t@example.com", "commit", "-qm", "x", "--allow-empty");
    }

    string Read(string rel) => File.ReadAllText(Path.Combine(ws, rel));

    void Put(string rel, string text) => File.WriteAllText(Path.Combine(ws, rel), text);

    /// <summary>Every file current and committed: the template text of each, by path.</summary>
    void MakeCurrent()
    {
        var r = Refresh(null, "--yes");
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Commit();
    }

    /// <summary>Records <paramref name="baseText"/> as the last render of <paramref name="rel"/>, as an older toolkit would have.</summary>
    void RecordBase(string rel, string baseText)
    {
        Put(rel, baseText);
        var blob = Git("hash-object", "-w", "--no-filters", "--", rel);
        var manifest = Read(".factory/rendered").Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.EndsWith(" " + rel) ? $"{blob} {rel}" : l);
        Put(".factory/rendered", string.Join('\n', manifest) + "\n");
    }

    [Fact]
    public void Keeps_the_tracker_the_repo_doc_names()
    {
        if (Skip) return;
        run.Write("knowledge/repos/teensypilot.md", FactoryRun.Doc("type: repo", "title: TeensyPilot", "footprint: none",
            "tracker: github", "tracker_project: github.com/acme/api"));
        run.Write("knowledge/repos/other.md", FactoryRun.Doc("type: repo", "title: Other", "footprint: none"));
        run.Write("targets/other/backlog/config.yml", "task_prefix: \"other\"\n");

        MakeCurrent();

        Assert.Contains("gh issue create --repo github.com/acme/api", Read("targets/teensypilot/agents/issue-tracker.md"));
        Assert.StartsWith("# Issue tracker: Backlog.md", Read("targets/other/agents/issue-tracker.md"));
        Assert.Equal(0, Refresh(null, "--check").ExitCode);
    }

    [Theory]
    [InlineData("tracker: trello", "no tracker trello; this toolkit has: backlog, github")]
    [InlineData("tracker: github", "no project for the github issues")]
    public void A_tracker_it_cannot_render_stops_refresh_before_any_change(string key, string message)
    {
        if (Skip) return;
        run.Write("knowledge/repos/teensypilot.md", FactoryRun.Doc("type: repo", "title: TeensyPilot", "footprint: none", key));

        var r = Refresh(null, "--yes");

        Assert.Equal(1, r.ExitCode);
        Assert.Contains($"knowledge/repos/teensypilot.md: {message}", r.Stderr);
        Assert.False(File.Exists(Path.Combine(ws, "CLAUDE.md")));
    }

    [Fact]
    public void Check_lists_missing_files_and_yes_creates_them()
    {
        if (Skip) return;
        var check = Refresh(null, "--check");
        Assert.Equal(1, check.ExitCode);
        Assert.Contains("CLAUDE.md: missing", check.Stdout);
        Assert.Contains("targets/teensypilot/agents/issue-tracker.md: missing", check.Stdout);
        Assert.Contains("5 file(s) behind the templates", check.Stdout);
        Assert.False(File.Exists(Path.Combine(ws, "CLAUDE.md")));

        MakeCurrent();

        Assert.Contains("`factory path docs/workflow.md`", Read("CLAUDE.md"));
        Assert.DoesNotContain(version, Read("CLAUDE.md")); // so an upgrade leaves it current
        Assert.Contains($"cd {ws}", Read("targets/teensypilot/agents/issue-tracker.md"));
        Assert.Equal(5, Read(".factory/rendered").Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
        var again = Refresh(null, "--check");
        Assert.Equal(0, again.ExitCode);
        Assert.Contains("Every rendered file is current.", again.Stdout);
    }

    [Fact]
    public void A_file_with_no_local_edits_takes_the_template_after_a_diff()
    {
        if (Skip) return;
        MakeCurrent();
        var template = Read(Standards);
        RecordBase(Standards, "# Old standards\n");
        Commit();

        var r = Refresh("\n");

        Assert.Equal(0, r.ExitCode);
        Assert.Contains("behind the template, with no local edits", r.Stdout);
        Assert.Contains($"--- now/{Standards}", r.Stdout);
        Assert.Contains("-# Old standards", r.Stdout);
        Assert.Equal(template, Read(Standards));
        Assert.Equal(0, Refresh(null, "--check").ExitCode);
    }

    [Fact]
    public void Local_edits_are_merged_and_kept()
    {
        if (Skip) return;
        MakeCurrent();
        var template = Read(Triage);
        var old = "# Old triage title\n" + template[(template.IndexOf('\n') + 1)..];
        RecordBase(Triage, old);
        Put(Triage, old + "\nLocal note.\n");
        Commit();

        var r = Refresh(null, "--yes");

        Assert.Equal(0, r.ExitCode);
        Assert.Contains("your edits merge cleanly", r.Stdout);
        Assert.Equal(template + "\nLocal note.\n", Read(Triage));
        // The base is now the new render, so the local note is still a local edit.
        Assert.Equal(0, Refresh(null, "--check").ExitCode);
    }

    [Fact]
    public void A_conflict_waits_for_the_person()
    {
        if (Skip) return;
        MakeCurrent();
        var template = Read(Triage);
        var rest = template[(template.IndexOf('\n') + 1)..];
        RecordBase(Triage, "# Old triage title\n" + rest);
        var mine = "# Our triage labels\n" + rest;
        Put(Triage, mine);
        Commit();

        var yes = Refresh(null, "--yes");
        Assert.Equal(1, yes.ExitCode);
        Assert.Contains("your edits conflict with it", yes.Stdout);
        Assert.Contains($"{Triage} left as it is", yes.Stdout);
        Assert.Equal(mine, Read(Triage));

        var no = Refresh("\n");
        Assert.Equal(1, no.ExitCode);
        Assert.Equal(mine, Read(Triage));

        var y = Refresh("y\n");
        Assert.Equal(0, y.ExitCode);
        Assert.Contains("<<<<<<< yours", Read(Triage));
        Assert.Contains("conflict markers", y.Stdout);
    }

    [Fact]
    public void With_no_recorded_render_the_person_decides()
    {
        if (Skip) return;
        MakeCurrent();
        var template = Read("CLAUDE.md");
        File.Delete(Path.Combine(ws, ".factory", "rendered"));
        Put("CLAUDE.md", template + "\n11. A local rule.\n");
        Commit();

        var yes = Refresh(null, "--yes");
        Assert.Equal(1, yes.ExitCode);
        Assert.Contains("has no recorded render", yes.Stdout);
        Assert.Contains("-11. A local rule.", yes.Stdout);
        Assert.Contains("A local rule", Read("CLAUDE.md"));
        // The current files got their base recorded meanwhile.
        Assert.Contains(Standards, Read(".factory/rendered"));

        var y = Refresh("y\n");
        Assert.Equal(0, y.ExitCode);
        Assert.Equal(template, Read("CLAUDE.md"));
    }

    [Fact]
    public void Uncommitted_changes_are_never_touched()
    {
        if (Skip) return;
        MakeCurrent();
        RecordBase(Standards, "# Old standards\n");
        Commit();
        Put(Standards, "# Mine, not committed\n");

        var r = Refresh("y\n", "--yes");

        Assert.Equal(1, r.ExitCode);
        Assert.Contains($"{Standards} has uncommitted changes", r.Stdout);
        Assert.Equal("# Mine, not committed\n", Read(Standards));
    }

    [Fact]
    public void Another_toolkit_version_is_refused()
    {
        if (Skip) return;
        File.WriteAllText(Path.Combine(ws, "factory.yml"), "kind: personal\ntoolkit: 0.0.1\nstores: []\n");

        var r = Refresh(null, "--check");

        Assert.Equal(1, r.ExitCode);
        Assert.Contains("uses toolkit 0.0.1", r.Stderr);
    }
}
