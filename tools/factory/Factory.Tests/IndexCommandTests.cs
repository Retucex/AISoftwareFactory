using static Factory.Tests.FactoryRun;

namespace Factory.Tests;

// End to end: the real binary on throwaway workspaces.
public class IndexCommandTests
{
    static FactoryRun GoodWorkspace()
    {
        var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        Directory.CreateDirectory(Path.Combine(f.Workspace, "sub"));
        f.Write("knowledge/ideas/offline-mode.md", Doc("type: idea", "title: Offline mode",
            "description: \"Work without a network: queue changes | sync later.\"", "status: new",
            "stage: ideation", "priority: high", "tags: [sync, mobile]", "repos:", "  - billing-api"));
        f.Write("knowledge/research/sync-options.md", Doc("type: research", "title: Sync options",
            "description: Which sync engines fit. # trailing comment", "status: draft",
            "stale_after: 2099-01-01", "sources:", "  - title: A paper", "    resource: https://example.com/x#y"));
        f.Write("knowledge/repos/billing-api.md", Doc("type: repo", "description: The billing service.",
            "status: active", "footprint: none", "store: billing-api", "ai_disclosure:"));
        f.Write("architecture/billing.md", Doc("type: system", "title: Billing", "description: Takes payments.", "status: live"));
        return f;
    }

    string IndexOf(FactoryRun f) => File.ReadAllText(Path.Combine(f.Workspace, "knowledge/index.md"));

    [Fact]
    public void Builds_then_stays_up_to_date()
    {
        using var f = GoodWorkspace();
        var r = f.Run("index", "--check", "--workspace", f.Workspace);
        Assert.Equal((1, "  FAIL  knowledge/index.md is out of date; run: factory index\n"), (r.ExitCode, r.Stdout));

        r = f.Run("index", "--workspace", f.Workspace);
        Assert.Equal((0, "  ok    4 doc(s) valid; knowledge/index.md rebuilt\n"), (r.ExitCode, r.Stdout));

        r = f.Run("index", "--check", "--workspace", f.Workspace);
        Assert.Equal((0, "  ok    4 doc(s) valid; knowledge/index.md is up to date\n"), (r.ExitCode, r.Stdout));
    }

    [Fact]
    public void Writes_the_expected_page_and_rebuilds_byte_identical()
    {
        using var f = GoodWorkspace();
        f.Run("index");
        var first = IndexOf(f);
        Assert.Equal("""
            # Knowledge index

            > [!note] Generated
            > Rebuilt by `factory index` from each doc's frontmatter. Do not edit by hand.

            ## Ideas

            | Doc | Status | Description |
            |---|---|---|
            | [Offline mode](ideas/offline-mode.md) | new | Work without a network: queue changes \| sync later. |

            ## Research

            | Doc | Status | Description |
            |---|---|---|
            | [Sync options](research/sync-options.md) | draft | Which sync engines fit. |

            ## Repos

            | Doc | Status | Description |
            |---|---|---|
            | [repos/billing-api](repos/billing-api.md) | active | The billing service. |

            ## Systems

            | Doc | Status | Description |
            |---|---|---|
            | [Billing](../architecture/billing.md) | live | Takes payments. |

            """.Replace("\r\n", "\n"), first);
        f.Run("index");
        Assert.Equal(first, IndexOf(f));
    }

    [Fact]
    public void Finds_the_workspace_from_a_subfolder()
    {
        using var f = GoodWorkspace();
        f.Run("index");
        var r = f.RunIn(Path.Combine(f.Workspace, "sub"), "index", "--check");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("up to date", r.Stdout);
    }

    [Fact]
    public void Catches_a_hand_edit()
    {
        using var f = GoodWorkspace();
        f.Run("index");
        File.AppendAllText(Path.Combine(f.Workspace, "knowledge/index.md"), "| hand edit |\n");
        var r = f.Run("index", "--check");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("out of date", r.Stdout);
    }

    [Fact]
    public void Lists_every_problem_sorted_and_leaves_the_index_alone()
    {
        using var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        var rows = DocCheckTests.BrokenDocs.Select(r => ((string)r[0], (string)r[1], (string[])r[2])).ToList();
        foreach (var (path, text, _) in rows) f.Write(path, text);
        f.Write("knowledge/ideas/ok.md", Doc("type: idea", "description: x", "status: new"));

        var r = f.Run("index");
        var problems = rows.SelectMany(r => r.Item3.Select(e => $"  FAIL  {r.Item1}: {e}")).Order(StringComparer.Ordinal).ToList();
        var expected = problems.Append($"{problems.Count} problem(s); knowledge/index.md not changed");
        Assert.Equal(expected, r.Stdout.Split('\n')[..^1]); // line by line, so a failure names the line
        Assert.EndsWith("\n", r.Stdout);
        Assert.Equal(1, r.ExitCode);
        Assert.False(File.Exists(Path.Combine(f.Workspace, "knowledge/index.md")));
    }

    [Fact]
    public void Reads_dot_folders_and_skips_other_files()
    {
        using var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        f.Write("knowledge/.drafts/idea-x.md", Doc("type: idea", "description: x", "status: new"));
        f.Write("knowledge/notes.txt", "not a doc");
        f.Write("README.md", "outside knowledge/");
        var r = f.Run("index");
        Assert.Equal(1, r.ExitCode);
        Assert.Equal("  FAIL  knowledge/.drafts/idea-x.md: a idea doc belongs in knowledge/ideas/\n1 problem(s); knowledge/index.md not changed\n", r.Stdout);
    }

    [Fact]
    public void Empty_workspace_gets_an_empty_index()
    {
        using var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        Assert.Equal("  ok    0 doc(s) valid; knowledge/index.md rebuilt\n", f.Run("index").Stdout);
        Assert.EndsWith("No docs yet.\n", IndexOf(f));
    }

    [Theory]
    [InlineData(new[] { "index", "--bogus" }, "factory: index: unknown option --bogus\n")]
    [InlineData(new[] { "index", "--workspace", "nowhere" }, "factory: index: no factory.yml in nowhere\n")]
    [InlineData(new[] { "index" }, "factory: index: no workspace is listed on this machine; make one with: factory init <folder>\n")]
    public void Usage_errors(string[] args, string stderr)
    {
        using var f = new FactoryRun();
        var r = f.Run(args);
        Assert.Equal((1, "", stderr), (r.ExitCode, r.Stdout, r.Stderr));
    }

    [Fact]
    public void Dispatcher_sends_index_to_the_binary()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = GoodWorkspace();
        var r = f.RunDispatcher("index", "--workspace", f.Workspace);
        Assert.Equal((0, "  ok    4 doc(s) valid; knowledge/index.md rebuilt\n"), (r.ExitCode, r.Stdout));
    }
}
