using Factory.Cli;

namespace Factory.Tests;

/// <summary>`factory map` end to end: a repo registered with a stub groma, then mapped again.</summary>
public sealed class MapTests : RepoTestBase
{
    string MapDir => Path.Combine(run.Workspace, "targets", "teensypilot", "groma");

    string CheckoutsFile => Path.Combine(run.Home, ".config", "factory", "checkouts");

    RunResult Map(params string[] args) => MapWith([], args);

    RunResult MapWith((string, string)[] env, params string[] args) => Factory(env, null, ["map", "--workspace", run.Workspace, .. args]);

    /// <summary>Registers the repo at footprint none, with groma, then forgets the calls so far.</summary>
    void Registered()
    {
        StubGroma();
        var r = Register(null, "--workspace", run.Workspace, repo);
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        File.Delete(calls);
    }

    [Fact]
    public void Rescans_a_registered_repo()
    {
        if (Skip) return;
        Registered();

        var r = Map("teensypilot");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains($"teensypilot ({repo}, footprint none)", r.Stdout);
        Assert.Contains("ok    map: scanned (created 2, refreshed 0, matched 0)", r.Stdout);
        Assert.Equal(["groma scan"], GromaCalls().Where(c => !c.StartsWith("groma plugin list")));
        Assert.Equal("", Git(repo, "status", "--porcelain"));
    }

