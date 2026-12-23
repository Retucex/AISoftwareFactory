using System.Text.RegularExpressions;
using Factory.Cli.Backlog;
using Factory.Cli.Work;

namespace Factory.Cli.Footprints;

/// <summary>What changing boards did to a repo's tasks and decisions: their new numbers, and where their files are.</summary>
/// <param name="Numbers">Old number to new one, tasks and decisions together.</param>
/// <param name="Files">Each new number's file, from the root that holds the new board.</param>
/// <param name="OldBoard">What to call the old board in a text, and <paramref name="NewBoard"/> the new one.</param>
public sealed partial record BoardMap(IReadOnlyDictionary<string, string> Numbers, IReadOnlyDictionary<string, string> Files, string OldBoard, string NewBoard)
{
    /// <summary>The new place of an item's file on the old board; null when <paramref name="path"/> is no such file.</summary>
    /// <param name="linkable">Whether the text that names it is in the folder that holds the new board, so that a link can lead there.</param>
    public NewPlace? Place(string path, bool linkable = true) =>
        ItemFile().Match(path) is not { Success: true } m ? null
        : !Numbers.TryGetValue(m.Groups[1].Value, out var id) ? new(null, m.Groups[1].Value, "on " + OldBoard)
        : linkable && Files.TryGetValue(id, out var file) ? new(file, id) : new(null, id, "on " + NewBoard);

    [GeneratedRegex(@"^backlog/(?:tasks|completed|decisions)/([A-Za-z]+-\d+(?:\.\d+)*) - .*\.md$", RegexOptions.IgnoreCase)] private static partial Regex ItemFile();
}

/// <summary>
/// Recreates tasks and decisions of one board on another through Backlog.md's commands, from a repo's board to
/// its workspace's or back. The caller says which. It takes nothing off the old board.
/// </summary>
/// <param name="repo">The repo's name: its tasks' label and the start of its decisions' titles on the workspace's board.</param>
/// <param name="intoRepo">Whether <paramref name="to"/> is the repo's own board, where every item is that repo's.</param>
/// <param name="place">The new place of any other file the items name, from the root of the old board.</param>
public sealed partial class BoardCopy(BoardTool from, BoardTool to, string repo, bool intoRepo, Func<string, NewPlace?> place, Output output)
{
    internal const string WorkspaceBoard = "the workspace's board";

