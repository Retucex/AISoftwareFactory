using System.Globalization;
using System.Text;

namespace Factory.Cli.Usage;

/// <summary>The tab-separated form both row formats share: a header line, and columns found by name.</summary>
static class Tsv
{
    public static IEnumerable<Line> Read(TextReader reader, string[] columns)
    {
        var header = reader.ReadLine() ?? throw new FactoryException("usage: rows are empty; the first line must be the header");
        var names = header.TrimEnd('\r').Split('\t');
        var at = new Dictionary<string, int>();
        for (var i = 0; i < names.Length; i++) at[names[i]] = i;
        foreach (var c in columns)
            if (!at.ContainsKey(c)) throw new FactoryException($"usage: rows have no {c} column");

        var lineNo = 1;
        for (var line = reader.ReadLine(); line is not null; line = reader.ReadLine())
        {
            lineNo++;
            line = line.TrimEnd('\r');
            if (line.Length == 0) continue;
            var f = line.Split('\t');
            if (f.Length < names.Length) throw new FactoryException($"usage: row {lineNo} has {f.Length} fields, not {names.Length}");
            yield return new Line(lineNo, at, f);
        }
    }

    public static string Stamp(DateTimeOffset t) =>
        t.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    public static string Clean(string s)
    {
        if (s.IndexOfAny(['\t', '\n', '\r']) < 0) return s;
        var b = new StringBuilder(s.Length);
        foreach (var ch in s) b.Append(ch is '\t' or '\n' or '\r' ? ' ' : ch);
        return b.ToString();
    }

    public sealed record Line(int No, Dictionary<string, int> At, string[] Fields)
    {
        public string Text(string column) => Fields[At[column]];

        public long Number(string column) => long.TryParse(Text(column), NumberStyles.None, CultureInfo.InvariantCulture, out var v)
            ? v : throw Bad($"{column} is not a whole number: {Text(column)}");

        public DateTimeOffset? Time(string column) => Text(column).Length == 0 ? null
            : DateTimeOffset.TryParse(Text(column), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t)
                ? t : throw Bad($"{column} is not ISO 8601: {Text(column)}");

        public FactoryException Bad(string why) => new($"usage: row {No}: {why}");
    }
}
