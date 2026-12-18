using System.Text;

namespace Factory.Cli;

/// <summary>The CLI's report lines, matching the shell's ok, warn and FAIL prefixes.</summary>
public sealed class Output(TextWriter writer)
{
    public static readonly Encoding Utf8 = new UTF8Encoding(false);

    public TextWriter Writer => writer;
    public void Say(string s) => writer.Write(s + "\n");
    public void Ok(string s) => Say("  ok    " + s);
    public void Warn(string s) => Say("  warn  " + s);
    /// <summary>Information only: neither a problem nor a fix.</summary>
    public void Info(string s) => Say("  info  " + s);
    public void Bad(string s) => Say("  FAIL  " + s);
}

/// <summary>Orders strings by their UTF-8 bytes, as `LC_ALL=C sort` does.</summary>
public sealed class Utf8Order : IComparer<string>
{
    public static readonly Utf8Order Instance = new();

    public int Compare(string? x, string? y) =>
        Encoding.UTF8.GetBytes(x ?? "").AsSpan().SequenceCompareTo(Encoding.UTF8.GetBytes(y ?? ""));
}
