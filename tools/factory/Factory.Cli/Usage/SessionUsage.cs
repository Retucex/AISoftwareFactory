namespace Factory.Cli.Usage;

/// <summary>A tool's own running totals for one model, to check transcript sums against.</summary>
public sealed record ToolTotals(string Model, long Input, long CacheWrite, long CacheRead, long Output);

/// <summary>What an adapter read from one session.</summary>
public sealed record SessionUsage(string Session, List<UsageRow> Rows, List<ToolTotals> Totals, List<string> Notes);
