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
    public void Without_groma_it_fails_and_says_so()
    {
        if (Skip) return;
        Assert.Equal(0, Register(null, "--workspace", run.Workspace, repo).ExitCode);

        var r = Map("teensypilot");

        Assert.NotEqual(0, r.ExitCode);
        Assert.Contains("groma is not installed; run: factory install", r.Stderr);
    }
}
