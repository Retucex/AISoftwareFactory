using Factory.Cli.Work;

namespace Factory.Cli.Tui;

/// <summary>What an update asks for before it runs.</summary>
public enum Ask { Nothing, Choice, Text, Confirm }

/// <summary>
/// One command of an owning tool (`backlog`, `openspec`, `groma`, or `factory` itself), run from the
/// store of <see cref="Repo"/>: its <see cref="Checkout"/> when it keeps its files there, else
/// targets/&lt;repo&gt;/; the workspace root when null.
/// </summary>
public sealed record ToolCall(string Tool, string? Repo, IReadOnlyList<string> Args, string? Checkout = null)
{
    /// <summary>The command as a person would type it from the workspace root.</summary>
    public string Text => (Checkout is not null ? $"cd {WorkItem.Quoted(Checkout)} && " : Repo is null ? "" : $"cd targets/{Repo} && ") + string.Join(' ', Args.Prepend(Tool).Select(Quote));

    static string Quote(string a) => a.Length > 0 && a.All(c => char.IsLetterOrDigit(c) || "-_./@:,".Contains(c)) ? a : $"\"{a.Replace("\"", "\\\"")}\"";
}

/// <summary>One command, and the command that takes it back if a later step fails.</summary>
public sealed record Step(ToolCall Do, ToolCall? Undo = null);

/// <summary>
/// One update the work view offers for an item (knowledge/research/unified-work-view.md §4).
/// <see cref="Steps"/> turns the answer (a choice, text, or "" when nothing is
/// asked) into the owning tool's commands. An update with <see cref="Shown"/>
/// runs nothing: the view shows that text, the command to run by hand.
/// </summary>
public sealed record Update(string Name, Ask Ask, Func<string, IReadOnlyList<Step>> Steps)
{
    public IReadOnlyList<string> Choices { get; init; } = [];
    /// <summary>The text a Text update starts with.</summary>
    public string Initial { get; init; } = "";
    /// <summary>The question a Confirm update asks.</summary>
    public string Question { get; init; } = "";
    public string? Shown { get; init; }
    /// <summary>False for read-only commands (validate): no reload after.</summary>
    public bool Writes { get; init; } = true;
}

/// <summary>What running an update's steps gave: success and the tools' output, or the error.</summary>
public sealed record Outcome(bool Ok, string Message);

/// <summary>
/// The updates `factory view` offers, each one run through the owning tool's
/// command. The view never edits a tool's files.
/// </summary>
public static class Updates
{
    public static readonly string[] Priorities = ["high", "medium", "low"];

    /// <summary>A task's updates: status, labels, assignee, priority, comment, and archive as wontfix.</summary>
    /// <param name="dependents">Tasks that depend on this one; an archived task still blocks them.</param>
    /// <param name="checkout">The checkout whose board has the task; null for the workspace's board.</param>
    public static List<Update> ForTask(WorkTask t, IReadOnlyList<string> statuses, IReadOnlyList<string> dependents, string? checkout = null)
    {
        ToolCall Backlog(string[] args) => new("backlog", t.Repo, args, checkout);
        IReadOnlyList<Step> Edit(params string[] args) => [new(Backlog(["task", "edit", t.Id, .. args]))];
        var updates = new List<Update>
        {
            new("Set status", Ask.Choice, s => Edit("-s", s))
                { Choices = statuses.Where(s => !s.Equals(t.Status, StringComparison.OrdinalIgnoreCase)).ToList() },
            new("Add a label", Ask.Text, l => Edit("--add-label", l.Trim())),
        };
        if (t.Labels.Count > 0)
            updates.Add(new("Remove a label", Ask.Choice, l => Edit("--remove-label", l)) { Choices = t.Labels });
        updates.Add(new("Assign", Ask.Text, a => Edit("-a", Assignees(a))) { Initial = string.Join(", ", t.Assignees ?? []) });
        updates.Add(new("Set priority", Ask.Choice, p => Edit("--priority", p))
            { Choices = Priorities.Where(p => !p.Equals(t.Priority, StringComparison.OrdinalIgnoreCase)).ToList() });
        updates.Add(new("Comment", Ask.Text, c => Edit("--comment", c)));

        var labelled = t.Labels.Contains("wontfix", StringComparer.OrdinalIgnoreCase);
        var question = $"Archive {t.Id} as wontfix? It leaves the board; its ID and record are kept.";
        if (dependents.Count > 0)
            question += $"\n\nIt still blocks {string.Join(", ", dependents)}: drop it from their dependencies first.";
        updates.Add(new("Archive as wontfix", Ask.Confirm, _ =>
        [
            new(Backlog(["task", "edit", t.Id, "--add-label", "wontfix"]),
                labelled ? null : Backlog(["task", "edit", t.Id, "--remove-label", "wontfix"])),
            new(Backlog(["task", "archive", t.Id])),
        ]) { Question = question });
        return updates;
    }

