using System.Text;
using System.Text.RegularExpressions;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory register [--workspace DIR | --yes] [--footprint F] [--name ID] [--description TEXT] &lt;repo&gt;`:
/// add a product repo to a workspace (conventions §2.3). Without --workspace it
/// lists this machine's workspaces and asks which one, suggesting the default
/// (the first in the machine list); --yes takes the default without asking.
///
/// footprint none (the default) writes only in the workspace: the OpenSpec
/// store targets/&lt;id&gt;/, its entry in factory.yml, knowledge/repos/&lt;id&gt;.md,
/// targets/&lt;id&gt;/GLOSSARY.md and agents/ docs; in the product repo only
/// .git/info/exclude changes. specs and full write the repo doc in the
/// workspace and the factory files in the repo, uncommitted, for the team's PR.
/// </summary>
public static partial class RegisterCommand
{
    const string Usage = "register: usage: factory register [--workspace DIR | --yes] [--footprint none|specs|full] [--name ID] [--description TEXT] <repo>";

    public static int Run(string[] args, string cwd, Output output, TextReader input)
    {
        string? workspace = null, repo = null, name = null, description = null;
        var footprint = "none";
        var yes = false;
        for (var i = 0; i < args.Length; i++)
        {
            string Value() => i + 1 < args.Length ? args[++i] : throw new FactoryException($"register: {args[i]} needs a value");
            switch (args[i])
            {
                case "--workspace": workspace = Value(); break;
                case "--footprint": footprint = Value(); break;
                case "--name": name = Value(); break;
                case "--description": description = Value(); break;
                case "--yes": yes = true; break;
                case var a when a.StartsWith('-'): throw new FactoryException($"register: unknown option {a}");
                default:
                    if (repo is not null) throw new FactoryException("register: one repo only");
                    repo = args[i];
                    break;
            }
        }
        if (repo is null) throw new FactoryException(Usage);
        if (footprint is not ("none" or "specs" or "full"))
            throw new FactoryException($"register: --footprint must be none, specs or full, not {footprint}");

        // The repo: a git working tree that is not a workspace.
        repo = Path.GetFullPath(repo, cwd);
        if (!Directory.Exists(repo)) throw new FactoryException($"register: no such folder: {repo}");
        var (gitCode, top) = Machine.Run("git", repo, "rev-parse", "--show-toplevel");
        if (gitCode != 0) throw new FactoryException($"register: {repo} is not a git repository");
        repo = Path.GetFullPath(top);
        if (File.Exists(Path.Combine(repo, Workspace.ConfigFile)))
            throw new FactoryException($"register: {repo} is a workspace, not a product repo");
        var title = Path.GetFileName(repo);
        var id = name ?? Slug(title);
        if (!SlugRegex().IsMatch(id))
            throw new FactoryException($"register: the name must be lowercase kebab-case (found '{id}'); pass --name");
        var (urlCode, url) = Machine.Run("git", repo, "remote", "get-url", "origin");
        if (urlCode != 0) url = "";

        var toolkit = Toolkit.Locate();
        var ws = workspace is not null ? Workspace.Resolve("register", workspace, cwd) : Choose(title, yes, output, input);
        if (IsUnder(repo, ws) || IsUnder(ws, repo))
            throw new FactoryException("register: the repo and the workspace must not contain each other");

        // A repo is registered in exactly one workspace (conventions §2.2).
        var docRel = $"knowledge/repos/{id}.md";
        if (File.Exists(Path.Combine(ws, docRel))) throw new FactoryException($"register: {id} is already registered in {ws} ({docRel})");
        if (url.Length > 0)
            foreach (var other in Machine.Workspaces().Append(ws).Distinct())
                if (RegisteredAt(other, url) is { } doc)
                    throw new FactoryException($"register: {url} is already registered in {other} ({doc})");
        var target = Path.Combine(ws, "targets", id);
        if (footprint == "none" && Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any())
            throw new FactoryException($"register: targets/{id} exists and is not empty");

        var openspec = Machine.Tool(toolkit, "openspec");
        if (openspec is null && !(footprint != "none" && Directory.Exists(Path.Combine(repo, "openspec"))))
            throw new FactoryException($"register: openspec is not installed; run: factory install");
        var backlog = Machine.Tool(toolkit, "backlog");
        if (footprint == "full" && backlog is null && !Directory.Exists(Path.Combine(repo, "backlog")))
            throw new FactoryException($"register: backlog is not installed; run: factory install");

        output.Say($"Registering {title} as {id} in {ws} (footprint {footprint})");
        var fill = new Dictionary<string, string> { ["repo"] = id, ["title"] = title, ["workspace"] = ws };
        var templates = Path.Combine(toolkit.Dir, "templates");

        if (footprint == "none")
        {
            // OpenSpec sets a store up only in a new or empty folder, so this goes first.
            var (code, outText) = Machine.Run(openspec!, ws, "store", "setup", id, "--path", target, "--no-init-git");
            if (code != 0) throw new FactoryException($"register: openspec store setup failed\n{outText}");
            output.Ok($"OpenSpec store {id} in targets/{id}/ (registered on this machine)");
            AddStore(Path.Combine(ws, Workspace.ConfigFile), id, $"targets/{id}");
            output.Ok($"factory.yml lists store {id}");
            WriteNew(Path.Combine(target, "GLOSSARY.md"), Render(templates, "repo-glossary.md", fill), output, $"targets/{id}/GLOSSARY.md");
            var agents = Path.Combine(target, "agents");
            WriteNew(Path.Combine(agents, "issue-tracker.md"), Tracker(templates, id, ws, ws), output, $"targets/{id}/agents/issue-tracker.md");
            WriteAgents(templates, agents, "domain-none.md", fill, output, $"targets/{id}/agents/");
            if (AddExclude(repo, ".groma")) output.Ok("product repo: .groma added to .git/info/exclude");
            else output.Ok("product repo: .groma already in .git/info/exclude");
        }
        else
        {
            if (Directory.Exists(Path.Combine(repo, "openspec"))) output.Ok("product repo: openspec/ already there");
            else
            {
                var (code, outText) = Machine.Run(openspec!, repo, "init", "--tools", "none", "--no-animation", ".");
                if (code != 0) throw new FactoryException($"register: openspec init failed\n{outText}");
                output.Ok("product repo: openspec/ (openspec init --tools none)");
            }
            WriteNew(Path.Combine(repo, "GLOSSARY.md"), Render(templates, "repo-glossary.md", fill), output, "product repo: GLOSSARY.md");
            var agents = Path.Combine(repo, "docs", "agents");
            if (footprint == "full")
            {
                if (Directory.Exists(Path.Combine(repo, "backlog"))) output.Ok("product repo: backlog/ already there");
                else
                {
                    var (code, outText) = Machine.Run(backlog!, repo, "init", title, "--defaults", "--integration-mode", "none",
                        "--auto-open-browser", "false", "--include-remote", "false");
                    if (code != 0) throw new FactoryException($"register: backlog init failed\n{outText}");
                    output.Ok("product repo: backlog/ (backlog init)");
                }
                WriteNew(Path.Combine(agents, "issue-tracker.md"), Tracker(templates, id, null, repo), output, "product repo: docs/agents/issue-tracker.md");
            }
            WriteAgents(templates, agents, "domain-repo.md", fill, output, "product repo: docs/agents/");
        }

        WriteNew(Path.Combine(ws, docRel), RepoDoc(templates, title, id, url, footprint, description), output, docRel);
        if (url.Length == 0) output.Warn($"no origin remote: set resource: in {docRel} once the repo has one (sessions find the workspace by it)");
        if (IndexCommand.Run(["--workspace", ws], cwd, output) != 0) throw new FactoryException("register: factory index failed");

        output.Say("");
        output.Say($"Done. Review and commit the workspace:  git -C {ws} add -A && git -C {ws} commit -m 'Register {id}'");
        if (footprint != "none")
            output.Say($"The product repo's new files are not committed: send them through the team's normal review.");
        return 0;
    }

    /// <summary>Lists the machine's workspaces and asks which one; the default is the first.</summary>
    static string Choose(string title, bool yes, Output output, TextReader input)
    {
        var list = Machine.Workspaces().Where(w => File.Exists(Path.Combine(w, Workspace.ConfigFile))).ToList();
        if (list.Count == 0)
            throw new FactoryException($"register: no workspace listed on this machine ({Machine.WorkspacesFile}); run factory init <folder>, or pass --workspace");
        if (yes)
        {
            output.Say($"Using the default workspace {list[0]}");
            return list[0];
        }
        output.Say("Workspaces on this machine:");
        for (var i = 0; i < list.Count; i++) output.Say($"  {i + 1}) {list[i]}{(i == 0 ? "  (default)" : "")}");
        output.Say("A repo belongs in the widest workspace that works on it: a team repo may belong in a team workspace.");
        output.Writer.Write($"Register {title} in which workspace? [1] ");
        var answer = input.ReadLine();
        output.Say("");
        if (answer is null) throw new FactoryException("register: no answer; pass --workspace DIR, or --yes for the default");
        answer = answer.Trim();
        if (answer.Length == 0) return list[0];
        if (int.TryParse(answer, out var n) && n >= 1 && n <= list.Count) return list[n - 1];
        throw new FactoryException($"register: no workspace {answer}; answer a number from 1 to {list.Count}");
    }

    /// <summary>The repo doc in <paramref name="ws"/> whose resource is <paramref name="url"/>, or null.</summary>
    static string? RegisteredAt(string ws, string url)
    {
        var dir = Path.Combine(ws, "knowledge", "repos");
        if (!Directory.Exists(dir)) return null;
        foreach (var file in Directory.EnumerateFiles(dir, "*.md"))
            if (FlatYaml.GetScalar(File.ReadAllText(file), "resource") == url)
                return Path.GetRelativePath(ws, file).Replace('\\', '/');
        return null;
    }

    static bool IsUnder(string path, string dir)
    {
        var rel = Path.GetRelativePath(dir, path);
        return rel == "." || !(rel.StartsWith("..") || Path.IsPathRooted(rel));
    }

    /// <summary>A repo name as a kebab-case id: lowercase, other characters runs become '-'.</summary>
    public static string Slug(string name) => NonSlugRegex().Replace(name.ToLowerInvariant(), "-").Trim('-');

    static string Render(string templates, string file, Dictionary<string, string> fill)
    {
        var path = Path.Combine(templates, file);
        if (!File.Exists(path)) throw new FactoryException($"register: template missing: {path}; run factory install");
        var text = File.ReadAllText(path);
        foreach (var (k, v) in fill) text = text.Replace("{{" + k + "}}", v);
        return text;
    }

    /// <summary>
    /// The Backlog.md tracker doc, filled in; <paramref name="ws"/> null means the repo's own board.
    /// <paramref name="board"/> is the folder holding that board's backlog/, whose task prefix the IDs use.
    /// </summary>
    static string Tracker(string templates, string id, string? ws, string board)
    {
        var prefix = TaskPrefix(board);
        var text = Render(templates, Path.Combine("agents", "issue-tracker-backlog.md"), []);
        var start = text.IndexOf("<!--", StringComparison.Ordinal);
        var end = text.IndexOf("-->", StringComparison.Ordinal);
        if (start >= 0 && end > start) text = text[..start] + text[(end + 3)..].TrimStart('\n');
        text = ws is null
            ? text.Replace("in `<workspace>`", "in this repo").Replace("that folder: `cd <workspace>` first", "the repo root")
            : text.Replace("<workspace>", ws);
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

    static void WriteAgents(string templates, string agents, string domain, Dictionary<string, string> fill, Output output, string label)
    {
        WriteNew(Path.Combine(agents, "triage-labels.md"), Render(templates, Path.Combine("agents", "triage-labels.md"), fill), output, label + "triage-labels.md");
        WriteNew(Path.Combine(agents, "domain.md"), Render(templates, Path.Combine("agents", domain), fill), output, label + "domain.md");
        WriteNew(Path.Combine(agents, "standards.md"), Render(templates, Path.Combine("agents", "standards.md"), fill), output, label + "standards.md");
    }

    static string RepoDoc(string templates, string title, string id, string url, string footprint, string? description)
    {
        description ??= $"{title}: product repo, footprint {footprint}.";
        if (description.Length > 120) throw new FactoryException("register: --description must be at most 120 characters");
        var lines = Render(templates, "repo.md", []).Split('\n').ToList();
        var end = lines.IndexOf("---", 1);
        for (var i = 1; i < end; i++)
        {
            lines[i] = lines[i] switch
            {
                "title:" => $"title: {title}",
                "description:" => $"description: {description}",
                "resource:" => url.Length > 0 ? $"resource: {url}" : "resource:",
                "footprint: none" => $"footprint: {footprint}",
                "store:" => footprint == "none" ? $"store: {id}" : "",
                var l => l,
            };
        }
        var where = footprint == "none"
            ? $"Specs (OpenSpec store `{id}`), glossary and the skills' config are in this workspace's `targets/{id}/`; tasks are in this workspace's `backlog/`, labelled `{id}`."
            : footprint == "specs"
                ? $"Specs, glossary and the skills' config (`docs/agents/`) are in the repo; tasks are in this workspace's `backlog/`, labelled `{id}`, or the team's tracker."
                : "Specs, glossary, tasks and the skills' config (`docs/agents/`) are in the repo.";
        var text = string.Join('\n', lines.Where((l, i) => !(i < end && l.Length == 0)));
        return text.Replace("## How to get context\n", $"## How to get context\n\n{where}\n");
    }

    /// <summary>Adds a store to factory.yml's `stores:` list, keeping the rest of the file as written.</summary>
    internal static void AddStore(string configPath, string id, string path)
    {
        var lines = File.ReadAllText(configPath).Replace("\r\n", "\n").TrimEnd('\n').Split('\n').ToList();
        var item = new[] { $"  - id: {id}", $"    path: {path}" };
        var at = lines.FindIndex(l => l.StartsWith("stores:", StringComparison.Ordinal));
        if (at < 0)
        {
            lines.Add("stores:");
            lines.AddRange(item);
        }
        else
        {
            var m = EmptyListRegex().Match(lines[at]);
            if (m.Success) lines[at] = "stores:" + m.Groups[1].Value;
            var last = at;
            while (last + 1 < lines.Count && lines[last + 1].Length > 0 && lines[last + 1][0] is ' ' or '\t' or '-') last++;
            lines.InsertRange(last + 1, item);
        }
        File.WriteAllText(configPath, string.Join('\n', lines) + "\n");
    }

    /// <summary>Adds a line to the repo's .git/info/exclude; false when it is there already.</summary>
    static bool AddExclude(string repo, string entry)
    {
        var (code, rel) = Machine.Run("git", repo, "rev-parse", "--git-path", "info/exclude");
        if (code != 0) throw new FactoryException("register: cannot find .git/info/exclude");
        var path = Path.GetFullPath(rel, repo);
        var text = File.Exists(path) ? File.ReadAllText(path) : "";
        if (text.Split('\n').Any(l => l.Trim() == entry)) return false;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.AppendAllText(path, (text.Length > 0 && !text.EndsWith('\n') ? "\n" : "") + entry + "\n");
        return true;
    }

    /// <summary>Writes a new file; an existing one is kept, never overwritten.</summary>
    static void WriteNew(string path, string text, Output output, string label)
    {
        if (File.Exists(path))
        {
            output.Ok($"{label} already there, kept");
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text, new UTF8Encoding(false));
        output.Ok(label);
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugRegex();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlugRegex();

    [GeneratedRegex(@"^stores:\s*\[\](.*)$")]
    private static partial Regex EmptyListRegex();
}
