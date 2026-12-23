using System.Text;
using System.Text.RegularExpressions;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory register [--workspace DIR | --yes] [--footprint F] [--name ID] [--description TEXT] [--tracker TOOL [--tracker-project HOST/PATH]] [--no-map] &lt;repo&gt;`:
/// add a product repo to a workspace (conventions §2.3). Without --workspace it
/// lists this machine's workspaces and asks which one, suggesting the default
/// (the first in the machine list); --yes takes the default without asking.
///
/// footprint none (the default) writes only in the workspace: the OpenSpec
/// store targets/&lt;id&gt;/, its entry in factory.yml, knowledge/repos/&lt;id&gt;.md,
/// targets/&lt;id&gt;/GLOSSARY.md, agents/ docs and groma map; in the product repo
/// only .git/info/exclude and the .groma symlink it lists change. specs and full write the repo doc in the
/// workspace and the factory files in the repo, uncommitted, for the team's PR.
///
/// --no-map sets up no map and writes `map: none` in the repo doc; at none the repo is then untouched.
///
/// --tracker names the team's issue tracker, when it has one that owns status (decision-1).
///
/// --all registers the repos a person picks from a folder: <see cref="RegisterFolder"/>.
/// </summary>
public static partial class RegisterCommand
{
    const string Usage = "register: usage: factory register [--workspace DIR | --yes] [--footprint none|specs|full] [--name ID] [--description TEXT] [--tracker TOOL [--tracker-project HOST/PATH]] [--no-map] <repo>\n       factory register --all <folder> [--workspace DIR] [--yes] [--no-map]";

    public static int Run(string[] args, string cwd, Output output, TextReader input)
    {
        string? workspace = null, repo = null, name = null, description = null, tracker = null, project = null;
        var footprint = "none";
        var yes = false;
        var noMap = false;
        var all = false;
        for (var i = 0; i < args.Length; i++)
        {
            string Value() => i + 1 < args.Length ? args[++i] : throw new FactoryException($"register: {args[i]} needs a value");
            switch (args[i])
            {
                case "--workspace": workspace = Value(); break;
                case "--footprint": footprint = Value(); break;
                case "--name": name = Value(); break;
                case "--description": description = Value(); break;
                case "--tracker": tracker = Value(); break;
                case "--tracker-project": project = Value(); break;
                case "--yes": yes = true; break;
                case "--no-map": noMap = true; break;
                case "--all": all = true; break;
                case var a when a.StartsWith('-'): throw new FactoryException($"register: unknown option {a}");
                default:
                    if (repo is not null) throw new FactoryException(all ? "register: --all takes one folder" : "register: one repo only");
                    repo = args[i];
                    break;
            }
        }
        if (repo is null) throw new FactoryException(Usage);
        if (all)
        {
            if (footprint != "none" || (name ?? description ?? tracker ?? project) is not null)
                throw new FactoryException("register: --all registers at none and takes only --workspace, --yes and --no-map; register a repo that needs more by itself");
            return RegisterFolder.Run(repo, workspace, yes, noMap, cwd, output, input);
        }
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
        var templates = Path.Combine(toolkit.Dir, "templates");
        var team = TeamTracker.Of(templates, tracker, project ?? Repos.HostPath(url), "register");
        if (team is null && project is not null) throw new FactoryException("register: --tracker-project needs --tracker <tool>");
        if (team is not null && footprint == "full")
            throw new FactoryException($"register: at footprint full the repo's own backlog/ owns status; for {team.Tool}, register at none or specs");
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
        if (team is not null) output.Say($"Issue tracker: {team.Tool}, issues in {team.Project} (--tracker-project names another)");

        if (footprint == "none")
        {
            // OpenSpec sets a store up only in a new or empty folder, so this goes first.
            var (code, outText) = Machine.Run(openspec!, ws, "store", "setup", id, "--path", target, "--no-init-git");
            if (code != 0) throw new FactoryException($"register: openspec store setup failed\n{outText}");
            output.Ok($"OpenSpec store {id} in targets/{id}/ (registered on this machine)");
            AddStore(Path.Combine(ws, Workspace.ConfigFile), id, $"targets/{id}");
            output.Ok($"factory.yml lists store {id}");
            WriteNew(Path.Combine(target, "GLOSSARY.md"), Render(templates, "repo-glossary.md", fill), output, $"targets/{id}/GLOSSARY.md");
            // The agents/ docs follow the templates (factory refresh), so their renders are recorded.
            var written = Rendered.AgentDocs(templates, id, ws, team)
                .Where(f => WriteNew(Path.Combine(ws, f.Rel), f.Text, output, f.Rel)).ToList();
            if (!Rendered.Record(ws, written))
                output.Warn("the workspace is not a git repository: factory refresh will not be able to merge edits to these docs");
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
                WriteNew(Path.Combine(agents, "issue-tracker.md"), Rendered.Tracker(templates, id, null, repo), output, "product repo: docs/agents/issue-tracker.md");
            }
            if (team is not null)
                WriteNew(Path.Combine(agents, "issue-tracker.md"), Rendered.Tracker(templates, id, team, ws, inRepo: true), output, "product repo: docs/agents/issue-tracker.md");
            WriteAgents(templates, agents, footprint, fill, output);
        }
        Machine.RecordCheckout(ws, id, repo);
        if (noMap) output.Ok($"map: left out (--no-map); to get one later, run: factory map {id}");
        else SetUpMap(toolkit, ws, id, title, footprint, repo, output);

        WriteNew(Path.Combine(ws, docRel), RepoDoc(templates, title, id, url, footprint, description, team, noMap), output, docRel);
        if (url.Length == 0) output.Warn($"no origin remote: set resource: in {docRel} once the repo has one (sessions find the workspace by it)");
        if (IndexCommand.Run(["--workspace", ws], cwd, output) != 0) throw new FactoryException("register: factory index failed");

        output.Say("");
        output.Say($"Done. Review and commit the workspace:  git -C {ws} add -A && git -C {ws} commit -m 'Register {id}'");
        if (footprint != "none")
            output.Say($"The product repo's new files are not committed: send them through the team's normal review.");
        return 0;
    }

    /// <summary>
    /// The repo's groma map, set up and scanned when groma is installed; skipped, and said, when it is not.
    /// At footprint none this makes the only changes in the product repo: the exclude entry and the .groma link.
    /// </summary>
    static void SetUpMap(Toolkit toolkit, string ws, string id, string title, string footprint, string repo, Output output)
    {
        if (footprint == "none")
            output.Ok(AddExclude(repo, GromaMap.Link) ? "product repo: .groma added to .git/info/exclude" : "product repo: .groma already in .git/info/exclude");
        var dir = GromaMap.DirFor(ws, id, footprint, repo);
        if (Machine.Tool(toolkit, "groma") is not { } groma)
        {
            output.Warn($"map: groma is not installed, so the repo has no map; once it is (factory install), run: factory map {id}");
            return;
        }
        if (GromaMap.Exists(dir))
        {
            output.Ok($"map: {(footprint == "none" ? dir : "groma/ in the repo")} already there, kept; factory map {id} rescans it");
            return;
        }
        if (!new GromaMap(groma, repo, dir, footprint == "none", toolkit.Lock().Scanners, output).SetUp(title, boardInRepo: footprint == "full"))
            output.Warn($"map: not set up; fix the above, then run: factory map {id}");
    }

    /// <summary>Lists the machine's workspaces and asks which one; the default is the first.</summary>
    internal static string Choose(string title, bool yes, Output output, TextReader input)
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

    static string Render(string templates, string file, Dictionary<string, string> fill) => Rendered.Fill(templates, file, fill);

    /// <summary>The skills' docs in the product repo (footprint specs and full), for the team to keep.</summary>
    static void WriteAgents(string templates, string agents, string footprint, Dictionary<string, string> fill, Output output)
    {
        foreach (var (file, template) in new[] { ("triage-labels.md", "triage-labels.md"), ("domain.md", $"domain-{footprint}.md"), ("standards.md", "standards.md") })
            WriteNew(Path.Combine(agents, file), Render(templates, Path.Combine("agents", template), fill), output, "product repo: docs/agents/" + file);
    }

    static string RepoDoc(string templates, string title, string id, string url, string footprint, string? description, TeamTracker? team, bool noMap)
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
                "map:" => noMap ? "map: none" : "",
                "tracker:" => team is null ? "" : $"tracker: {team.Tool}",
                "tracker_project:" => team is null ? "" : $"tracker_project: {team.Project}",
                var l => l,
            };
        }
        var tasks = team is null
            ? $"tasks are in this workspace's `backlog/`, labelled `{id}`"
            : $"the team's issue tracker (`{team.Tool}`, `{team.Project}`) owns the status of its work, and the working copies are in this workspace's `backlog/`, labelled `{id}`";
        var where = footprint == "none"
            ? $"Specs (OpenSpec store `{id}`), glossary and the skills' config are in this workspace's `targets/{id}/`; {tasks}."
            : footprint == "specs"
                ? $"Specs, glossary and the skills' config (`docs/agents/`) are in the repo; {tasks}."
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
    internal static bool AddExclude(string repo, string entry)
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

    /// <summary>Writes a new file; an existing one is kept, never overwritten. False when kept.</summary>
    static bool WriteNew(string path, string text, Output output, string label)
    {
        if (File.Exists(path))
        {
            output.Ok($"{label} already there, kept");
            return false;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text, new UTF8Encoding(false));
        output.Ok(label);
        return true;
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugRegex();

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlugRegex();

    [GeneratedRegex(@"^stores:\s*\[\](.*)$")]
    private static partial Regex EmptyListRegex();
}