    /// <summary>An active change's updates: validate, and archive shown as the commands to run.</summary>
    public static List<Update> ForChange(WorkItem change)
    {
        if (change.Status == WorkGraph.Archived) return [];
        // In its own checkout a repo's change needs no option: each command finds the store from there.
        var inCheckout = change.Checkout is not null;
        var store = change.Repo is null || inCheckout ? "" : $" --store {change.Repo}";
        var repo = change.Repo is null || inCheckout ? "" : $" --repo {change.Repo}";
        return
        [
            new("Validate", Ask.Nothing, _ => [new(new ToolCall("openspec", change.Repo, ["validate", change.Id, "--type", "change", "--no-interactive"], change.Checkout))])
                { Writes = false },
            new("Archive (shows the commands)", Ask.Nothing, _ => [])
            {
                Shown = $"The view does not archive a change (docs/workflow.md §2.6). When its slices are done, run{(inCheckout ? $" in {change.Checkout}" : "")}:\n\n"
                    + $"factory tasks-md {change.Id}{repo}\nopenspec archive {change.Id}{store}\nfactory relink {change.Id}{repo}\n\nor ask an agent to use the archive skill.",
            },
        ];
    }

    /// <summary>A notice's one update: switch it off when it is active, else on. `factory notices` refuses to activate one that has ended.</summary>
    public static List<Update> ForNotice(WorkItem notice)
    {
        var verb = notice.Status == "active" ? "deactivate" : "activate";
        var id = notice.Id["notices/".Length..];
        return [new(char.ToUpperInvariant(verb[0]) + verb[1..], Ask.Nothing, _ => [new(new ToolCall("factory", null, ["notices", verb, id]))])];
    }

    /// <summary>A groma element's one update: add a tag.</summary>
    public static List<Update> ForElement(WorkItem element) =>
    [
        new("Add a tag", Ask.Text, tag => [new(new ToolCall("groma", element.Repo, ["edit", element.Id, "--add-tags", tag.Trim()], element.Checkout))]),
    ];

    /// <summary>Checks an answer before anything runs; returns why it cannot be used, or null.</summary>
    public static string? Check(Update u, string answer) => u.Ask switch
    {
        Ask.Choice when !u.Choices.Contains(answer) => "Pick one of the choices.",
        Ask.Text when u.Name != "Assign" && answer.Trim().Length == 0 => "Nothing was entered.",
        _ => null,
    };

    /// <summary>
    /// Runs the steps in order and stops at the first that fails. The steps
    /// before it are then taken back, newest first, so a failed update changes
    /// nothing; the error names the command and gives the tool's output.
    /// </summary>
    public static Outcome Run(IReadOnlyList<Step> steps, Func<ToolCall, (int Code, string Stdout, string Stderr)> exec)
    {
        var done = new List<Step>();
        var output = new List<string>();
        foreach (var step in steps)
        {
            var (code, stdout, stderr) = exec(step.Do);
            if (code != 0)
            {
                var error = $"{step.Do.Text} failed (exit {code}):\n{(stderr + stdout).Trim()}";
                foreach (var back in Enumerable.Reverse(done).Select(d => d.Undo).OfType<ToolCall>())
                    if (exec(back) is { Code: not 0 } u)
                        error += $"\n\nTaking back an earlier step failed too: {back.Text}\n{(u.Stderr + u.Stdout).Trim()}";
                return new(false, error);
            }
            done.Add(step);
            if (stdout.Trim().Length > 0) output.Add(stdout.Trim());
        }
        return new(true, string.Join('\n', output));
    }

    /// <summary>`-a`'s value: names split on commas or spaces, each with a leading @; empty clears.</summary>
    public static string Assignees(string text) => string.Join(',',
        text.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(n => n.StartsWith('@') ? n : "@" + n));
}