    /// <summary>
    /// Creates every item first, so that all numbers are known, then gives each its text. Tasks get their
    /// numbers in the order they had on the old board, a parent before its subtasks.
    /// </summary>
    public BoardMap Run(IReadOnlyList<BacklogTask> tasks, IReadOnlyList<string> decisions)
    {
        var order = new List<string>();
        var moving = tasks.ToDictionary(t => t.Id, StringComparer.OrdinalIgnoreCase);
        from.Start("task", moving.Keys);
        from.Start("decision", decisions);
        var old = moving.Keys.ToDictionary(id => id, from.Task, StringComparer.OrdinalIgnoreCase);
        foreach (var t in tasks.OrderBy(t => t.Ordinal ?? int.MaxValue).ThenBy(t => t, IdOrder.Instance)) Add(t.Id);
        void Add(string id)
        {
            if (order.Contains(id, StringComparer.OrdinalIgnoreCase)) return;
            if (old[id].Parent is { Length: > 0 } p && moving.ContainsKey(p)) Add(p);
            order.Add(id);
        }

        var numbers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var texts = decisions.Order(Comparer<string>.Create(IdOrder.Compare)).Select(from.Decision).ToList();
        foreach (var d in texts)
            numbers[d.Id] = to.Create(["decision", "create", .. d.Status.Length > 0 ? new[] { "-s", d.Status } : [], "--", Title(d.Title)]);
        foreach (var id in order)
        {
            var t = old[id];
            // The new board's defaults for assignee and Definition of Done are for new work.
            var args = new List<string> { "task", "create", "--no-dod-defaults", "-a", string.Join(',', t.Assignees) };
            if (Labels(t.Labels) is { Count: > 0 } labels) args.AddRange(["-l", string.Join(',', labels)]);
            if (numbers.TryGetValue(t.Parent, out var parent)) args.AddRange(["-p", parent]);
            numbers[id] = to.Create([.. args, "--", t.Title]);
        }

        // Titles before texts: a new title is a new file name, which links use.
        var renumber = new MovedText(numbers, element: Element);
        foreach (var d in texts)
            if (renumber.Apply(Title(d.Title), "", "") is var title && title != Title(d.Title)) to.Run("decision", "edit", numbers[d.Id], "-t", title);
        foreach (var id in order)
            if (renumber.Apply(old[id].Title, "", "") is var title && title != old[id].Title) to.Run("task", "edit", numbers[id], "-t", title);

        var map = new BoardMap(numbers, Files(numbers.Values), intoRepo ? WorkspaceBoard : $"{repo}'s old board", intoRepo ? $"{repo}'s board" : WorkspaceBoard);
        var moved = new MovedText(numbers, p => map.Place(p) ?? place(p), Element);
        foreach (var d in texts)
        {
            Write(d, moved, map);
            output.Ok($"{d.Id} is {numbers[d.Id]} now: {renumber.Apply(Title(d.Title), "", "")}");
        }
        var wrote = order.Select(id => (Old: old[id], Id: numbers[id], New: Write(old[id], moved, map))).ToList();
        to.Start("task", wrote.Select(w => w.Id));
        foreach (var (was, id, meant) in wrote)
        {
            output.Ok($"{was.Id} is {id} now: {renumber.Apply(was.Title, "", "")}");
            if (Differs(meant, to.Task(id)) is { Count: > 0 } differ)
                output.Warn($"{id}: backlog did not take all of {was.Id}'s {string.Join(", ", differ)}; compare the two and complete {id}");
        }
        return map;
    }

    /// <summary>Gives a new task all but its title, labels and parent, and returns what it should now hold.</summary>
    TaskItem Write(TaskItem t, MovedText moved, BoardMap map)
    {
        var id = map.Numbers[t.Id];
        // The files' names do not matter: a task's text has links from its board's folder of tasks.
        const string file = "backlog/tasks/x.md";
        string Text(string s) => moved.Apply(s, file, file);
        List<string> Fields(IEnumerable<string> l) => l.Select(moved.Field).ToList();

        var now = t with
        {
            Id = id,
            Labels = Labels(t.Labels),
            Dependencies = t.Dependencies.Where(map.Numbers.ContainsKey).Select(d => map.Numbers[d]).ToList(),
            References = Fields(t.References), Documentation = Fields(t.Documentation), ModifiedFiles = Fields(t.ModifiedFiles),
            Description = Text(t.Description), Plan = Text(t.Plan), Notes = Text(t.Notes), Summary = Text(t.Summary),
            Criteria = t.Criteria.Select(c => c with { Text = Text(c.Text) }).ToList(),
            DefinitionOfDone = t.DefinitionOfDone.Select(c => c with { Text = Text(c.Text) }).ToList(),
            Comments = t.Comments.Select(c => c with { Body = Text(c.Body) }).ToList(),
        };

        var args = new List<string>();
        void Option(string name, string value) { if (value.Length > 0) args.AddRange([name, value]); }
        void Each(string name, IEnumerable<string> values) { foreach (var v in values) Option(name, v); }
        void Checks(string add, string check, IReadOnlyList<CheckItem> items)
        {
            Each(add, items.Select(i => i.Text));
            Each(check, items.Index().Where(i => i.Item.Checked).Select(i => (i.Index + 1).ToString()));
        }
        Option("-d", now.Description);
        Checks("--ac", "--check-ac", now.Criteria);
        Checks("--dod", "--check-dod", now.DefinitionOfDone);
        Option("--plan", now.Plan);
        Option("--notes", now.Notes);
        Option("--final-summary", now.Summary);
        Option("--due-date", now.DueDate);
        Option("--dep", string.Join(',', now.Dependencies));
        Each("--ref", now.References);
        Each("--doc", now.Documentation);
        Each("--modified-file", now.ModifiedFiles);
        if (args.Count > 0) to.Run(["task", "edit", id, .. args]);

        // The two boards may not know the same ones.
        foreach (var (option, value) in new[] { ("--priority", t.Priority), ("--type", t.Type), ("--project", t.Project) })
            if (value.Length > 0 && to.Try("task", "edit", id, option, value) is { } why)
                output.Warn($"{id}: {option[2..]} {value} of {t.Id} was not taken over: {why}");
        if (t.Milestone.Length > 0) output.Warn($"{id}: milestone {t.Milestone} of {t.Id} was not taken over; milestones are each board's own");

        foreach (var c in now.Comments)
            to.Run(["task", "edit", id, "--comment", c.Body, .. c.Author.Length > 0 ? new[] { "--comment-author", c.Author } : []]);
        return now;
    }

