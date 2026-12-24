using System.Text;
using System.Text.RegularExpressions;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory register [--workspace DIR | --yes] [--footprint F] [--name ID] [--prefix SHORT] [--description TEXT] [--tracker TOOL [--tracker-project HOST/PATH]] [--no-map] &lt;repo&gt;`:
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
/// Every repo gets a board of its own, in targets/&lt;id&gt;/ or at full in the repo, whose task prefix is its short
/// (<see cref="Shorts"/>, --prefix). For a registered repo that has none, --prefix makes the board and nothing else.
///
/// With only --name (and --workspace), the name of a repo already registered records the folder as its checkout on
/// this machine: <see cref="RecordAgain"/>.
///
/// --no-map sets up no map and writes `map: none` in the repo doc; at none the repo is then untouched.
///
/// --tracker names the team's issue tracker, when it has one that owns status (decision-1).
///
/// --all registers the repos a person picks from a folder: <see cref="RegisterFolder"/>.
/// </summary>
public static partial class RegisterCommand
{
    const string Usage = "register: usage: factory register [--workspace DIR | --yes] [--footprint none|specs|full] [--name ID] [--prefix SHORT] [--description TEXT] [--tracker TOOL [--tracker-project HOST/PATH]] [--no-map] <repo>\n       factory register --all <folder> [--workspace DIR] [--yes] [--no-map]";

    public static int Run(string[] args, string cwd, Output output, TextReader input)
    {
        string? workspace = null, repo = null, name = null, prefix = null, description = null, tracker = null, project = null;
        string? givenFootprint = null;
        var yes = false;
        var noMap = false;
        var all = false;
        for (var i = 0; i < args.Length; i++)
        {
            string Value() => i + 1 < args.Length ? args[++i] : throw new FactoryException($"register: {args[i]} needs a value");
            switch (args[i])
            {
                case "--workspace": workspace = Value(); break;
                case "--footprint": givenFootprint = Value(); break;
                case "--name": name = Value(); break;
                case "--prefix": prefix = Value(); break;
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
        var footprint = givenFootprint ?? "none";
        if (all)
        {
            if (footprint != "none" || (name ?? prefix ?? description ?? tracker ?? project) is not null)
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
        if (id == ItemOwners.GlobalLabel)
            throw new FactoryException($"register: the name {id} is reserved: it marks work that belongs to no repo; pass --name");
        var here = new Repos.GitRepo(repo, Repos.OriginUrl(repo));
        var url = here.Url ?? "";
        var plain = (givenFootprint ?? description ?? tracker ?? project) is null && !noMap;
        if (name is not null && prefix is null && plain && RecordAgain(here, id, workspace is null ? null : Workspace.Resolve("register", workspace, cwd), output)) return 0;
        if (prefix is not null && plain && AddBoard(here, name, prefix, workspace is null ? null : Workspace.Resolve("register", workspace, cwd), output)) return 0;

        var toolkit = Toolkit.Locate();
        var templates = Path.Combine(toolkit.Dir, "templates");
        var team = TeamTracker.Of(templates, tracker, project ?? Repos.HostPath(url), "register");
        if (team is null && project is not null) throw new FactoryException("register: --tracker-project needs --tracker <tool>");
        if (team is not null && footprint == "full")
            throw new FactoryException($"register: at footprint full the repo's own backlog/ owns status; for {team.Tool}, register at none or specs");
        var ws = workspace is not null ? Workspace.Resolve("register", workspace, cwd) : Choose(title, yes, output, input);
        if (IsUnder(repo, ws) || IsUnder(ws, repo))
            throw new FactoryException("register: the repo and the workspace must not contain each other");

        var layout = new FootprintLayout(templates,
            new RegisteredRepo(id, title, ws, repo, team) { Url = url, Description = description, NoMap = noMap }, footprint);

        // A repo is registered in exactly one workspace (conventions §2.2).
        var docRel = layout.RepoDocRel;
        var listed = Machine.Workspaces().Append(ws).Distinct().ToList();
        if (Repos.GainedOrigin(here, listed) is { } old)
            throw new FactoryException($"register: {repo} is already registered in {old.Workspace} ({DocRel(old)}), before it had an origin; {Repos.SetResource(old, url)}");
        if (Repos.Registered(ws).FirstOrDefault(d => d.Id == id) is { } taken)
            throw new FactoryException($"register: {id} is already registered in {ws} ({docRel}){(WhyNot(here, ws, taken) is null ? RecordWith(id) : "")}");
        if (Repos.Find(here, listed) is { } reg)
            throw new FactoryException($"register: {here.Url ?? repo} is already registered in {reg.Workspace} ({DocRel(reg)}){(here.Url is null ? "" : RecordWith(reg.Id))}");
        string RecordWith(string known) => $"; if this is it, record where it is on this machine: factory register {repo} --name {known}";
        var target = layout.SpecsDir;
        if (layout.Store is not null && Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any())
            throw new FactoryException($"register: {layout.Store} exists and is not empty");

        var openspec = Machine.Tool(toolkit, "openspec");
        if (openspec is null && !(footprint != "none" && Directory.Exists(Path.Combine(repo, "openspec"))))
            throw new FactoryException($"register: openspec is not installed; run: factory install");
        var backlog = Machine.Tool(toolkit, "backlog");
        // A board that is there keeps its prefix: the IDs on it have it.
        var hasBoard = Directory.Exists(Path.Combine(layout.BoardDir, "backlog"));
        if (hasBoard && prefix is not null && !prefix.Equals(Shorts.Of(layout.BoardDir), StringComparison.OrdinalIgnoreCase))
            throw new FactoryException($"register: {Path.Combine(layout.BoardDir, "backlog")} is there already and keeps its prefix {Shorts.Of(layout.BoardDir).ToUpperInvariant()}; leave --prefix out");
        if (!hasBoard && backlog is null) throw new FactoryException($"register: backlog is not installed; run: factory install");
        var shortId = hasBoard ? Shorts.Of(layout.BoardDir).ToUpperInvariant() : Shorts.For("register", ws, id, name ?? title, prefix);

        output.Say($"Registering {title} as {id} in {ws} (footprint {footprint})");
        if (team is not null) output.Say($"Issue tracker: {team.Tool}, issues in {team.Project} (--tracker-project names another)");

        if (layout.Store is { } store)
        {
            // OpenSpec sets a store up only in a new or empty folder, so this goes first.
            var (code, outText) = Machine.Run(openspec!, ws, "store", "setup", id, "--path", target, "--no-init-git");
            if (code != 0) throw new FactoryException($"register: openspec store setup failed\n{outText}");
            output.Ok($"OpenSpec store {id} in {store}/ (registered on this machine)");
            AddStore(Path.Combine(ws, Workspace.ConfigFile), id, store);
            output.Ok($"factory.yml lists store {id}");
            Board();
            WriteNew(layout.Glossary(), output);
            // The agents/ docs follow the templates (factory refresh), so their renders are recorded.
            var written = layout.AgentDocs().Where(f => WriteNew(f, output)).Select(f => (f.Rel, f.Text)).ToList();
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
            WriteNew(layout.Glossary(), output);
            Board();
            foreach (var file in layout.AgentDocs()) WriteNew(file, output);
        }
        Machine.RecordCheckout(ws, id, repo);
        if (noMap) output.Ok($"map: left out (--no-map); to get one later, run: factory map {id}");
        else SetUpMap(toolkit, layout, output);

        if (layout.Description.Length > 120) throw new FactoryException("register: --description must be at most 120 characters");
        WriteNew(layout.RepoDoc(), output);
        if (url.Length == 0) output.Warn($"no origin remote, so the repo is found only where this machine recorded it: after moving the folder, run: factory register <path> --name {id}; once it has an origin, set resource: in {docRel}");
        if (IndexCommand.Run(["--workspace", ws], cwd, output) != 0) throw new FactoryException("register: factory index failed");

        output.Say("");
        output.Say($"Done. Review and commit the workspace:  git -C {ws} add -A && git -C {ws} commit -m 'Register {id}'");
        if (footprint != "none")
            output.Say($"The product repo's new files are not committed: send them through the team's normal review.");
        return 0;

        // Before the agents/ docs: the tracker doc has the board's task prefix.
        void Board()
        {
            if (hasBoard) output.Ok($"{BoardRel(layout)} already there, kept (task IDs {shortId}-1, -2, ...)");
            else MakeBoard("register", backlog!, layout, shortId, output);
        }
    }

    /// <summary>Makes the repo's board where <paramref name="layout"/> has it, with <paramref name="shortId"/> as its task prefix.</summary>
    internal static void MakeBoard(string command, string backlog, FootprintLayout layout, string shortId, Output output)
    {
        Directory.CreateDirectory(layout.BoardDir);
        var (code, outText) = InitBoard(backlog, layout.BoardDir, layout.Repo.Title, shortId.ToLowerInvariant());
        if (code != 0) throw new FactoryException($"{command}: backlog init failed\n{outText}");
        output.Ok($"{BoardRel(layout)} (task IDs {shortId}-1, -2, ...)");
    }

    static string BoardRel(FootprintLayout layout) => layout.Footprint == "full" ? "product repo: backlog/" : $"targets/{layout.Repo.Id}/backlog/";

    /// <summary>Makes a board with the task prefix <paramref name="prefix"/>, and nothing but backlog/.</summary>
    internal static (int Code, string Output) InitBoard(string backlog, string dir, string title, string prefix) =>
        Machine.Run(backlog, dir, "init", title, "--defaults", "--integration-mode", "none", "--auto-open-browser", "false", "--include-remote", "false", "--task-prefix", prefix);

    /// <summary>
    /// Makes the board that the registered repo <paramref name="here"/> lacks, with the short <paramref name="prefix"/>, and
    /// changes nothing else. False when no workspace, or not <paramref name="given"/>, registers the repo.
    /// </summary>
    static bool AddBoard(Repos.GitRepo here, string? name, string prefix, string? given, Output output)
    {
        if (Repos.Find(here, given is null ? Machine.Workspaces() : [given]) is not { } reg || (name is not null && name != reg.Id)) return false;
        var toolkit = Toolkit.Locate();
        var templates = Path.Combine(toolkit.Dir, "templates");
        var layout = new FootprintLayout(templates, RegisteredRepo.OfDoc(templates, reg.Workspace, reg.Id, here.Top), Repos.Registered(reg.Workspace).First(r => r.Id == reg.Id).Footprint);
        if (Directory.Exists(Path.Combine(layout.BoardDir, "backlog")))
            throw new FactoryException($"register: {reg.Id} is registered in {reg.Workspace} and has a board, {Path.Combine(layout.BoardDir, "backlog")}, which keeps its prefix {Shorts.Of(layout.BoardDir).ToUpperInvariant()}");
        var backlog = Machine.Tool(toolkit, "backlog") ?? throw new FactoryException("register: backlog is not installed; run: factory install");
        var shortId = Shorts.For("register", reg.Workspace, reg.Id, layout.Repo.Title, prefix);
        output.Say($"{reg.Id} is registered in {reg.Workspace} and has no board of its own");
        MakeBoard("register", backlog, layout, shortId, output);
        return true;
    }

    /// <summary>
    /// The repo's groma map, set up and scanned when groma is installed; skipped, and said, when it is not.
    /// At footprint none this makes the only changes in the product repo: the exclude entry and the .groma link.
    /// </summary>
    static void SetUpMap(Toolkit toolkit, FootprintLayout layout, Output output)
    {
        var (id, title, _, checkout, _) = layout.Repo;
        var (footprint, repo) = (layout.Footprint, checkout!);
        if (footprint == "none")
            output.Ok(AddExclude(repo, GromaMap.Link) ? "product repo: .groma added to .git/info/exclude" : "product repo: .groma already in .git/info/exclude");
        var dir = layout.MapDir;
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

    static string DocRel(Repos.Registration reg) => Path.GetRelativePath(reg.Workspace, reg.Doc).Replace('\\', '/');

    /// <summary>
    /// Records <paramref name="here"/> as the checkout of the repo already registered as <paramref name="id"/>, in
    /// <paramref name="given"/> or else any listed workspace, and changes nothing else. False when no repo has that name.
    /// Refused when it may be another project: only the same origin, or none on both sides while nothing is left where
    /// the checkout was recorded, says it is that repo.
    /// </summary>
    static bool RecordAgain(Repos.GitRepo here, string id, string? given, Output output)
    {
        var named = (given is null ? Machine.Workspaces() : [given])
            .SelectMany(ws => Repos.Registered(ws).Where(d => d.Id == id).Select(d => (Workspace: ws, Doc: d))).ToList();
        if (named.Count == 0) return false;
        var refusals = named.Select(n => (n.Workspace, Why: WhyNot(here, n.Workspace, n.Doc))).ToList();
        var fits = refusals.Where(r => r.Why is null).Select(r => r.Workspace).ToList();
        if (fits.Count > 1)
            throw new FactoryException($"register: {id} is registered in {string.Join(" and ", fits)}; name the one you mean with --workspace");
        if (fits.Count == 0)
            throw new FactoryException(string.Join('\n', refusals.Select(r => $"register: {id} is already registered in {r.Workspace} (knowledge/repos/{id}.md), {r.Why}"))
                + "\nto register another repo, give it a name of its own with --name");
        Machine.RecordCheckout(fits[0], id, here.Top);
        output.Ok($"{id}: checkout recorded on this machine: {here.Top} (registered in {fits[0]}, where nothing changed)");
        return true;
    }

    /// <summary>Why <paramref name="here"/> cannot be taken for the registered <paramref name="doc"/>, or null when it can.</summary>
    static string? WhyNot(Repos.GitRepo here, string ws, Repos.RepoDoc doc)
    {
        if (doc.Url.Length > 0)
            return here.Url is null ? $"with the origin {doc.Url}, and {here.Top} has no origin"
                : Repos.NormalizeUrl(here.Url) != Repos.NormalizeUrl(doc.Url) ? $"with the origin {doc.Url}, not {here.Url}" : null;
        if (here.Url is { } url)
            return $"with no origin, and {here.Top} has one; if it is the same repo, set resource: {url} in that doc";
        return Machine.Checkout(ws, doc.Id) is { } path && Repos.HasGit(path) ? $"and its recorded checkout {path} is still there" : null;
    }

    static bool IsUnder(string path, string dir)
    {
        var rel = Path.GetRelativePath(dir, path);
        return rel == "." || !(rel.StartsWith("..") || Path.IsPathRooted(rel));
    }

    /// <summary>A repo name as a kebab-case id: lowercase, other characters runs become '-'.</summary>
    public static string Slug(string name) => NonSlugRegex().Replace(name.ToLowerInvariant(), "-").Trim('-');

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

    /// <summary>Takes a store out of factory.yml's `stores:` list, keeping the rest of the file as written.</summary>
    internal static void RemoveStore(string configPath, string id)
    {
        var lines = File.ReadAllText(configPath).Split('\n').ToList();
        var list = lines.FindIndex(l => l.StartsWith("stores:", StringComparison.Ordinal));
        if (list < 0) return;
        // The list runs to the next line that starts a key; an item from its dash to the next one.
        bool InList(int i) => i < lines.Count && (lines[i].Length == 0 || lines[i][0] is ' ' or '\t' or '-' or '\r');
        bool Dash(int i) => lines[i].TrimStart().StartsWith('-');
        for (var start = list + 1; InList(start); start++)
        {
            if (!Dash(start)) continue;
            var end = start + 1;
            while (InList(end) && !Dash(end) && lines[end].Trim() is { Length: > 0 } l && !l.StartsWith('#')) end++;
            if (!lines[start..end].Any(l => FlatYaml.GetScalar(l.TrimStart(' ', '\t', '-'), "id") == id)) continue;
            lines.RemoveRange(start, end - start);
            break;
        }
        var any = false;
        for (var i = list + 1; InList(i); i++) any |= Dash(i);
        if (!any && !EmptyListRegex().IsMatch(lines[list])) lines[list] = "stores: []" + lines[list]["stores:".Length..];
        File.WriteAllText(configPath, string.Join('\n', lines));
    }

    /// <summary>Takes a line out of the repo's .git/info/exclude.</summary>
    internal static void RemoveExclude(string repo, string entry)
    {
        var (code, rel) = Machine.Run("git", repo, "rev-parse", "--git-path", "info/exclude");
        var path = Path.GetFullPath(rel, repo);
        if (code != 0 || !File.Exists(path)) return;
        var lines = File.ReadAllText(path).Split('\n');
        File.WriteAllText(path, string.Join('\n', lines.Where(l => l.Trim() != entry)));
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
    static bool WriteNew(FootprintFile file, Output output)
    {
        var path = file.FullPath;
        var label = file.InRepo ? "product repo: " + file.Rel : file.Rel;
        if (File.Exists(path))
        {
            output.Ok($"{label} already there, kept");
            return false;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, file.Text, new UTF8Encoding(false));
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
