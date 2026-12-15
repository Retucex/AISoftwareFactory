using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Factory.Cli;

/// <summary>
/// A YAML document read with a real parser (YamlDotNet's node model, no reflection),
/// for factory.yml and the lockfile. Reads top-level scalars and lists of flat maps.
/// </summary>
public sealed class Yaml
{
    readonly YamlMappingNode root;

    Yaml(YamlMappingNode root) => this.root = root;

    /// <summary>Parses <paramref name="text"/>; <paramref name="source"/> names it in errors.</summary>
    public static Yaml Parse(string text, string source)
    {
        var stream = new YamlStream();
        try { stream.Load(new StringReader(text)); }
        catch (YamlException e) { throw new FactoryException($"{source}: not valid YAML: {e.Message}"); }
        if (stream.Documents.Count == 0 || stream.Documents[0].RootNode is not YamlMappingNode map)
            return new Yaml(new YamlMappingNode());
        return new Yaml(map);
    }

    public static Yaml Load(string path) => Parse(File.ReadAllText(path), path);

    /// <summary>The top-level scalar <paramref name="key"/>, or null when missing, empty or not a scalar.</summary>
    public string? Scalar(string key) =>
        root.Children.TryGetValue(new YamlScalarNode(key), out var v) && v is YamlScalarNode { Value: { Length: > 0 } s } ? s : null;

    /// <summary>
    /// The items of the top-level list <paramref name="key"/>, each a map of its scalar fields.
    /// A missing or empty list (`[]`) gives none.
    /// </summary>
    public IReadOnlyList<IReadOnlyDictionary<string, string>> Items(string key)
    {
        if (!root.Children.TryGetValue(new YamlScalarNode(key), out var v) || v is not YamlSequenceNode seq) return [];
        var items = new List<IReadOnlyDictionary<string, string>>();
        foreach (var node in seq)
        {
            if (node is not YamlMappingNode m) continue;
            var item = new Dictionary<string, string>();
            foreach (var (k, val) in m.Children)
                if (k is YamlScalarNode { Value: { } name } && val is YamlScalarNode { Value: { } s }) item[name] = s;
            items.Add(item);
        }
        return items;
    }
}
