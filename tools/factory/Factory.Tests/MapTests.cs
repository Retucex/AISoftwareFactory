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
