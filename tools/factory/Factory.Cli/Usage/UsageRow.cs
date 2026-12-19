using System.Globalization;

namespace Factory.Cli.Usage;

/// <summary>
/// One model call, in the tool-neutral usage row format (docs/usage-report.md).
/// Every adapter turns its tool's logs into these rows; the report reads only rows.
/// </summary>
/// <param name="Kind">
/// <c>call</c>: one API call from a transcript. <c>side</c>: usage the tool's own
/// totals count but no transcript entry shows (one row per model, no time).
/// </param>
public sealed record UsageRow(
    string Session,
    string Agent,
    string AgentName,
    string Task,
    DateTimeOffset? Time,
    string Model,
    long Input,
    long CacheWrite5m,
    long CacheWrite1h,
    long CacheRead,
    long Output,
    string Kind)
{
    public const string Call = "call";
    public const string Side = "side";
    public const string Main = "main";

    public static readonly string[] Columns =
    [
        "session", "agent", "agent_name", "task", "time", "model",
        "input", "cache_write_5m", "cache_write_1h", "cache_read", "output", "kind",
    ];

    public long CacheWrite => CacheWrite5m + CacheWrite1h;

    /// <summary>Tokens the model read for this call: the size of its context.</summary>
    public long Context => Input + CacheWrite + CacheRead;

    public string ToTsv() => string.Join('\t',
        Tsv.Clean(Session), Tsv.Clean(Agent), Tsv.Clean(AgentName), Tsv.Clean(Task),
        Time is { } t ? Tsv.Stamp(t) : "",
        Tsv.Clean(Model), N(Input), N(CacheWrite5m), N(CacheWrite1h), N(CacheRead), N(Output), Tsv.Clean(Kind));

    public static string Header => string.Join('\t', Columns);

    /// <summary>Reads rows written by <see cref="ToTsv"/> or any adapter that follows the format.</summary>
    public static List<UsageRow> ReadTsv(TextReader reader)
    {
        var rows = new List<UsageRow>();
        foreach (var f in Tsv.Read(reader, Columns))
        {
            var kind = f.Text("kind");
            if (kind is not (Call or Side)) throw f.Bad($"kind must be call or side, not {kind}");
            rows.Add(new UsageRow(f.Text("session"), f.Text("agent"), f.Text("agent_name"), f.Text("task"), f.Time("time"), f.Text("model"),
                f.Number("input"), f.Number("cache_write_5m"), f.Number("cache_write_1h"), f.Number("cache_read"), f.Number("output"), kind));
        }
        return rows;
    }

    static string N(long v) => v.ToString(CultureInfo.InvariantCulture);
}
