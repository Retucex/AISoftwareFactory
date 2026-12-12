using System.Globalization;
using System.Text;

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
        Clean(Session), Clean(Agent), Clean(AgentName), Clean(Task),
        Time?.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture) ?? "",
        Clean(Model), N(Input), N(CacheWrite5m), N(CacheWrite1h), N(CacheRead), N(Output), Clean(Kind));

    public static string Header => string.Join('\t', Columns);

    /// <summary>Reads rows written by <see cref="ToTsv"/> or any adapter that follows the format.</summary>
    public static List<UsageRow> ReadTsv(TextReader reader)
    {
        var rows = new List<UsageRow>();
        var header = reader.ReadLine() ?? throw new FactoryException("usage: rows are empty; the first line must be the header");
        var names = header.TrimEnd('\r').Split('\t');
        var at = new Dictionary<string, int>();
        for (var i = 0; i < names.Length; i++) at[names[i]] = i;
        foreach (var c in Columns)
            if (!at.ContainsKey(c)) throw new FactoryException($"usage: rows have no {c} column");

        var lineNo = 1;
        for (var line = reader.ReadLine(); line is not null; line = reader.ReadLine())
        {
            lineNo++;
            line = line.TrimEnd('\r');
            if (line.Length == 0) continue;
            var f = line.Split('\t');
            if (f.Length < names.Length) throw new FactoryException($"usage: row {lineNo} has {f.Length} fields, not {names.Length}");
            string S(string c) => f[at[c]];
            long L(string c) => long.TryParse(S(c), NumberStyles.None, CultureInfo.InvariantCulture, out var v)
                ? v : throw new FactoryException($"usage: row {lineNo}: {c} is not a whole number: {S(c)}");
            DateTimeOffset? time = null;
            if (S("time").Length > 0)
                time = DateTimeOffset.TryParse(S("time"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t)
                    ? t : throw new FactoryException($"usage: row {lineNo}: time is not ISO 8601: {S("time")}");
            var kind = S("kind");
            if (kind is not (Call or Side)) throw new FactoryException($"usage: row {lineNo}: kind must be call or side, not {kind}");
            rows.Add(new UsageRow(S("session"), S("agent"), S("agent_name"), S("task"), time, S("model"),
                L("input"), L("cache_write_5m"), L("cache_write_1h"), L("cache_read"), L("output"), kind));
        }
        return rows;
    }

    static string N(long v) => v.ToString(CultureInfo.InvariantCulture);

    static string Clean(string s)
    {
        if (s.IndexOfAny(['\t', '\n', '\r']) < 0) return s;
        var b = new StringBuilder(s.Length);
        foreach (var ch in s) b.Append(ch is '\t' or '\n' or '\r' ? ' ' : ch);
        return b.ToString();
    }
}
