using Factory.Cli;

namespace Factory.Tests;

/// <summary>What each footprint holds for a repo, and where: the description register, refresh and a move share.</summary>
public sealed class FootprintLayoutTests : IDisposable
{
    static readonly string Templates = Path.Combine(FactoryRun.ToolkitDir, "templates");
    static readonly TeamTracker GitHub = new("github", "github.com/acme/api");
    const string RepoDoc = "knowledge/repos/api.md";
    readonly FactoryRun run = new();
    readonly string ws, checkout;

    public FootprintLayoutTests()
    {
        ws = run.Workspace;
        checkout = Path.Combine(run.Root, "Api");
        Board(ws, "WS");
        Board(Path.Combine(ws, "targets", "api"), "TAPI");
        Board(checkout, "API");
    }

    public void Dispose() => run.Dispose();

    static void Board(string dir, string prefix)
    {
        Directory.CreateDirectory(Path.Combine(dir, "backlog"));
        File.WriteAllText(Path.Combine(dir, "backlog", "config.yml"), $"task_prefix: \"{prefix}\"\n");
    }

    FootprintLayout Layout(string footprint, TeamTracker? team = null) =>
        new(Templates, new RegisteredRepo("api", "Api", ws, checkout, team) { Url = "https://example.com/acme/Api.git" }, footprint);

    static string Text(FootprintLayout layout, string rel) => Assert.Single(layout.Files(), f => f.Rel == rel).Text;

    /// <summary>The files' paths, those in the product repo after "repo:"; each has its text filled in and lies in its root.</summary>
    string[] Paths(FootprintLayout layout) => layout.Files().Select(f =>
    {
        Assert.Equal(f.InRepo ? checkout : ws, f.Root);
        Assert.NotEmpty(f.Text);
        foreach (var left in new[] { "{{", "<workspace>", "<repo>", "<PREFIX>", "<prefix>", "<project>" }) Assert.DoesNotContain(left, f.Text);
        if (f.InRepo) Assert.DoesNotContain(run.Root, f.Text);
        return (f.InRepo ? "repo:" : "") + f.Rel;
    }).ToArray();

    [Fact]
    public void None_holds_everything_in_the_workspace()
    {
        var layout = Layout("none");

        Assert.Equal(["targets/api/GLOSSARY.md", "targets/api/agents/issue-tracker.md", "targets/api/agents/triage-labels.md",
            "targets/api/agents/domain.md", "targets/api/agents/standards.md", RepoDoc], Paths(layout));
        Assert.Equal("targets/api", layout.Store);
        Assert.Equal(Path.Combine(ws, "targets", "api"), layout.SpecsDir);
        Assert.Equal(Path.Combine(ws, "targets", "api", "groma"), layout.MapDir);
        Assert.Equal(Path.Combine(ws, "targets", "api"), layout.BoardDir);
        Assert.Contains("`tapi-7`", Text(layout, "targets/api/agents/issue-tracker.md"));
        Assert.Contains("footprint `none`", Text(layout, "targets/api/agents/domain.md"));
        var doc = Text(layout, RepoDoc);
        Assert.Contains("title: Api\ndescription: Api: product repo, footprint none.\nresource: https://example.com/acme/Api.git\n", doc);
        Assert.Contains("footprint: none\nstore: api\n", doc);
        Assert.Contains($"## How to get context\n\n{layout.Whereabouts}\n", doc);
        Assert.Contains("`targets/api/`; tasks are on the repo's own board, in this workspace's `targets/api/backlog/`", layout.Whereabouts);
    }

