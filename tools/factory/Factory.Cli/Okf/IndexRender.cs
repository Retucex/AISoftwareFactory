using System.Text;

namespace Factory.Cli.Okf;

/// <summary>Renders knowledge/index.md from sorted index entries.</summary>
public static class IndexRender
{
    /// <summary>The page, without its final newline.</summary>
    public static string Render(IEnumerable<IndexEntry> entries)
    {
        var sb = new StringBuilder();
        sb.Append("# Knowledge index\n\n> [!note] Generated\n")
          .Append("> Rebuilt by `factory index` from each doc's frontmatter. Do not edit by hand.\n");
        string? last = null;
        foreach (var e in entries)
        {
            if (e.Type != last)
            {
                sb.Append($"\n## {Registry.Headings[e.Type]}\n\n| Doc | Status | Description |\n|---|---|---|\n");
                last = e.Type;
            }
            var link = e.Path.StartsWith("knowledge/", StringComparison.Ordinal) ? e.Path["knowledge/".Length..] : "../" + e.Path;
            var id = link.EndsWith(".md", StringComparison.Ordinal) ? link[..^3] : link;
            var title = e.Title == "" ? id : e.Title;
            sb.Append($"| [{Escape(title)}]({link}) | {e.Status} | {Escape(e.Description)} |\n");
        }
        if (last is null) sb.Append("\nNo docs yet.\n");
        return sb.ToString(0, sb.Length - 1);
    }

    static string Escape(string s) => s.Replace("|", "\\|");
}
