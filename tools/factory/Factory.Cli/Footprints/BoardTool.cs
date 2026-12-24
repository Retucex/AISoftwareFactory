using System.Text.Json;

namespace Factory.Cli.Footprints;

/// <summary>One board, read and written through the `backlog` commands alone (conventions §5.2).</summary>
/// <param name="dir">The folder that holds the board's backlog/.</param>
public sealed class BoardTool(string backlog, string dir)
{
    readonly ToolReads reads = new();

    /// <summary>
    /// The release's backlog. On Windows its .cmd goes through cmd.exe, which cuts an argument at its first line
    /// end, so the program it starts is taken instead.
    /// </summary>
    public static string? Find(Toolkit toolkit)
    {
        var tool = Machine.Tool(toolkit, "backlog");
        if (tool is null || !OperatingSystem.IsWindows()) return tool;
        var modules = Path.Combine(Machine.ReleaseDir(toolkit.Version), "npm", "node_modules");
        return new[] { modules, Path.Combine(modules, "backlog.md", "node_modules") }.Where(Directory.Exists)
            .SelectMany(m => Directory.EnumerateDirectories(m, "backlog.md-windows-*")).Select(d => Path.Combine(d, "backlog.exe")).FirstOrDefault(File.Exists) ?? tool;
    }

    /// <summary>Starts reading the tasks that <see cref="Links"/> will be asked for.</summary>
    public void Start(IEnumerable<string> ids)
    {
        foreach (var id in ids) reads.Start(backlog, dir, "task", "view", id, "--json");
    }

    /// <summary>A task's references and documentation.</summary>
    public (List<string> References, List<string> Documentation) Links(string id)
    {
        var json = reads.Call(backlog, dir, "task", "view", id, "--json");
        try
        {
            using var doc = JsonDocument.Parse(json);
            var t = doc.RootElement.GetProperty("task");
            return (List(t, "references"), List(t, "documentation"));
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException) { throw new FactoryException($"backlog task view {id} --json gave output this toolkit cannot read"); }
    }

    public string Run(params string[] args)
    {
        var (code, stdout, stderr) = Machine.RunSplit(backlog, dir, args);
        return code == 0 ? stdout : throw new FactoryException($"backlog {string.Join(' ', args.Take(3))} failed in {dir}: {(stdout + stderr).Trim()}");
    }

    static List<string> List(JsonElement e, string key) =>
        e.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Array
            ? v.EnumerateArray().Where(i => i.ValueKind == JsonValueKind.String).Select(i => i.GetString() ?? "").Where(s => s.Length > 0).ToList() : [];
}
