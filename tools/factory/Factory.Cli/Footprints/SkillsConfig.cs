using Factory.Cli.Commands;

namespace Factory.Cli.Footprints;

/// <summary>
/// The skills' config in a move: the docs the toolkit writes are written again for the new footprint, so
/// edits to them would be lost, and a person agrees to that first. Whatever else is beside them moves as it is.
/// </summary>
public static class SkillsConfig
{
    /// <summary>The folder of the skills' config in a product repo.</summary>
    public const string RepoDir = "docs/agents/";

    /// <summary>The names of the docs the toolkit writes at either footprint. A playbook.md is not one.</summary>
    public static HashSet<string> Written(Move move) =>
        move.From.AgentDocs().Concat(move.To.AgentDocs()).Select(f => Path.GetFileName(f.Rel)).ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// For a move out of the repo: true when no doc in the repo differs from what the toolkit writes there, or the person lets the edits go.
    /// Without a terminal it throws, naming the files.
    /// </summary>
    public static bool MayDrop(Move move, ProductRepo.Commit latest, Output output, TextReader input)
    {
        var theirs = move.From.AgentDocs().ToDictionary(f => f.Rel, f => f.Text.ReplaceLineEndings("\n"));
        var edited = Written(move).Select(n => RepoDir + n).Where(latest.Files.Contains).Order(StringComparer.Ordinal)
            .Select(rel => (Rel: rel, Mine: move.Product.Text(latest, rel), Ours: theirs.GetValueOrDefault(rel, "")))
            .Where(f => f.Mine != f.Ours).ToList();
        return Ask(edited, "on " + latest.Name, output, input);
    }

    /// <summary>For a move into the repo: the same for the workspace's docs.</summary>
    public static bool MayDrop(Move move, Output output, TextReader input)
    {
        var theirs = move.From.AgentDocs().ToDictionary(f => f.Rel, f => f.Text.ReplaceLineEndings("\n"));
        var edited = Written(move).Select(n => $"{move.From.Store}/agents/{n}").Where(rel => File.Exists(Path.Combine(move.Workspace, rel))).Order(StringComparer.Ordinal)
            .Select(rel => (Rel: rel, Mine: File.ReadAllText(Path.Combine(move.Workspace, rel)).ReplaceLineEndings("\n"), Ours: theirs.GetValueOrDefault(rel, "")))
            .Where(f => f.Mine != f.Ours).ToList();
        return Ask(edited, "in the workspace", output, input);
    }

    static bool Ask(List<(string Rel, string Mine, string Ours)> edited, string where, Output output, TextReader input)
    {
        if (edited.Count == 0) return true;

        const string why = "differ from what this toolkit writes, and the move writes them again";
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            throw new FactoryException($"footprint: these files {where} {why}, so their edits would be lost. "
                + "Run this in a terminal to see the edits and decide. Nothing changed\n" + string.Join('\n', edited.Select(f => "  " + f.Rel)));
        output.Say($"These files {where} {why} (edited, or from another toolkit version). The lines marked - would be lost:");
        foreach (var f in edited) output.Writer.Write("\n" + RefreshCommand.Diff(f.Rel, f.Mine, f.Ours));
        output.Say("");
        output.Writer.Write("Move the repo and drop these edits? [y/N] ");
        var answer = input.ReadLine()?.Trim().ToLowerInvariant();
        output.Say("");
        return answer is "y" or "yes";
    }
}
