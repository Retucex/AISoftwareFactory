using System.Text;

namespace Factory.Cli;

/// <summary>
/// The workspace files the factory renders from its templates and keeps in step with them
/// (`factory refresh`): the workspace CLAUDE.md and, for each repo at footprint none, its
/// targets/&lt;id&gt;/agents/ docs. Glossaries and factory.yml are the owner's from the start.
///
/// <see cref="Manifest"/> records the git blob of each file's last render, one
/// `&lt;blob&gt; &lt;path&gt;` line per file: the base of refresh's three-way merge.
/// </summary>
public static class Rendered
{
    public const string Manifest = ".factory/rendered";

    /// <summary>A template with its {{key}} placeholders filled.</summary>
    public static string Fill(string templates, string file, IReadOnlyDictionary<string, string> fill)
    {
        var path = Path.Combine(templates, file);
        if (!File.Exists(path)) throw new FactoryException($"template missing: {path}; run factory install");
        var text = File.ReadAllText(path);
        foreach (var (k, v) in fill) text = text.Replace("{{" + k + "}}", v);
        return text;
    }

    /// <summary>
    /// The Backlog.md tracker doc, filled in; <paramref name="ws"/> null means the repo's own board.
    /// <paramref name="board"/> is the folder holding that board's backlog/, whose task prefix the IDs use.
    /// </summary>
    public static string Tracker(string templates, string id, string? ws, string board)
    {
        var text = TrackerTemplate(templates, TeamTracker.Backlog);
        // At full the board is the repo's own, so the workspace-only lines go.
        const string workspaceOnly = "When `<workspace>` is not the product repo";
        text = ws is null
            ? string.Join('\n', text.Split('\n').Where(l => !l.Contains(workspaceOnly, StringComparison.Ordinal)))
                .Replace("in `<workspace>`", "in this repo").Replace("that folder: `cd <workspace>` first", "the repo root")
                .Replace("from `<workspace>`", "from the repo root")
            : text.Replace(workspaceOnly + ", its", "Its").Replace("<workspace>", ws);
        return FillBoard(text, id, board);
    }

    /// <summary>
    /// The doc of the team's own tracker, filled in. Its working copies are on the board of workspace
    /// <paramref name="ws"/>, whose path is left out of a doc that is shared (<paramref name="inRepo"/>).
    /// </summary>
    public static string Tracker(string templates, string id, TeamTracker team, string ws, bool inRepo)
    {
        var text = TrackerTemplate(templates, team.Tool);
        text = inRepo
            ? text.Replace("the factory workspace at `<workspace>`", "the factory workspace that registers this repo (without one, use only the issue commands below)")
            : text.Replace("<workspace>", ws);
        return FillBoard(text.Replace("<project>", team.Project), id, ws);
    }

    /// <summary>A tool's tracker template without the comment that says how to fill it in.</summary>
    static string TrackerTemplate(string templates, string tool)
    {
        var text = Fill(templates, TeamTracker.Template(tool), new Dictionary<string, string>());
        var start = text.IndexOf("<!--", StringComparison.Ordinal);
        var end = text.IndexOf("-->", StringComparison.Ordinal);
        return start >= 0 && end > start ? text[..start] + text[(end + 3)..].TrimStart('\n') : text;
    }

    /// <summary>Fills in the repo's label and the task prefix of the board in <paramref name="board"/>.</summary>
    static string FillBoard(string text, string id, string board)
    {
        var prefix = TaskPrefix(board);
        return text.Replace("<repo>", id)
            .Replace("<PREFIX>", prefix.ToUpperInvariant())
            .Replace("<prefix>", prefix.ToLowerInvariant());
    }

    /// <summary>The board's task prefix (backlog/config.yml task_prefix); Backlog.md's default is task.</summary>
    static string TaskPrefix(string board)
    {
        var config = Path.Combine(board, "backlog", "config.yml");
        var prefix = File.Exists(config) ? FlatYaml.GetScalar(File.ReadAllText(config), "task_prefix") : null;
        return string.IsNullOrWhiteSpace(prefix) ? "task" : prefix.Trim();
    }

