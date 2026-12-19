using System.Globalization;

namespace Factory.Cli.Usage;

/// <summary>
/// One fact about how a session started, in the tool-neutral start row format
/// (docs/usage-report.md §2.2). Adapters write these rows; the report reads only rows.
/// </summary>
/// <param name="Kind">
/// <c>start</c>: the session's first model call, with its context. <c>call</c>: one
/// tool call, in order. <c>read</c>: one read of a doc.
/// </param>
/// <param name="Time">When the session started, on every row.</param>
/// <param name="Extent">How much of the doc a read took: <c>whole</c> or <c>section</c>.</param>
/// <param name="Text">What a call ran or opened; the doc's path for a read.</param>
public sealed record StartRow(string Session, DateTimeOffset Time, string Kind, long Context, string Tool, string Extent, string Text)
{
    public const string Start = "start";
    public const string Call = "call";
    public const string Read = "read";
    public const string Whole = "whole";
    public const string Section = "section";

    public static readonly string[] Columns = ["session", "time", "kind", "context", "tool", "extent", "text"];

    public static string Header => string.Join('\t', Columns);

    public string ToTsv() => string.Join('\t',
        Tsv.Clean(Session), Tsv.Stamp(Time), Kind, Context.ToString(CultureInfo.InvariantCulture),
        Tsv.Clean(Tool), Extent, Tsv.Clean(Text));

    public static List<StartRow> ReadTsv(TextReader reader)
    {
        var rows = new List<StartRow>();
        foreach (var f in Tsv.Read(reader, Columns))
        {
            var kind = f.Text("kind");
            if (kind is not (Start or Call or Read)) throw f.Bad($"kind must be start, call or read, not {kind}");
            var extent = f.Text("extent");
            if (kind == Read && extent is not (Whole or Section)) throw f.Bad($"extent must be whole or section, not {extent}");
            rows.Add(new StartRow(f.Text("session"), f.Time("time") ?? throw f.Bad("time is empty"), kind,
                f.Number("context"), f.Text("tool"), extent, f.Text("text")));
        }
        return rows;
    }
}
