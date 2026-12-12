using Factory.Cli.Usage;
using Factory.Cli.Usage.ClaudeCode;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory usage [SESSION] [--rows] [--from-rows FILE]`: token usage of one
/// session, per agent, model and task. SESSION is a Claude Code transcript path
/// or session id; without it, the newest session started in this folder.
/// --rows prints the tool-neutral rows instead; --from-rows reports on rows any
/// adapter wrote ('-' reads stdin). See docs/usage-report.md.
/// </summary>
public static class UsageCommand
{
    public static int Run(string[] args, string cwd, Output output, TextReader stdin)
    {
        string? session = null, fromRows = null;
        var rowsOnly = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--rows": rowsOnly = true; break;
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

        List<UsageRow> rows;
        SessionUsage? read = null;
        if (fromRows is not null)
        {
            try
            {
                using var reader = fromRows == "-" ? null : new StreamReader(Path.GetFullPath(fromRows, cwd), Output.Utf8);
                rows = UsageRow.ReadTsv(reader ?? stdin);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new FactoryException($"usage: cannot read {fromRows}");
            }
        }
        else
        {
            var path = SessionLog.Find(session, cwd, SessionLog.ConfigDir());
            try { read = SessionLog.Read(path); }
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
}
