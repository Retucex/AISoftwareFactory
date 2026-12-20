using System.Text.Encodings.Web;
using System.Text.Json;
using Factory.Cli.Trackers;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory issue URL`: an issue or pull request of a team's tracker as one line of JSON, read live
/// through the bridge whose URL it is. The fields are the contract in docs/bridges.md.
/// </summary>
public static class IssueCommand
{
    /// <summary>Raised when a field is renamed or removed.</summary>
    const int SchemaVersion = 1;

    static readonly IBridge[] Bridges = [new GitHubBridge()];

    public static int Run(string[] args, Output output)
    {
        if (args is not [var url]) throw new FactoryException("issue: usage: factory issue <URL of an issue or pull request>");
        var read = Bridges.Select(b => b.Match(url)).FirstOrDefault(r => r is not null)
            ?? throw new FactoryException($"issue: not the URL of an issue or pull request it can read: {url}\nIt reads {string.Join("; ", Bridges.Select(b => b.Reads))}");
        output.Say(Json(read()));
        return 0;
    }

    static string Json(TrackerItem item)
    {
        using var stream = new MemoryStream();
        // Relaxed: it goes to a terminal or a program, not into a web page, so a title stays readable.
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            w.WriteStartObject();
            w.WriteNumber("schemaVersion", SchemaVersion);
            w.WriteString("kind", item is TrackerPullRequest ? "pull-request" : "issue");
            w.WriteString("url", item.Url);
            w.WriteString("title", item.Title);
            w.WriteString("state", item.State);
            switch (item)
            {
                case TrackerIssue i:
                    WriteList(w, "labels", i.Labels);
                    break;
                case TrackerPullRequest p:
                    w.WriteString("review", p.Review);
                    WriteList(w, "issues", p.Issues);
                    break;
            }
            w.WriteEndObject();
        }
        return Output.Utf8.GetString(stream.ToArray());
    }

    static void WriteList(Utf8JsonWriter w, string name, IReadOnlyList<string> values)
    {
        w.WriteStartArray(name);
        foreach (var v in values) w.WriteStringValue(v);
        w.WriteEndArray();
    }
}
