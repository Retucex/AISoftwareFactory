using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Factory.Cli.Okf;

namespace Factory.Cli;

/// <summary>
/// Model tiers in Claude Code (decision-13). A factory skill or subagent definition asks for a tier
/// in its frontmatter (`tier: fast`), never a model. The adapter maps each tier to a model
/// (adapters/claude-code/tiers.json, embedded; a workspace's factory.yml may change it) and writes it
/// as `model:` under the tier in the release's copy, which Claude Code loads in place.
///
/// Only a subagent definition and a skill with `context: fork` get one. In any other skill the field
/// would change the model of the person's own turn (https://code.claude.com/docs/en/skills).
/// </summary>
public static partial class Tiers
{
    const string Tool = "claude-code";
    const string Default = "default";

    /// <summary>The tiers a definition may ask for.</summary>
    public static readonly string[] Names = ["fast", Default, "deep"];

    /// <summary>The model of each tier but default, and the factory.yml that changed one, or null.</summary>
    public sealed record Mapping(IReadOnlyDictionary<string, string> Models, string? From);

    public enum State { Default, Applied, InSession, Unknown }

    /// <summary>One definition: its path in the skills folder, its tier, its text now and as the mapping wants it.</summary>
    public sealed record Definition(string File, string Tier, State State, string? Model, string Text, string Wanted);

    /// <summary>The mapping a workspace sets: the adapter's, with the workspace's `tiers: claude-code:` over it.</summary>
    public static Mapping For(string? workspace)
    {
        var models = BuiltIn();
        var file = workspace is null ? null : Path.Combine(workspace, Workspace.ConfigFile);
        if (file is null || !File.Exists(file) || Yaml.Load(file).Map("tiers")?.Map(Tool) is not { } map) return new(models, null);
        var any = false;
        foreach (var (tier, model) in map.Scalars())
        {
            if (tier == Default) throw new FactoryException($"{file}: tiers: {Tool}: default is the session's own model and cannot be mapped");
            if (!models.ContainsKey(tier)) throw new FactoryException($"{file}: tiers: {Tool}: no tier '{tier}'; map {string.Join(" or ", models.Keys)}");
            if (model is null || !ModelName().IsMatch(model)) throw new FactoryException($"{file}: tiers: {Tool}: {tier} needs a model name");
            models[tier] = model;
            any = true;
        }
        return new(models, any ? file : null);
    }

    /// <summary>
    /// The mapping for this machine. The skills are installed once per machine, so one workspace
    /// decides: the default one, the first listed. Another that maps tiers differently is named.
    /// </summary>
    public static Mapping ForMachine(Output output)
    {
        var workspaces = Machine.Workspaces();
        var mapping = For(workspaces.FirstOrDefault());
        foreach (var ws in workspaces.Skip(1))
        {
            try
            {
                var other = For(ws);
                if (mapping.Models.Any(m => other.Models[m.Key] != m.Value))
                    output.Warn($"tiers: in {Path.Combine(ws, Workspace.ConfigFile)} is not used: the default workspace, {workspaces[0]}, sets the mapping");
            }
            catch (FactoryException e) { output.Warn(e.Message); }
        }
        return mapping;
    }

    /// <summary>The definitions in a skills folder: each skill's SKILL.md and the subagents under agents/, as relative paths.</summary>
    public static IEnumerable<string> Definitions(string skills)
    {
        if (!Directory.Exists(skills)) return [];
        var agents = Path.Combine(skills, "agents");
        return Directory.EnumerateDirectories(skills).Select(d => Path.Combine(d, "SKILL.md")).Where(File.Exists)
            .Concat(Directory.Exists(agents) ? Directory.EnumerateFiles(agents, "*.md", SearchOption.AllDirectories) : [])
            .Select(f => Path.GetRelativePath(skills, f).Replace('\\', '/')).Order(StringComparer.Ordinal);
    }

    /// <summary>Each definition that has a `tier`, with the text <paramref name="mapping"/> gives it; with none, as shipped.</summary>
    public static List<Definition> Read(string skills, Mapping? mapping)
    {
        var found = new List<Definition>();
        foreach (var file in Definitions(skills))
        {
            var text = File.ReadAllText(Path.Combine(skills, file));
            var fm = Frontmatter.Parse(text);
            if (fm.State != FrontmatterState.Closed || !fm.Values.TryGetValue("tier", out var tier)) continue;
            var subagent = file.StartsWith("agents/", StringComparison.Ordinal) || fm.Get("context") == "fork";
            var state = !Names.Contains(tier) ? State.Unknown : tier == Default ? State.Default : subagent ? State.Applied : State.InSession;
            var model = state == State.Applied ? mapping?.Models[tier] : null;
            found.Add(new(file, tier, state, model, text, WithModel(text, model)));
        }
        return found;
    }

    /// <summary>Writes the definitions whose text is not the wanted one.</summary>
    public static void Write(string skills, IEnumerable<Definition> definitions)
    {
        foreach (var d in definitions.Where(d => d.Text != d.Wanted))
            try { File.WriteAllText(Path.Combine(skills, d.File), d.Wanted, Output.Utf8); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                throw new FactoryException($"adapter: cannot write {Path.Combine(skills, d.File)}: {e.Message}");
            }
    }

    /// <summary>The text with `model:` right under `tier:` in its frontmatter, or with no model. Shipped text never has one.</summary>
    static string WithModel(string text, string? model)
    {
        var lines = text.Split('\n').ToList();
        for (var i = 1; i < lines.Count && !lines[i].StartsWith("---", StringComparison.Ordinal); i++)
        {
            if (lines[i].StartsWith("model:", StringComparison.Ordinal)) lines.RemoveAt(i--);
            else if (model is not null && lines[i].StartsWith("tier:", StringComparison.Ordinal))
                lines.Insert(++i, $"model: {model}{(lines[i - 1].EndsWith('\r') ? "\r" : "")}");
        }
        return string.Join('\n', lines);
    }

    static Dictionary<string, string> BuiltIn()
    {
        using var s = typeof(Tiers).Assembly.GetManifestResourceStream("claude-code-tiers.json")
            ?? throw new InvalidOperationException("claude-code-tiers.json is not embedded");
        return JsonNode.Parse(s)!.AsObject().ToDictionary(e => e.Key, e => e.Value!.GetValue<string>());
    }

    // An alias, a full name or a provider's id (an ARN), safe as a plain YAML value.
    [GeneratedRegex(@"\A[A-Za-z0-9]([A-Za-z0-9._:/@\[\]-]*[A-Za-z0-9\]])?\z")]
    private static partial Regex ModelName();
}