    [Fact]
    public void Specs_holds_the_files_in_the_repo_and_the_tasks_in_the_workspace()
    {
        var layout = Layout("specs");

        Assert.Equal(["repo:GLOSSARY.md", "repo:docs/agents/triage-labels.md", "repo:docs/agents/domain.md",
            "repo:docs/agents/standards.md", RepoDoc], Paths(layout));
        Assert.Null(layout.Store);
        Assert.Equal(checkout, layout.SpecsDir);
        Assert.Equal(Path.Combine(checkout, "groma"), layout.MapDir);
        Assert.Equal(Path.Combine(ws, "targets", "api"), layout.BoardDir);
        Assert.Contains("A decision goes on this repo's board: `backlog decision create`, run from `targets/api/` in the workspace", Text(layout, "docs/agents/domain.md"));
        Assert.Contains("footprint: specs\n", Text(layout, RepoDoc));
        Assert.DoesNotContain("store:", Text(layout, RepoDoc));
        Assert.Contains("are in the repo; tasks are on the repo's own board, in this workspace's `targets/api/backlog/`", layout.Whereabouts);
    }

    [Fact]
    public void Full_also_holds_the_tasks_in_the_repo()
    {
        var layout = Layout("full");

        Assert.Equal(["repo:GLOSSARY.md", "repo:docs/agents/issue-tracker.md", "repo:docs/agents/triage-labels.md",
            "repo:docs/agents/domain.md", "repo:docs/agents/standards.md", RepoDoc], Paths(layout));
        Assert.Null(layout.Store);
        Assert.Equal(checkout, layout.SpecsDir);
        Assert.Equal(checkout, layout.BoardDir);
        var tracker = Text(layout, "docs/agents/issue-tracker.md");
        Assert.Contains("live in Backlog.md in this repo", tracker);
        Assert.Contains("api-", tracker);
        Assert.Contains("A decision goes on this repo's board", Text(layout, "docs/agents/domain.md"));
        Assert.Contains("footprint: full\n", Text(layout, RepoDoc));
        Assert.Contains("glossary, tasks and the skills' config", layout.Whereabouts);
    }

    [Fact]
    public void A_team_tracker_has_its_doc_at_none_and_specs_and_cannot_be_at_full()
    {
        var none = Layout("none", GitHub);
        var specs = Layout("specs", GitHub);

        Assert.Contains("targets/api/agents/issue-tracker.md", Paths(none));
        Assert.Contains("repo:docs/agents/issue-tracker.md", Paths(specs));
        Assert.Contains(ws, Text(none, "targets/api/agents/issue-tracker.md"));
        foreach (var (layout, tracker) in new[] { (none, "targets/api/agents/issue-tracker.md"), (specs, "docs/agents/issue-tracker.md") })
        {
            Assert.Contains("gh issue create --repo github.com/acme/api", Text(layout, tracker));
            Assert.Contains("\ntracker: github\ntracker_project: github.com/acme/api\n", Text(layout, RepoDoc));
            Assert.Contains("the team's issue tracker (`github`, `github.com/acme/api`) owns the status", layout.Whereabouts);
        }
        Assert.Contains("use none or specs", Assert.Throws<FactoryException>(() => Layout("full", GitHub)).Message);
    }

    [Fact]
    public void A_repo_read_back_from_its_doc_gives_the_same_files()
    {
        var repo = new RegisteredRepo("api", "Api", ws, checkout, GitHub) { Url = "https://example.com/acme/Api.git", Description = "The API", NoMap = true };
        var written = new FootprintLayout(Templates, repo, "none");
        run.Write(RepoDoc, written.RepoDoc().Text);

        var read = RegisteredRepo.OfDoc(Templates, ws, "api", checkout);

        Assert.Equal(repo, read);
        Assert.Contains("\nmap: none\n", written.RepoDoc().Text);
        Assert.Equal(written.Files(), new FootprintLayout(Templates, read, "none").Files());
    }

    [Fact]
    public void Without_a_checkout_only_none_has_a_layout()
    {
        var repo = new RegisteredRepo("api", "Api", ws, null, null);

        Assert.Equal(6, new FootprintLayout(Templates, repo, "none").Files().Count);
        Assert.Contains("no checkout", Assert.Throws<FactoryException>(() => new FootprintLayout(Templates, repo, "specs")).Message);
        Assert.Contains("no footprint half", Assert.Throws<FactoryException>(() => new FootprintLayout(Templates, repo, "half")).Message);
    }
}
