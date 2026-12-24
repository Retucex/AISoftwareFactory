namespace Factory.Tests;

/// <summary>`factory refresh` in a workspace from before each repo had a board of its own (refresh spec, decision-24).</summary>
public sealed class RefreshBoardsTests : FootprintBoardTestBase
{
    void Repo(string id, string title, string footprint) => Put(ws, $"knowledge/repos/{id}.md",
        FactoryRun.Doc("type: repo", $"title: {title}", "description: A repo.", "status: active", $"resource: https://example.com/acme/{id}.git", $"footprint: {footprint}")
        + $"\nSpecs are here; tasks are in this workspace's `backlog/`, labelled `{id}`.\n");

    [Fact]
    public void Refresh_makes_the_boards_repos_lack_and_leaves_the_workspaces()
    {
        if (Skip) return;
        Repo("api", "api", "none");
        Put(ws, "targets/api/GLOSSARY.md", "# Terms\n");
        Repo("shop", "Shop", "specs");
        Repo("app-one", "AppOne", "specs");
        // Its default is app-one's.
        Repo("alpha-omega", "alpha-omega", "specs");
        Repo("own", "own", "full");
        Backlog(ws, "task", "create", "-l", "api", "--ac", "Works", "--", "Page the list");
        CommitAll(ws);
        var board = Snapshot(Path.Combine(ws, "backlog"));
        var before = Snapshot(ws);

        var check = In(ws, "refresh", "--check");

        Assert.Equal(1, check.ExitCode);
        Assert.Contains("api has no board of its own; refresh makes targets/api/backlog/ (task IDs API-1, -2, ...)\n", check.Stdout);
        Assert.Contains("shop has no board of its own; refresh makes targets/shop/backlog/", check.Stdout);
        Assert.DoesNotContain("own has no board", check.Stdout);
        Assert.Equal(before, Snapshot(ws));

        var r = In(ws, "refresh", "--yes");

        Assert.Equal(1, r.ExitCode);
        Assert.Contains("ok    targets/api/backlog/ (task IDs API-1, -2, ...)", r.Stdout);
        Assert.Contains("ok    targets/shop/backlog/ (task IDs SHOP-1, -2, ...)", r.Stdout);
        Assert.Contains("warn  app-one has no board of its own: alpha-omega has the short AO; choose one: factory register <path> --prefix <short>", r.Stdout);
        Assert.Contains("1 repo(s) without a board of their own, named above", r.Stdout);
        Assert.Contains("The new ID (`API-<n>`)", Read(ws, "targets/api/agents/issue-tracker.md"));
        Assert.Contains("tasks are on the repo's own board, in this workspace's `targets/api/backlog/`", Read(ws, "knowledge/repos/api.md"));
        Assert.Contains("labelled `app-one`", Read(ws, "knowledge/repos/app-one.md"));
        Assert.Equal(board, Snapshot(Path.Combine(ws, "backlog")));
        Assert.Contains("WS-3", In(ws, "next").Stdout);
        Backlog(Path.Combine(ws, "targets", "api"), "task", "create", "--ac", "New", "--", "A new one");
        Assert.Equal(["API-1"], Ids(Path.Combine(ws, "targets", "api"), "task"));
        Assert.DoesNotContain("api has no board", In(ws, "refresh", "--check").Stdout);
    }
}
