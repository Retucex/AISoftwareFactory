using System.Text.Json;
using System.Text.Json.Nodes;
using Factory.Cli;

namespace Factory.Tests;

// `factory issue` and the GitHub bridge, against a fake gh (docs/bridges.md). It is a shell script, so these skip on Windows.
public sealed class IssueTests : IDisposable
{
    const string IssueUrl = "https://github.com/acme/api/issues/12";
    const string PullUrl = "https://github.com/acme/api/pull/14";

    readonly FactoryRun f = new();
    readonly string bin;
    static bool Skip => OperatingSystem.IsWindows();

    public IssueTests() => bin = Directory.CreateDirectory(Path.Combine(f.Root, "bin")).FullName;
    public void Dispose() => f.Dispose();

    static JsonObject Issue() => new()
    {
        ["title"] = "Retry \"fast\" é", ["state"] = "OPEN", ["url"] = IssueUrl,
        ["labels"] = new JsonArray(new JsonObject { ["id"] = "x", ["name"] = "bug" }, new JsonObject { ["name"] = "ready-for-agent" }),
    };

    static JsonObject Pull() => new()
    {
        ["title"] = "Retry", ["state"] = "MERGED", ["reviewDecision"] = "APPROVED", ["url"] = PullUrl,
        ["closingIssuesReferences"] = new JsonArray(new JsonObject { ["number"] = 12, ["url"] = IssueUrl }),
    };

    /// <summary>Puts a gh on PATH that records each call and answers `issue` and `pr`, or fails with <paramref name="error"/>.</summary>
    void Gh(JsonNode? issue = null, JsonNode? pull = null, string? error = null)
    {
        File.WriteAllText(Path.Combine(bin, "issue"), issue?.ToJsonString() ?? "");
        File.WriteAllText(Path.Combine(bin, "pr"), pull?.ToJsonString() ?? "");
        var answer = error is null ? $"cat '{bin}'/\"$1\"" : $"echo '{error}' >&2; exit 1";
        WriteGh(Path.Combine(bin, "gh"), $"echo \"$*\" >> '{bin}/calls'\n{answer}");
    }

    static void WriteGh(string file, string body)
    {
        File.WriteAllText(file, $"#!/bin/sh\n{body}\n");
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(file, (UnixFileMode)0b111_101_101);
    }

    string[] Calls => File.Exists(Path.Combine(bin, "calls")) ? File.ReadAllLines(Path.Combine(bin, "calls")) : [];

    RunResult Read(string url, string host = "") =>
        f.RunWith(f.Workspace, null, [("PATH", ToolFreePath.After(bin)), ("GH_HOST", host)], "issue", url);

    static JsonElement Json(RunResult r)
    {
        Assert.True(r.ExitCode == 0, r.Stderr);
        return JsonDocument.Parse(r.Stdout).RootElement;
    }

    [Fact]
    public void Reads_an_issue()
    {
        if (Skip) return;
        Gh(Issue());
        var r = Read(IssueUrl);
        Assert.Equal("", r.Stderr);
        Assert.Equal($$"""{"schemaVersion":1,"kind":"issue","url":"{{IssueUrl}}","title":"Retry \"fast\" é","state":"open","labels":["bug","ready-for-agent"]}""" + "\n", r.Stdout);
        Assert.Equal([$"issue view {IssueUrl} --json title,state,labels,url"], Calls);
    }

    [Fact]
    public void Reads_a_pull_request()
    {
        if (Skip) return;
        Gh(pull: Pull());
        var r = Read(PullUrl);
        Assert.Equal($$"""{"schemaVersion":1,"kind":"pull-request","url":"{{PullUrl}}","title":"Retry","state":"merged","review":"approved","issues":["{{IssueUrl}}"]}""" + "\n", r.Stdout);
        Assert.Single(Calls);
    }

    [Theory]
    [InlineData("OPEN", "CHANGES_REQUESTED", "open", "changes-requested")]
    [InlineData("CLOSED", "REVIEW_REQUIRED", "closed", "required")]
    [InlineData("OPEN", "", "open", "none")]
    public void Gives_a_pull_requests_state_and_review_in_the_contracts_words(string state, string decision, string expected, string review)
    {
        if (Skip) return;
        var pull = Pull();
        (pull["state"], pull["reviewDecision"], pull["closingIssuesReferences"]) = (state, decision, new JsonArray());
        Gh(pull: pull);
        var json = Json(Read(PullUrl));
        Assert.Equal(expected, json.GetProperty("state").GetString());
        Assert.Equal(review, json.GetProperty("review").GetString());
        Assert.Equal(0, json.GetProperty("issues").GetArrayLength());
    }

    [Fact]
    public void An_issue_URL_with_a_pull_requests_number_is_read_as_one()
    {
        if (Skip) return;
        var issue = Issue();
        issue["url"] = PullUrl;
        Gh(issue, Pull());
        Assert.Equal("pull-request", Json(Read("https://github.com/acme/api/issues/14")).GetProperty("kind").GetString());
        Assert.StartsWith($"pr view {PullUrl} ", Calls[1]);
    }

