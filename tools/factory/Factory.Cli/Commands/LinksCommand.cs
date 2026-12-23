using System.Text.Json;
using System.Text.RegularExpressions;
using Factory.Cli.Work;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory links [--json] [--repo NAME] [--workspace DIR] &lt;id&gt;`: an item
/// (task, decision, change, spec, knowledge doc or groma element) and the items
/// linked to it, each with the owning tool's command that shows it. Read-only;
/// reads Backlog.md and OpenSpec through their JSON commands and groma through
/// `groma view`, save the exceptions in docs/conventions.md §5.2. In a registered repo
/// it reads the workspace that registers it, never the repo's own board or openspec/. The --json shape
/// is documented in docs/user-guide.md and is what the work view reads.
/// </summary>
public static partial class LinksCommand
{
    public const int SchemaVersion = 1;

    public static int Run(string[] args, string cwd, Output output)
    {
        string? workspace = null, repo = null, query = null;
        var json = false;
        for (var i = 0; i < args.Length; i++)
        {
            string Value() => i + 1 < args.Length ? args[++i] : throw new FactoryException($"links: {args[i]} needs a value");
            switch (args[i])
            {
                case "--workspace": workspace = Value(); break;
                case "--repo": repo = Value(); break;
                case "--json": json = true; break;
                default:
                    if (args[i].StartsWith('-')) throw new FactoryException($"links: unknown option {args[i]}");
                    if (query is not null) throw new FactoryException("links: give one item");
                    query = args[i];
                    break;
            }
        }
        if (query is null) throw new FactoryException("links: name an item: a task or decision ID, a change, a spec, a knowledge doc or a groma:<id> element");

        var (root, message, footprint) = Locate(workspace, cwd);
        // At full the repo has a board of its own, so an ID may be refused: say which workspace is read only once it is not.
        var ownBoard = footprint == "full";
        if (!ownBoard) SayWorkspace();
        var graph = WorkLoader.Load(root, "links");
        var items = graph.Find(query, repo);
        if (ownBoard)
        {
            if (BoardItem(query, items) is { } own)
                throw new FactoryException($"links: this repo keeps its own board, which links does not read; show {own.Id} with: {own.Show}"
                    + $" (for the workspace's item of that ID, add --workspace {root})");
            SayWorkspace();
        }
        if (items.Count == 0)
            throw new FactoryException($"links: no task, decision, change, spec, knowledge doc or groma element is named {query}"
                + (footprint is "specs" or "full" ? $" in {root}; this repo's own openspec/ is not read (list its changes with: openspec list)" : ""));
        if (items.Count > 1)
            throw new FactoryException($"links: {query} names {items.Count} items: "
                + string.Join(", ", items.Select(Describe))
                + "; prefix it with its kind (task:, decision:, change:, spec:, doc:, notice:) or pass --repo");

        var item = items[0];
        var links = graph.Links(item);
        if (json) WriteJson(output.Writer, item, links);
        else WriteText(output, item, links);
        return 0;

        // With --json, stdout carries only the answer.
        void SayWorkspace()
        {
            if (message is not null)
                (json ? new Output(Console.Error) : output).Say($"{message} Run the commands below there; their paths start there too.{(json ? "" : "\n")}");
        }
    }

    /// <summary>
    /// The workspace to read, the line that names it (null in the workspace itself or with --workspace), and the
    /// footprint of the registered repo links runs in, null elsewhere. A factory.yml here or above comes before a registration.
    /// </summary>
    static (string Root, string? Message, string? Footprint) Locate(string? given, string cwd)
    {
        if (string.IsNullOrEmpty(given) && Toolkit.FindUp(cwd, Workspace.ConfigFile) is null && Repos.Top(cwd) is { } top)
        {
            if (Repos.OriginUrl(top) is not { } url || Repos.Find(url) is not { } reg)
                throw new FactoryException($"links: no workspace on this machine registers {top}; add it with: factory register {top}");
            Workspace.Resolve("links", reg.Workspace, cwd); // a listed folder may have lost its factory.yml
            return (reg.Workspace, $"This repo is registered in the workspace {reg.Workspace}.", reg.Footprint);
        }
        var found = Workspace.Locate("links", given, cwd);
        return (found.Root, found.Message, null);
    }

    /// <summary>
    /// The task or decision <paramref name="query"/> asks for and the backlog command that shows it, or null when it
    /// asks for something else. An ID the workspace's board lacks counts by its form, unless another item has that name.
    /// </summary>
    static (string Id, string Show)? BoardItem(string query, List<WorkItem> items)
    {
        var parts = BoardId().Match(query.Trim());
        var kind = items.FirstOrDefault(i => i.Kind is ItemKind.Task or ItemKind.Decision)?.Kind;
        if (kind is null && (items.Count > 0 || !parts.Success)) return null;
        var id = parts.Success ? parts.Groups["id"].Value : query.Trim();
        var decision = kind == ItemKind.Decision || (kind is null && id.StartsWith("decision-", StringComparison.OrdinalIgnoreCase));
        return (id, $"backlog {(decision ? "decision" : "task")} view {id}");
    }

    // A task or decision ID as Backlog.md writes it (TASK-7, TASK-7.1, decision-3), with or without its kind.
    [GeneratedRegex(@"^((task|decision):)?(?<id>[a-z]+-[0-9]+(\.[0-9]+)*)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BoardId();

    static string Describe(WorkItem i) => $"{i.KindName} {i.Id}" + (i.Repo is null ? "" : $" (repo {i.Repo})");

    static void WriteText(Output output, WorkItem item, List<Link> links)
    {
        output.Say($"{Describe(item)}{Title(item)}{Status(item)}");
        output.Say($"  {item.Open}");
        output.Say("");
        if (links.Count == 0)
        {
            output.Say("No linked items.");
            return;
        }
        foreach (var group in links.GroupBy(l => l.Relation))
        {
            output.Say(group.Key.Replace('-', ' '));
            foreach (var l in group)
            {
                var i = l.Item;
                output.Say(i.Kind == ItemKind.Reference
                    ? $"  {i.Id}"
                    : $"  {Describe(i)}{Title(i)}{Status(i)}{(l.Via is null ? "" : $" via {l.Via}")}\n      {i.Open}");
            }
        }
    }

    static string Title(WorkItem i) => i.Title.Length > 0 && i.Title != i.Id ? $": {i.Title}" : "";
    static string Status(WorkItem i) => i.Status.Length > 0 ? $" [{i.Status}{(i.Reason is null ? "" : $": {i.Reason}")}]" : "";

    static void WriteJson(TextWriter writer, WorkItem item, List<Link> links)
    {
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            w.WriteStartObject();
            w.WriteNumber("schemaVersion", SchemaVersion);
            w.WriteString("kind", "links");
            w.WritePropertyName("item");
            WriteItem(w, item, null);
            w.WriteStartArray("links");
            foreach (var l in links) WriteItem(w, l.Item, l.Relation, l.Via);
            w.WriteEndArray();
            w.WriteEndObject();
        }
        writer.Write(Output.Utf8.GetString(stream.ToArray()) + "\n");
    }

    static void WriteItem(Utf8JsonWriter w, WorkItem i, string? relation, string? via = null)
    {
        w.WriteStartObject();
        if (relation is not null) w.WriteString("relation", relation);
        w.WriteString("kind", i.KindName);
        w.WriteString("id", i.Id);
        w.WriteString("title", i.Title);
        w.WriteString("status", i.Status);
        if (i.Reason is not null) w.WriteString("reason", i.Reason);
        if (i.Repo is null) w.WriteNull("repo"); else w.WriteString("repo", i.Repo);
        w.WriteString("open", i.Open);
        if (via is not null) w.WriteString("via", via);
        w.WriteEndObject();
    }
}