    void Write(DecisionItem d, MovedText moved, BoardMap map)
    {
        const string file = "backlog/decisions/x.md";
        var t = DecisionText.Of(QualifyRelated(d.Content, map.Numbers.Keys, intoRepo ? "the workspace's" : repo + "'s"));
        var args = new List<string>();
        foreach (var (option, text) in new[] { ("--context", t.Context), ("--decision", t.Decision), ("--consequences", t.Consequences), ("--alternatives", t.Alternatives) })
            if (text.Length > 0) args.AddRange([option, moved.Apply(text, file, file)]);
        if (map.Numbers.TryGetValue(d.SupersededBy, out var by)) args.AddRange(["--superseded-by", by]);
        if (args.Count > 0) to.Run(["decision", "edit", map.Numbers[d.Id], .. args]);
    }

    /// <summary>
    /// Puts <paramref name="whose"/> before a Related entry for a task or decision that stays behind: its number
    /// means nothing on the new board, or another item, and `factory index` checks an entry that starts with one.
    /// </summary>
    internal static string QualifyRelated(string content, IEnumerable<string> moving, string whose)
    {
        var moves = moving.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var inside = false;
        return string.Join('\n', content.ReplaceLineEndings("\n").Split('\n').Select(line =>
        {
            var t = line.TrimStart();
            // Back on the workspace's board, whose numbers stay reserved, an entry named so by the move into the repo is right without it.
            const string back = "the workspace's ";
            if (whose != back.TrimEnd() && inside && t.Length > 2 && t[2..].StartsWith(back, StringComparison.Ordinal)
                && WorkLoader.ParseEntry(t[(2 + back.Length)..]) is { } own && DecisionLinks.IsTaskOrDecision(own.Name))
                return line[..^t.Length] + t[..2] + t[(2 + back.Length)..];
            if (t.StartsWith('#')) inside = Related().IsMatch(t);
            else if (t.StartsWith("<!-- SECTION:", StringComparison.Ordinal)) inside = false;
            else if (inside && t.Length > 2 && t[0] is '-' or '*' && WorkLoader.ParseEntry(t[2..].Trim()) is { } e && DecisionLinks.IsTaskOrDecision(e.Name) && !moves.Contains(e.Name))
                return line[..^t.Length] + t[..2] + whose + " " + t[2..].TrimStart();
            return line;
        }));
    }

    /// <summary>On the workspace's board the repo's label says whose a task is, and its name whose a decision is.</summary>
    List<string> Labels(IReadOnlyList<string> labels)
    {
        var others = labels.Where(l => !l.Equals(repo, StringComparison.OrdinalIgnoreCase)).ToList();
        return intoRepo ? others : [repo, .. others];
    }