    [Theory]
    [InlineData(IssueUrl + "/", IssueUrl)]
    [InlineData(IssueUrl + "#issuecomment-9", IssueUrl)]
    [InlineData(IssueUrl + "?x=1&y=2", IssueUrl)]
    [InlineData(PullUrl + "/files", PullUrl)]
    public void Drops_what_a_browser_adds(string url, string asked)
    {
        if (Skip) return;
        Gh(Issue(), Pull());
        Json(Read(url));
        Assert.Contains($" view {asked} --json ", Assert.Single(Calls));
    }

    [Theory]
    [InlineData(IssueUrl + ";touch touched")]
    [InlineData(IssueUrl + "\n")]
    [InlineData(IssueUrl + "\ntouch touched")]
    [InlineData(IssueUrl + "`touch touched`")]
    [InlineData("https://github.com/acme/$(touch touched)/issues/1")]
    [InlineData("--web")]
    [InlineData("12")]
    [InlineData("")]
    [InlineData("https://github.com/acme/api")]
    [InlineData("http://github.com/acme/api/issues/1")]
    [InlineData("https://github.com/acme/api/issues/x")]
    [InlineData("https://github.com/acme/api/issues/\u0661")]
    [InlineData("https://github.com/acm\u00e9/api/issues/1")]
    [InlineData("https://github.com/../api/issues/1")]
    [InlineData("https://github.com/acme/../issues/1")]
    [InlineData("https://example.com/acme/api/issues/1")]
    [InlineData("https://github.com@example.com/acme/api/issues/1")]
    [InlineData("https://github.com.example.com/acme/api/issues/1")]
    public void Refuses_anything_else_without_running_gh(string url)
    {
        if (Skip) return;
        Gh(Issue(), Pull());
        var r = Read(url);
        Assert.Equal(1, r.ExitCode);
        Assert.Equal("", r.Stdout);
        Assert.StartsWith("factory: issue: not the URL of", r.Stderr);
        Assert.Contains("GH_HOST", r.Stderr);
        Assert.Empty(Calls);
        Assert.Empty(Directory.GetFileSystemEntries(f.Workspace));
    }

    [Fact]
    public void Accepts_the_host_GH_HOST_names_beside_github_com()
    {
        if (Skip) return;
        const string url = "https://git.acme.test/acme/api/issues/12";
        Gh(Issue());
        Json(Read(url, "git.acme.test"));
        Json(Read(IssueUrl, "git.acme.test"));
        Assert.Equal(1, Read(url).ExitCode);
        Assert.Equal(2, Calls.Length);
    }

    [Fact]
    public void A_missing_gh_is_named_and_one_in_the_current_folder_is_not_run()
    {
        if (Skip) return;
        WriteGh(Path.Combine(f.Workspace, "gh"), "touch touched");
        var r = f.RunWith(f.Workspace, null, [("PATH", bin)], "issue", IssueUrl);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("gh is not installed: https://cli.github.com", r.Stderr);
        Assert.False(File.Exists(Path.Combine(f.Workspace, "touched")));
    }

    [Fact]
    public void Passes_on_what_gh_says_when_it_fails()
    {
        if (Skip) return;
        Gh(error: "To get started with GitHub CLI, please run:  gh auth login");
        var r = Read(IssueUrl);
        Assert.Equal(1, r.ExitCode);
        Assert.Equal("", r.Stdout);
        Assert.Contains("gh auth login", r.Stderr);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""[]""")]
    [InlineData("""{"title":"T","state":"LOCKED","labels":[],"url":"u"}""")]
    [InlineData("""{"title":"T","state":"OPEN","labels":null,"url":"u"}""")]
    [InlineData("""{"title":"T","state":"OPEN","labels":["bug"],"url":"u"}""")]
    public void An_answer_it_does_not_know_is_an_error(string answer)
    {
        if (Skip) return;
        Gh(JsonNode.Parse(answer));
        var r = Read(IssueUrl);
        Assert.Equal(1, r.ExitCode);
        Assert.Equal("", r.Stdout);
        Assert.StartsWith("factory: issue: gh answered ", r.Stderr);
    }

    [Fact]
    public void Without_one_URL_it_prints_its_usage()
    {
        foreach (var args in new[] { new[] { "issue" }, ["issue", IssueUrl, PullUrl] })
        {
            var r = f.Run(args);
            Assert.Equal(1, r.ExitCode);
            Assert.Contains("usage: factory issue <URL", r.Stderr);
        }
    }

    [Fact]
    public void A_program_that_does_not_answer_is_stopped()
    {
        if (Skip) return;
        var e = Assert.Throws<FactoryException>(() =>
            Machine.RunSplit(TimeSpan.FromSeconds(0.2), "/bin/sh", f.Workspace, "-c", "sleep 30; echo late"));
        Assert.Equal("sh did not answer within 0.2 seconds", e.Message);
    }
}