    /// <summary>
    /// The agents/ docs of repo <paramref name="id"/> at footprint none, as paths relative to the workspace;
    /// <paramref name="team"/> null means its tasks live in Backlog.md.
    /// </summary>
    public static List<(string Rel, string Text)> AgentDocs(string templates, string id, string ws, TeamTracker? team)
    {
        var fill = new Dictionary<string, string> { ["repo"] = id, ["workspace"] = ws };
        var dir = $"targets/{id}/agents/";
        return
        [
            (dir + "issue-tracker.md", team is null ? Tracker(templates, id, ws, ws) : Tracker(templates, id, team, ws, inRepo: false)),
            (dir + "triage-labels.md", Fill(templates, Path.Combine("agents", "triage-labels.md"), fill)),
            (dir + "domain.md", Fill(templates, Path.Combine("agents", "domain-none.md"), fill)),
            (dir + "standards.md", Fill(templates, Path.Combine("agents", "standards.md"), fill)),
        ];
    }

    /// <summary>Every rendered file of workspace <paramref name="ws"/>, as this toolkit renders it now.</summary>
    public static List<(string Rel, string Text)> All(Toolkit toolkit, string ws, Output output)
    {
        var templates = Path.Combine(toolkit.Dir, "templates");
        var kind = Yaml.Load(Path.Combine(ws, Workspace.ConfigFile)).Scalar("kind") ?? "personal";
        var files = new List<(string Rel, string Text)>
        {
            ("CLAUDE.md", Fill(templates, Path.Combine("workspace", "CLAUDE.md"), new Dictionary<string, string>
            {
                ["kind"] = kind,
            })),
        };
        var repos = Path.Combine(ws, "knowledge", "repos");
        if (!Directory.Exists(repos)) return files;
        foreach (var doc in Directory.EnumerateFiles(repos, "*.md").Order(StringComparer.Ordinal))
        {
            if (FlatYaml.GetScalar(File.ReadAllText(doc), "footprint") != "none") continue;
            var id = Path.GetFileNameWithoutExtension(doc);
            if (!Directory.Exists(Path.Combine(ws, "targets", id)))
            {
                output.Warn($"knowledge/repos/{id}.md is at footprint none but targets/{id}/ is missing; skipped");
                continue;
            }
            files.AddRange(AgentDocs(templates, id, ws, TeamTracker.OfRepoDoc(templates, doc)));
        }
        return files;
    }

    /// <summary>The recorded base blob of each rendered file, by path.</summary>
    public static Dictionary<string, string> ReadManifest(string ws)
    {
        var path = Path.Combine(ws, Manifest);
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!File.Exists(path)) return map;
        foreach (var line in File.ReadAllLines(path))
        {
            var space = line.IndexOf(' ');
            if (space > 0) map[line[(space + 1)..].Trim()] = line[..space];
        }
        return map;
    }

    /// <summary>
    /// Stores each text as a git blob in the workspace and records it as that path's base.
    /// False, recording nothing, when the workspace is not a git repository.
    /// </summary>
    public static bool Record(string ws, IEnumerable<(string Rel, string Text)> files)
    {
        var list = files.ToList();
        if (list.Count == 0) return true;
        if (!InGit(ws)) return false;
        var map = ReadManifest(ws);
        foreach (var (rel, text) in list) map[rel] = Blob(ws, text);
        var path = Path.Combine(ws, Manifest);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, string.Concat(map.OrderBy(e => e.Key, StringComparer.Ordinal).Select(e => $"{e.Value} {e.Key}\n")), Output.Utf8);
        return true;
    }

    /// <summary>Whether <paramref name="dir"/> is inside a git working tree.</summary>
    public static bool InGit(string dir) => Machine.Run("git", dir, "rev-parse", "--is-inside-work-tree").Code == 0;

    /// <summary>The text of a blob in the workspace's git store, or null when it is not there.</summary>
    public static string? ReadBlob(string ws, string blob)
    {
        var (code, stdout, _) = Machine.RunSplit("git", ws, "cat-file", "blob", blob);
        return code == 0 ? stdout : null;
    }

    static string Blob(string ws, string text)
    {
        var tmp = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmp, text, new UTF8Encoding(false));
            var (code, outText) = Machine.Run("git", ws, "hash-object", "-w", "--no-filters", "--", tmp);
            if (code != 0) throw new FactoryException($"cannot store a git blob in {ws}: {outText}");
            return outText;
        }
        finally { File.Delete(tmp); }
    }
}
