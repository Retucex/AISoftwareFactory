using System.Text.Json;
using System.Text.RegularExpressions;

namespace Factory.Cli.Trackers;

/// <summary>GitHub issues and pull requests, read through gh with the person's own login.</summary>
public sealed partial class GitHubBridge : IBridge
{
    static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    public string Reads => "GitHub's https://github.com/<owner>/<repo>/issues/<n> or .../pull/<n> (for GitHub Enterprise, set GH_HOST to its host)";

    // Spelled out, since \w takes letters of every alphabet here. What a browser adds after the number is allowed, and dropped.
    [GeneratedRegex(@"^https://(?<host>[A-Za-z0-9.-]+)/(?<owner>[A-Za-z0-9][A-Za-z0-9_-]*)/(?<repo>(?!\.\.?/)[A-Za-z0-9_.-]+)/(?<path>issues|pull)/(?<n>[0-9]+)(/[A-Za-z0-9_/-]*)?(\?[^\s#]*)?(#\S*)?\z")]
    private static partial Regex ItemUrl();

    public Func<TrackerItem>? Match(string url) =>
        Parse(url) is { } at ? () => at.IsPull ? ReadPull(at.Url) : ReadIssue(at.Url) : null;

    /// <summary>The kind and plain URL of an item, rebuilt from its checked parts.</summary>
    static (bool IsPull, string Url)? Parse(string url)
    {
        var m = ItemUrl().Match(url);
        if (!m.Success) return null;
        // gh contacts whatever host a URL names, so only the ones the person uses pass.
        var host = m.Groups["host"].Value;
        if (!host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
            && !host.Equals(Environment.GetEnvironmentVariable("GH_HOST"), StringComparison.OrdinalIgnoreCase)) return null;
        var path = m.Groups["path"].Value;
        return (path == "pull", $"https://{host}/{m.Groups["owner"]}/{m.Groups["repo"]}/{path}/{m.Groups["n"]}");
    }

    static TrackerItem ReadIssue(string url)
    {
        using var answer = Gh("issue", url, "title,state,labels,url");
        var i = answer.RootElement;
        var own = Text(i, "url");
        // Issues and pull requests share one number space, and gh answers for either.
        if (Parse(own) is { IsPull: true } pull) return ReadPull(pull.Url);
        return new TrackerIssue(own, Text(i, "title"), Text(i, "state") switch
        {
            "OPEN" => "open",
            "CLOSED" => "closed",
            var s => throw Unknown("state", s),
        }, Texts(i, "labels", "name"));
    }

    static TrackerPullRequest ReadPull(string url)
    {
        using var answer = Gh("pr", url, "title,state,reviewDecision,closingIssuesReferences,url");
        var p = answer.RootElement;
        return new(Text(p, "url"), Text(p, "title"), Text(p, "state") switch
        {
            "OPEN" => "open",
            "MERGED" => "merged",
            "CLOSED" => "closed",
            var s => throw Unknown("state", s),
        }, Text(p, "reviewDecision") switch
        {
            "APPROVED" => "approved",
            "CHANGES_REQUESTED" => "changes-requested",
            "REVIEW_REQUIRED" => "required",
            "" => "none",
            var s => throw Unknown("review state", s),
        }, Texts(p, "closingIssuesReferences", "url"));
    }

    /// <summary>What `gh KIND view URL` answers: a JSON object.</summary>
    static JsonDocument Gh(string kind, string url, string fields)
    {
        // Looked up here: starting a bare name would also try the current folder, which may be anyone's repo.
        var gh = Paths.Which("gh") ?? throw new FactoryException("issue: gh is not installed: https://cli.github.com");
        var (code, stdout, stderr) = Machine.RunSplit(Limit, gh, Directory.GetCurrentDirectory(), kind, "view", url, "--json", fields);
        if (code != 0) throw new FactoryException($"issue: {(stderr.Trim() is { Length: > 0 } said ? said : $"gh exited with {code}")}");
        try
        {
            var answer = JsonDocument.Parse(stdout);
            if (answer.RootElement.ValueKind == JsonValueKind.Object) return answer;
            answer.Dispose();
        }
        catch (JsonException) { }
        throw new FactoryException("issue: gh answered something that is not a JSON object");
    }

    static string Text(JsonElement of, string key) =>
        of.ValueKind == JsonValueKind.Object && of.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()! : throw new FactoryException($"issue: gh answered no {key}");

    static List<string> Texts(JsonElement of, string list, string key) =>
        of.TryGetProperty(list, out var v) && v.ValueKind == JsonValueKind.Array
            ? v.EnumerateArray().Select(e => Text(e, key)).ToList() : throw new FactoryException($"issue: gh answered no {list}");

    // A guess would read as a state the team never set.
    static FactoryException Unknown(string what, string value) => new($"issue: gh answered a {what} the factory does not know: {value}");
}
