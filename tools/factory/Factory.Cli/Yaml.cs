using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Factory.Cli;

/// <summary>
/// A YAML document read with a real parser (YamlDotNet's node model, no reflection),
/// for factory.yml and the lockfile. Reads top-level scalars and lists of flat maps,
/// whose fields are scalars or lists of scalars.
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
