namespace Factory.Cli.Trackers;

/// <summary>
/// A bridge: reads the issues and pull requests of one team tracker (docs/bridges.md). It changes nothing
/// there. Everything specific to the tool is in its class and its tracker template.
/// </summary>
public interface IBridge
{
    /// <summary>The URLs it reads, to name in an error.</summary>
    string Reads { get; }

    /// <summary>
    /// The read of the item at <paramref name="url"/>, or null when the URL is not one of this tool's.
    /// Nothing is contacted until the read is called. It throws <see cref="FactoryException"/> when it fails.
    /// </summary>
    Func<TrackerItem>? Match(string url);
}

/// <summary>An issue or pull request in the contract's words, whatever the tool calls them.</summary>
public abstract record TrackerItem(string Url, string Title, string State);

/// <summary>State: open, closed.</summary>
public sealed record TrackerIssue(string Url, string Title, string State, IReadOnlyList<string> Labels)
    : TrackerItem(Url, Title, State);

/// <summary>
/// State: open, merged, closed. Review: approved, changes-requested, required, none.
/// Issues: the URLs of the issues that merging it closes.
/// </summary>
public sealed record TrackerPullRequest(string Url, string Title, string State, string Review, IReadOnlyList<string> Issues)
    : TrackerItem(Url, Title, State);