    [Fact]
    public void Sets_a_scanner_off_the_pin_back_before_scanning()
    {
        if (Skip) return;
        Registered();
        File.WriteAllText(Path.Combine(MapDir, "plugins"), "csharp @groma/scanner-csharp@9.9.9\n");

        var r = Map("teensypilot");

        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"ok    map: scanner csharp set from @groma/scanner-csharp@9.9.9 to {CSharpPin}, the lockfile's version", r.Stdout);
        var calls = GromaCalls().Where(c => !c.StartsWith("groma plugin list")).ToArray();
        Assert.Equal(["groma plugin update csharp " + CSharpPin, "groma scan"], calls);
    }

    [Fact]
    public void Sets_back_a_scanner_the_scan_moved()
    {
        if (Skip) return;
        Registered();

        var r = MapWith([("GROMA_DRIFT", "csharp @groma/scanner-csharp@9.9.9")], "teensypilot");

        Assert.Equal(0, r.ExitCode);
        Assert.Contains("warn  map: the scan moved scanner csharp to @groma/scanner-csharp@9.9.9", r.Stdout);
        Assert.Equal($"csharp {CSharpPin}\n", Read(MapDir, "plugins"));
    }

    [Fact]
    public void Sets_up_a_map_register_could_not()
    {
        if (Skip) return;
        // Registered before groma was installed: no map yet.
        Assert.Equal(0, Register(null, "--workspace", run.Workspace, repo).ExitCode);
        StubGroma();

        var r = Map("teensypilot");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("groma init TeensyPilot --directory .groma", GromaCalls());
        Assert.True(File.Exists(Path.Combine(MapDir, "project.md")));
        Assert.Equal("", Git(repo, "status", "--porcelain"));
    }

    [Fact]
    public void With_no_repo_skips_and_names_the_ones_not_checked_out()
    {
        if (Skip) return;
        Registered();
        File.WriteAllText(Path.Combine(run.Workspace, "knowledge", "repos", "elsewhere.md"),
            "---\ntype: repo\ntitle: Elsewhere\nresource: https://example.com/acme/Elsewhere.git\nfootprint: none\n---\n");

        var r = Map();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("elsewhere: skipped, no checkout known on this machine", r.Stdout);
        Assert.Contains("ok    map: scanned", r.Stdout);
    }

    /// <summary>Registers the repo with --no-map, groma installed.</summary>
    void RegisteredWithNoMap(string footprint = "none")
    {
        StubGroma();
        var r = Register(null, "--workspace", run.Workspace, "--footprint", footprint, "--no-map", repo);
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
    }

    [Fact]
    public void With_no_repo_skips_and_names_one_registered_with_no_map()
    {
        if (Skip) return;
        RegisteredWithNoMap();
        var before = Snapshot(repo);

        var r = Map();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("teensypilot: skipped, registered with no map (map: none in its repo doc); to give it one, run: factory map teensypilot", r.Stdout);
        Assert.Equal(before, Snapshot(repo));
        Assert.Empty(GromaCalls());
        Assert.Contains("\nmap: none\n", Read(run.Workspace, "knowledge/repos/teensypilot.md"));
    }

    [Theory]
    [InlineData("none", false)]
    [InlineData("none", true)]
    [InlineData("specs", false)]
    public void Naming_a_repo_registered_with_no_map_sets_its_map_up_and_drops_the_key(string footprint, bool byPath)
    {
        if (Skip) return;
        RegisteredWithNoMap(footprint);
        var doc = Path.Combine(run.Workspace, "knowledge", "repos", "teensypilot.md");
        File.AppendAllText(doc, "\nmap: none was the first choice.\n");
        var before = File.ReadAllText(doc);

        var r = Map(byPath ? repo : "teensypilot");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        var dir = footprint == "none" ? MapDir : Path.Combine(repo, "groma");
        Assert.True(File.Exists(Path.Combine(dir, "project.md")));
        Assert.Contains("ok    map: scanned", r.Stdout);
        Assert.Equal(before.Replace("\nmap: none\n", "\n"), File.ReadAllText(doc));
        if (footprint == "none")
        {
            Assert.Equal(MapDir, new FileInfo(Path.Combine(repo, ".groma")).LinkTarget);
            Assert.Equal("", Git(repo, "status", "--porcelain"));
        }
        Assert.DoesNotContain("skipped", Map().Stdout);
    }

    [Fact]
    public void A_map_that_cannot_be_set_up_keeps_the_key()
    {
        if (Skip) return;
        RegisteredWithNoMap();
        Stub(Path.Combine(bin, "groma"), "echo broken; exit 1");

        var r = Map("teensypilot");

        Assert.Equal(1, r.ExitCode);
        Assert.Contains("map: groma init failed", r.Stdout);
        Assert.Contains("\nmap: none\n", Read(run.Workspace, "knowledge/repos/teensypilot.md"));
    }

    [Theory]
    [InlineData("none")]
    [InlineData("full")]
    public void Index_does_not_warn_about_a_map_left_out_on_purpose(string footprint)
    {
        if (Skip) return;
        RegisteredWithNoMap(footprint);

        var r = Index("--check");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.DoesNotContain("map:", r.Stdout);
    }

    [Fact]
    public void A_checkout_path_finds_its_workspace_and_is_recorded()
    {
        if (Skip) return;
        ListWorkspaces(run.Workspace);
        Registered();
        File.Delete(CheckoutsFile);
        Assert.Contains("no checkout of teensypilot is known on this machine", Map("teensypilot").Stderr);

        var r = FactoryIn(repo, [], null, "map", ".");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("ok    map: scanned", r.Stdout);
        Assert.Equal(0, Map("teensypilot").ExitCode);
    }

    [Fact]
    public void Turns_groma_automatic_updates_back_off()
    {
        if (Skip) return;
        Registered();
        File.WriteAllText(Path.Combine(MapDir, "config.json"), "{\"scanners\": [], \"automaticUpdates\": true}");

        var r = Map("teensypilot");

        Assert.Contains("ok    map: groma's automatic scanner updates turned off", r.Stdout);
        Assert.Contains("\"automaticUpdates\": false", Read(MapDir, "config.json"));
        Assert.DoesNotContain("automatic scanner updates", Map("teensypilot").Stdout);
    }

    [Theory]
    [InlineData("{\"scanners\": []}", true)]
    [InlineData("{\"automaticUpdates\": true}", true)]
    [InlineData("{\"automaticUpdates\": false}", false)]
    [InlineData("not json", false)]
    [InlineData("[]", false)]
    public void SetAutomaticUpdatesOff_writes_only_when_needed(string json, bool writes)
    {
        var text = GromaMap.SetAutomaticUpdatesOff(json);

        Assert.Equal(writes, text is not null);
        if (text is not null) Assert.Contains("\"automaticUpdates\": false", text);
    }

    RunResult Index(params string[] args) => Factory([], null, ["index", "--workspace", run.Workspace, .. args]);

    [Fact]
    public void Index_says_nothing_about_a_healthy_map()
    {
        if (Skip) return;
        Registered();

        var r = Index("--check");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.DoesNotContain("map:", r.Stdout);
    }

    [Fact]
    public void Index_warns_about_a_repo_with_no_map()
    {
        if (Skip) return;
        Assert.Equal(0, Register(null, "--workspace", run.Workspace, repo).ExitCode);
        StubGroma();

        var r = Index("--check");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("warn  map: teensypilot: no groma map; run: factory map teensypilot", r.Stdout);
    }

    [Fact]
    public void Index_warns_about_a_scanner_off_the_pin_and_check_still_passes()
    {
        if (Skip) return;
        Registered();
        File.WriteAllText(Path.Combine(MapDir, "plugins"), "csharp @groma/scanner-csharp@9.9.9\n");

        var r = Index("--check");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains($"warn  map: teensypilot: map scanner csharp is @groma/scanner-csharp@9.9.9, not the lockfile's {CSharpPin}; run: factory map teensypilot", r.Stdout);
    }

    [Fact]
    public void Index_skips_a_map_in_a_repo_not_checked_out_here()
    {
        if (Skip) return;
        Assert.Equal(0, Register(null, "--workspace", run.Workspace, "--footprint", "specs", repo).ExitCode);
        File.Delete(CheckoutsFile);

        var r = Index();

        Assert.Equal(0, r.ExitCode);
        Assert.DoesNotContain("map:", r.Stdout);
    }

    string OwnMap => Path.Combine(run.Workspace, "groma");

    /// <summary>`factory map .` at the workspace's root.</summary>
    RunResult MapWorkspace(params (string, string)[] env) => FactoryIn(run.Workspace, env, null, "map", ".");

    [Fact]
    public void Sets_up_the_workspaces_own_map_when_it_holds_code()
    {
        if (Skip) return;
        StubGroma();
        File.WriteAllText(Path.Combine(run.Workspace, "CLAUDE.md"), "# Agents\n");

        var r = MapWorkspace();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains($"workspace ({run.Workspace})", r.Stdout);
        Assert.Contains($"groma init {Path.GetFileName(run.Workspace)} --directory groma", GromaCalls());
        Assert.Contains("ok    map: groma init (groma/ in the workspace)", r.Stdout);
        Assert.True(File.Exists(Path.Combine(OwnMap, "project.md")));
        Assert.Equal($"csharp {CSharpPin}\n", Read(OwnMap, "plugins"));
        Assert.Contains("\"automaticUpdates\": false", Read(OwnMap, "config.json"));
        Assert.Contains("ok    map: scanned", r.Stdout);
        Assert.Equal("# Agents\n", Read(run.Workspace, "CLAUDE.md"));
        Assert.False(File.Exists(Path.Combine(run.Workspace, "AGENTS.md")));
        Assert.Single(GromaCalls(), c => c.StartsWith("groma scanner discover"));
    }

    [Fact]
    public void Writes_no_workspace_map_when_groma_finds_no_code()
    {
        if (Skip) return;
        StubGroma();
        var before = Directory.GetFileSystemEntries(run.Workspace, "*", SearchOption.AllDirectories).Order().ToArray();

        var r = MapWorkspace(("GROMA_DISCOVER", "{\"recommendations\":[]}"));

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("The workspace has no code groma can scan", r.Stdout);
        Assert.DoesNotContain(GromaCalls(), c => c.StartsWith("groma init"));
        Assert.Equal(before, Directory.GetFileSystemEntries(run.Workspace, "*", SearchOption.AllDirectories).Order().ToArray());
    }

    [Fact]
    public void With_no_repo_rescans_the_workspaces_map_when_it_has_one()
    {
        if (Skip) return;
        StubGroma();
        Assert.DoesNotContain("workspace (", Map().Stdout);
        Assert.Equal(0, MapWorkspace().ExitCode);
        File.WriteAllText(Path.Combine(OwnMap, "plugins"), "csharp @groma/scanner-csharp@9.9.9\n");
        File.Delete(calls);

        var r = Map();

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains($"workspace ({run.Workspace})", r.Stdout);
        Assert.Contains($"ok    map: scanner csharp set from @groma/scanner-csharp@9.9.9 to {CSharpPin}", r.Stdout);
        Assert.Contains("groma scan", GromaCalls());
        Assert.DoesNotContain(GromaCalls(), c => c.StartsWith("groma init"));
    }

    [Fact]
    public void Index_warns_about_the_workspaces_map_only_when_it_has_one()
    {
        if (Skip) return;
        StubGroma();
        Assert.Equal(0, Index().ExitCode);
        Assert.DoesNotContain("map:", Index("--check").Stdout);
        Assert.Equal(0, MapWorkspace().ExitCode);
        File.WriteAllText(Path.Combine(OwnMap, "plugins"), "csharp @groma/scanner-csharp@9.9.9\n");

        var r = Index("--check");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains($"warn  map: workspace: map scanner csharp is @groma/scanner-csharp@9.9.9, not the lockfile's {CSharpPin}; run: factory map {run.Workspace}", r.Stdout);
    }

    const string AddBacklog = "groma plugin add backlog";

    /// <summary>Registers the repo at <paramref name="footprint"/> with groma.</summary>
    void RegisteredAt(string footprint)
    {
        StubGroma();
        var r = Register(null, "--workspace", run.Workspace, "--footprint", footprint, repo);
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
    }

    [Theory]
    [InlineData("none", false)]
    [InlineData("specs", false)]
    [InlineData("full", true)]
    public void Register_adds_the_work_source_only_where_the_board_is_in_the_repo(string footprint, bool added)
    {
        if (Skip) return;
        RegisteredAt(footprint);

        Assert.Equal(added, GromaCalls().Contains(AddBacklog));
        Assert.DoesNotContain("no work source", Index("--check").Stdout);
    }

    [Theory]
    [InlineData("none", false)]
    [InlineData("specs", false)]
    [InlineData("full", true)]
    public void Map_adds_the_work_source_when_it_sets_up_a_map_whose_board_is_in_the_repo(string footprint, bool added)
    {
        if (Skip) return;
        // Registered before groma was installed: factory map sets the map up.
        Assert.Equal(0, Register(null, "--workspace", run.Workspace, "--footprint", footprint, repo).ExitCode);
        StubGroma();

        var r = Map("teensypilot");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains(GromaCalls(), c => c.StartsWith("groma init"));
        Assert.Equal(added, GromaCalls().Contains(AddBacklog));
    }

    [Fact]
    public void Workspace_map_gets_the_work_source_and_a_refresh_never_adds_it_back()
    {
        if (Skip) return;
        StubGroma();
        Assert.Contains("ok    map: work source backlog", MapWorkspace().Stdout);
        Assert.Contains(AddBacklog, GromaCalls());
        File.Delete(Path.Combine(OwnMap, "worksources"));
        File.Delete(calls);

        Assert.Equal(0, MapWorkspace().ExitCode);

        Assert.DoesNotContain(GromaCalls(), c => c.StartsWith("groma plugin add"));
        Assert.Equal(0, Index().ExitCode);
        var r = Index("--check");
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains($"warn  map: workspace: the map lists no work source, so it shows no tasks; run in {run.Workspace}: {AddBacklog}", r.Stdout);
    }

    [Fact]
    public void Refresh_at_full_leaves_a_removed_work_source_out_and_index_warns()
    {
        if (Skip) return;
        RegisteredAt("full");
        File.Delete(Path.Combine(repo, "groma", "worksources"));
        File.Delete(calls);

        Assert.Equal(0, Map("teensypilot").ExitCode);

        Assert.DoesNotContain(AddBacklog, GromaCalls());
        var r = Index("--check");
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains($"warn  map: teensypilot: the map lists no work source, so it shows no tasks; run in {repo}: {AddBacklog}", r.Stdout);
    }

    [Fact]
    public void A_work_source_that_cannot_be_added_is_named_and_the_map_still_scans()
    {
        if (Skip) return;
        StubGroma();

        var r = MapWorkspace(("GROMA_NO_BACKLOG", "1"));

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains($"warn  map: {AddBacklog} failed, so the map shows no tasks; run it again in {run.Workspace}", r.Stdout);
        Assert.Contains("ok    map: scanned", r.Stdout);
    }

    [Fact]
    public void Without_groma_it_fails_and_says_so()
    {
        if (Skip) return;
        Assert.Equal(0, Register(null, "--workspace", run.Workspace, repo).ExitCode);

        var r = Map("teensypilot");

        Assert.NotEqual(0, r.ExitCode);
        Assert.Contains("groma is not installed; run: factory install", r.Stderr);
    }
}