    string Title(string title)
    {
        var bare = title.StartsWith(repo + ":", StringComparison.OrdinalIgnoreCase) ? title[(repo.Length + 1)..].TrimStart() : title;
        return intoRepo ? bare : $"{repo}: {bare}";
    }

    /// <summary>`groma:motor` on a repo's own board is `groma:pilot/motor` on the workspace's.</summary>
    string Element(string reference) => WorkGraph.GromaRef(reference) is not { } g ? reference
        : intoRepo ? g.Repo is { } r && r.Equals(repo, StringComparison.OrdinalIgnoreCase) ? WorkGraph.GromaPrefix + g.Id : reference
        : g.Repo is null ? $"{WorkGraph.GromaPrefix}{repo}/{g.Id}" : reference;

    /// <summary>The files of the items <paramref name="ids"/>, by name: no command gives a decision's.</summary>
    Dictionary<string, string> Files(IEnumerable<string> ids)
    {
        var found = BoardIds.Files(to.Dir).ToLookup(f => f.Id, f => f.Rel, StringComparer.OrdinalIgnoreCase);
        return ids.Where(found.Contains).ToDictionary(id => id, id => found[id].First(), StringComparer.OrdinalIgnoreCase);
    }

    static List<string> Differs(TaskItem meant, TaskItem got)
    {
        var differ = new List<string>();
        void Same(string name, IEnumerable<string> a, IEnumerable<string> b)
        {
            if (!a.Select(x => x.Trim()).SequenceEqual(b.Select(x => x.Trim()))) differ.Add(name);
        }
        static IEnumerable<string> Lines(IReadOnlyList<CheckItem> l) => l.Select(c => (c.Checked ? "x " : "  ") + c.Text).Select(s => "|" + s);
        Same("description", [meant.Description], [got.Description]);
        Same("acceptance criteria", Lines(meant.Criteria), Lines(got.Criteria));
        Same("definition of done", Lines(meant.DefinitionOfDone), Lines(got.DefinitionOfDone));
        Same("plan", [meant.Plan], [got.Plan]);
        Same("notes", [meant.Notes], [got.Notes]);
        Same("final summary", [meant.Summary], [got.Summary]);
        Same("comments", meant.Comments.SelectMany(c => new[] { c.Author, c.Body }), got.Comments.SelectMany(c => new[] { c.Author, c.Body }));
        Same("labels", meant.Labels, got.Labels);
        Same("dependencies", meant.Dependencies, got.Dependencies);
        Same("references", meant.References, got.References);
        Same("documentation", meant.Documentation, got.Documentation);
        Same("modified files", meant.ModifiedFiles, got.ModifiedFiles);
        return differ;
    }

    [GeneratedRegex(@"^#{1,6}\s+Related\s*$", RegexOptions.IgnoreCase)] private static partial Regex Related();
}

/// <summary>The items a board holds, archived ones too, by its files' names: an archived item's number stays taken, and no command lists them.</summary>
public static partial class BoardIds
{
    public static IEnumerable<(string Id, string Rel)> Files(string dir) =>
        new[] { "tasks", "completed", "decisions", "archive/tasks", "archive/decisions" }.Where(f => Directory.Exists(Path.Combine(dir, "backlog", f)))
            .SelectMany(f => Directory.EnumerateFiles(Path.Combine(dir, "backlog", f), "*.md").Select(p => (Match: Item().Match(Path.GetFileName(p)), Rel: $"backlog/{f}/{Path.GetFileName(p)}")))
            .Where(f => f.Match.Success).Select(f => (f.Match.Groups[1].Value, f.Rel));

    /// <summary>The id of the item in the file <paramref name="rel"/>, from its name; null for any other file.</summary>
    public static string? Of(string rel) => Item().Match(rel[(rel.LastIndexOf('/') + 1)..]) is { Success: true } m ? m.Groups[1].Value : null;

    [GeneratedRegex(@"^([A-Za-z]+-\d+(?:\.\d+)*) - ")] private static partial Regex Item();
}
