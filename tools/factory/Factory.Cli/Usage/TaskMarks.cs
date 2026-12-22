using System.Text.RegularExpressions;

namespace Factory.Cli.Usage;

/// <summary>
/// When tasks start and end in a session, read from the `backlog` commands its
/// main thread ran in a shell. For any adapter whose tool logs shell commands.
/// </summary>
public sealed partial class TaskMarks
{
    readonly List<(DateTimeOffset Time, string Task, bool Starts)> marks = [];

    // `backlog task edit 27 -s "In Progress"` starts a task; any other status ends it.
    [GeneratedRegex(@"backlog\s+task\s+edit\s+([A-Za-z]*-?\d+(?:\.\d+)*)\b[^\n;&|]*?(?:-s|--status)\s+(?:""([^""]+)""|'([^']+)'|(\S+))")]
    private static partial Regex StatusEdit();

    /// <summary>Adds the status changes in a shell command run at <paramref name="time"/>.</summary>
    public void Add(string command, DateTimeOffset time)
    {
        foreach (Match match in StatusEdit().Matches(command))
        {
            var status = match.Groups[2].Success ? match.Groups[2].Value
                : match.Groups[3].Success ? match.Groups[3].Value : match.Groups[4].Value;
            var id = match.Groups[1].Value.ToUpperInvariant();
            if (char.IsAsciiDigit(id[0])) id = "TASK-" + id;
            marks.Add((time, id, status.Equals("In Progress", StringComparison.OrdinalIgnoreCase)));
        }
    }

    /// <summary>The task in progress at <paramref name="time"/>: set by the last start, cleared by its end; empty when none.</summary>
    public string At(DateTimeOffset? time)
    {
        var current = "";
        foreach (var (_, task, starts) in marks.Where(m => m.Time <= time).OrderBy(m => m.Time))
        {
            if (starts) current = task;
            else if (task == current) current = "";
        }
        return current;
    }
}
