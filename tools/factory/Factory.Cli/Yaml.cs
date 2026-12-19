using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Factory.Cli;

/// <summary>
/// A YAML document read with a real parser (YamlDotNet's node model, no reflection),
/// for factory.yml and the lockfile. Reads top-level scalars, maps, and lists of flat maps,
/// whose fields are scalars or lists of scalars.
/// </summary>
public sealed class Yaml
{
    readonly YamlMappingNode root;
    readonly string source;

    Yaml(YamlMappingNode root, string source) => (this.root, this.source) = (root, source);

    /// <summary>Parses <paramref name="text"/>; <paramref name="source"/> names it in errors.</summary>
    public static Yaml Parse(string text, string source)
    {
        var stream = new YamlStream();
        try { stream.Load(new StringReader(text)); }
        catch (YamlException e) { throw new FactoryException($"{source}: not valid YAML: {e.Message}"); }
        if (stream.Documents.Count == 0 || stream.Documents[0].RootNode is not YamlMappingNode map)
            return new Yaml(new YamlMappingNode(), source);
        return new Yaml(map, source);
    }

    public static Yaml Load(string path) => Parse(File.ReadAllText(path), path);

    /// <summary>The top-level scalar <paramref name="key"/>, or null when missing, empty or not a scalar.</summary>
    public string? Scalar(string key) =>
        root.Children.TryGetValue(new YamlScalarNode(key), out var v) && v is YamlScalarNode { Value: { Length: > 0 } s } ? s : null;

    /// <summary>The map under <paramref name="key"/>, or null when missing or empty. Anything else there is an error.</summary>
    public Yaml? Map(string key) =>
        !root.Children.TryGetValue(new YamlScalarNode(key), out var v) || v is YamlScalarNode { Value: null or "" } ? null
            : v is YamlMappingNode map ? new Yaml(map, $"{source}: {key}")
            : throw new FactoryException($"{source}: {key} must be a map");

    /// <summary>Every key of this map, in order, with its value, null when that is empty or not a scalar.</summary>
    public IEnumerable<(string Key, string? Value)> Scalars() =>
        root.Children.Select(c => ((c.Key as YamlScalarNode)?.Value ?? "", c.Value is YamlScalarNode { Value.Length: > 0 } s ? s.Value : null));

    /// <summary>
    /// The items of the top-level list <paramref name="key"/>, each a map of its scalar fields.
    /// A missing or empty list (`[]`) gives none.
    /// </summary>
    public IReadOnlyList<IReadOnlyDictionary<string, string>> Items(string key) =>
        Maps(key).Select(m =>
        {
            var item = new Dictionary<string, string>();
            foreach (var (k, val) in m.Children)
                if (k is YamlScalarNode { Value: { } name } && val is YamlScalarNode { Value: { } s }) item[name] = s;
            return (IReadOnlyDictionary<string, string>)item;
        }).ToList();

    /// <summary>
    /// The list field <paramref name="field"/> of each item of the top-level list
    /// <paramref name="key"/>, in the same order as <see cref="Items"/>. A missing field gives
    /// an empty list; items in it that are not scalars are skipped.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<string>> ItemLists(string key, string field) =>
        Maps(key).Select(m => (IReadOnlyList<string>)(
            m.Children.TryGetValue(new YamlScalarNode(field), out var v) && v is YamlSequenceNode seq
                ? seq.OfType<YamlScalarNode>().Select(s => s.Value).OfType<string>().Where(s => s.Length > 0).ToList()
                : [])).ToList();

    IEnumerable<YamlMappingNode> Maps(string key) =>
        root.Children.TryGetValue(new YamlScalarNode(key), out var v) && v is YamlSequenceNode seq ? seq.OfType<YamlMappingNode>() : [];
}
