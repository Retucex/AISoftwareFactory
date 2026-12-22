using System.Globalization;
using Factory.Cli.Usage;
using Factory.Cli.Usage.ClaudeCode;
using Factory.Cli.Usage.CopilotCli;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory usage [SESSION] [--rows] [--from-rows FILE]`: token usage of one
/// session, per agent, model and task. SESSION is the path of a Claude Code
/// transcript or a Copilot CLI log, or a session id of either; without it, the
/// newest session started in this folder.
/// --rows prints the tool-neutral rows instead; --from-rows reports on rows any
/// adapter wrote ('-' reads stdin). `--starts [--sessions N] [--since DATE]`
/// reports how this folder's sessions started instead. See docs/usage-report.md.
/// </summary>
public static class UsageCommand
{
    /// <summary>Sessions --starts reports when neither --sessions nor --since is given.</summary>
    const int DefaultSessions = 20;

    public static int Run(string[] args, string cwd, Output output, TextReader stdin)
    {
        string? session = null, fromRows = null;
        bool rowsOnly = false, starts = false;
        int? count = null;
        DateTimeOffset? since = null;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--rows": rowsOnly = true; break;
                case "--starts": starts = true; break;
                case "--sessions":
                    count = i + 1 < args.Length && int.TryParse(args[++i], NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n > 0
                        ? n : throw new FactoryException("usage: --sessions needs a number above 0");
                    break;
                case "--since":
                    since = i + 1 < args.Length && DateTimeOffset.TryParseExact(args[++i], "yyyy-MM-dd", CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal, out var d) ? d : throw new FactoryException("usage: --since needs a date like 2026-12-19");
                    break;
                case "--from-rows":
                    fromRows = i + 1 < args.Length ? args[++i] : throw new FactoryException("usage: --from-rows needs a file or -");
                    break;
                case var a when a.StartsWith('-'): throw new FactoryException($"usage: unknown option {a}");
                default:
                    if (session is not null) throw new FactoryException("usage: give one session");
                    session = args[i];
                    break;
            }
        }
        if (fromRows is not null && session is not null) throw new FactoryException("usage: give a session or --from-rows, not both");
        if (!starts && (count is not null || since is not null)) throw new FactoryException("usage: --sessions and --since go with --starts");
        if (starts && session is not null) throw new FactoryException("usage: --starts reports on this folder's sessions; give no session");
        if (starts && fromRows is not null && (count is not null || since is not null))
            throw new FactoryException("usage: --sessions and --since pick sessions from the logs; they do not go with --from-rows");
        if (starts) return Starts(fromRows, rowsOnly, count, since, cwd, output, stdin);

        List<UsageRow> rows;
        SessionUsage? read = null;
        if (fromRows is not null)
        {
            rows = FromRows(fromRows, cwd, stdin, UsageRow.ReadTsv);
        }
        else
        {
            var path = Find(session, cwd);
            try { read = CopilotLog.Is(path) ? CopilotLog.Read(path) : SessionLog.Read(path); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new FactoryException($"usage: cannot read {path}");
            }
            rows = read.Rows;
        }

        if (rowsOnly)
        {
            output.Say(UsageRow.Header);
            foreach (var r in rows) output.Say(r.ToTsv());
            return 0;
        }
        if (rows.Count == 0) throw new FactoryException("usage: no model calls found");
        UsageReport.Render(output, rows, read?.Totals, read?.Notes);
        return 0;
    }

    /// <summary>
    /// The log for <paramref name="given"/>: a .jsonl path, or a session id (or its start)
    /// in any tool's logs. Null: the newest session started in <paramref name="cwd"/>, whichever tool ran it.
    /// </summary>
    static string Find(string? given, string cwd)
    {
        string claude = SessionLog.ConfigDir(), copilot = CopilotAdapter.ConfigDir;
        if (string.IsNullOrEmpty(given))
            return new[] { SessionLog.Newest(cwd, claude), CopilotLog.Newest(cwd, copilot) }
                .OfType<FileInfo>().MaxBy(f => f.LastWriteTimeUtc)?.FullName
                ?? throw new FactoryException($"usage: no Claude Code or Copilot CLI session for this folder in {claude} or {copilot}");
        if (given.EndsWith(".jsonl", StringComparison.Ordinal))
        {
            var file = Path.GetFullPath(given, cwd);
            return File.Exists(file) ? file : throw new FactoryException($"usage: no such file: {given}");
        }
        List<string> hits = [.. SessionLog.WithId(given, claude), .. CopilotLog.WithId(given, copilot)];
        return hits.Count switch
        {
            1 => hits[0],
            0 => throw new FactoryException($"usage: no session {given} in {claude} or {copilot}"),
            _ => throw new FactoryException($"usage: {hits.Count} sessions start with {given}; give more of the id"),
        };
    }

    static int Starts(string? fromRows, bool rowsOnly, int? count, DateTimeOffset? since, string cwd, Output output, TextReader stdin)
    {
        List<StartRow> rows;
        if (fromRows is not null) rows = FromRows(fromRows, cwd, stdin, StartRow.ReadTsv);
        else
        {
            try { rows = SessionStarts.ForFolder(cwd, SessionLog.ConfigDir(), count ?? (since is null ? DefaultSessions : null), since); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new FactoryException($"usage: cannot read the sessions: {e.Message}");
            }
        }
        if (rowsOnly)
        {
            output.Say(StartRow.Header);
            foreach (var r in rows) output.Say(r.ToTsv());
            return 0;
        }
        if (rows.Count == 0) throw new FactoryException("usage: no sessions with a model call found");
        StartsReport.Render(output, rows);
        return 0;
    }

    static List<T> FromRows<T>(string file, string cwd, TextReader stdin, Func<TextReader, List<T>> read)
    {
        try
        {
            using var reader = file == "-" ? null : new StreamReader(Path.GetFullPath(file, cwd), Output.Utf8);
            return read(reader ?? stdin);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException($"usage: cannot read {file}");
        }
    }
}
