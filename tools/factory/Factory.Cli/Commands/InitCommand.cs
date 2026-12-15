using System.Text;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory init [--kind K] [--name N] [--prefix P] &lt;folder&gt;`: creates a workspace from the
/// templates and lists it on this machine; an existing workspace is only listed.
/// </summary>
public static class InitCommand
{
    const string Usage = "init: usage: factory init [--kind personal|team|org] [--name NAME] [--prefix LETTERS] <folder>";

    public static int Run(string[] args, string cwd, Output output)
    {
        string? dir = null, name = null, prefix = null;
        var kind = "personal";
        for (var i = 0; i < args.Length; i++)
        {
            string Value() => i + 1 < args.Length ? args[++i] : "";
            switch (args[i])
            {
                case "--kind": kind = Value(); break;
                case "--name": name = Value(); break;
                case "--prefix": prefix = Value(); break;
                case var a when a.StartsWith('-'): throw new FactoryException($"init: unknown option {a}");
                default:
                    if (dir is not null) throw new FactoryException("init: one folder only");
                    dir = args[i];
                    break;
            }
        }
        if (string.IsNullOrEmpty(dir)) throw new FactoryException(Usage);
        var given = dir;
        dir = Path.GetFullPath(dir, cwd);

        // An existing workspace (a clone, or one made by hand) is only listed.
        if (File.Exists(Path.Combine(dir, Workspace.ConfigFile)))
        {
            dir = Paths.Real(dir);
            output.Say($"Workspace {dir} exists; nothing in it changes");
            ListOnMachine(dir, output);
            return 0;
        }

        if (kind is not ("personal" or "team" or "org")) throw new FactoryException("init: --kind must be personal, team or org");
        if (Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any(e => Path.GetFileName(e) != ".git"))
            throw new FactoryException($"init: {given} is not empty and has no factory.yml; give a new or empty folder");
        var toolkit = Toolkit.Locate();
        var rel = toolkit.Release;
        var install = Path.Combine(toolkit.Dir, "tools", "factory", "factory") + " install";
        var backlog = Machine.Tool(toolkit, "backlog") ?? throw new FactoryException($"init: backlog is not installed; run: {install}");
        // The workspace CLAUDE.md points at the release copy, which outlives the checkout.
        var templates = Path.Combine(toolkit.Dir, "templates", "workspace");
        if (!Directory.Exists(Path.Combine(rel.ToolkitCopy, "docs")) || !Directory.Exists(templates))
            throw new FactoryException($"init: this release has no docs or templates; run: {install}");

        try { Directory.CreateDirectory(dir); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { throw new FactoryException($"init: cannot create {dir}"); }
        dir = Paths.Real(dir);
        if (string.IsNullOrEmpty(name)) name = Path.GetFileName(dir);
        if (string.IsNullOrEmpty(prefix)) prefix = DefaultPrefix(name);
        if (prefix.Length == 0 || !prefix.All(char.IsAsciiLetter))
            throw new FactoryException($"init: task prefix must be letters only (found '{prefix}'); pass --prefix");
        if (prefix is "draft" or "doc" or "decision")
            throw new FactoryException($"init: task prefix '{prefix}' is reserved by Backlog.md; pass --prefix");

        output.Say($"Creating {kind} workspace {name} in {dir}");
        if (Directory.Exists(Path.Combine(dir, ".git"))) output.Ok("git repository already there");
        else
        {
            if (Machine.Run("git", dir, "init", "-q", "-b", "main").Code != 0) throw new FactoryException("init: git init failed");
            output.Ok("git init (branch main)");
        }

        // Team and org workspaces are an OpenSpec store themselves: openspec/ holds shared
        // requirements that repos reference. OpenSpec sets a store up only in a git-only
        // folder, so this comes before anything else is written.
        string? store = null;
        if (kind != "personal")
        {
            store = StoreId(name);
            var openspec = Machine.Tool(toolkit, "openspec") ?? throw new FactoryException($"init: openspec is not installed; run: {install}");
            var (code, outText) = Machine.Run(openspec, dir, "store", "setup", store, "--path", dir, "--no-init-git");
            if (code != 0) { Console.Error.Write(outText + "\n"); throw new FactoryException("init: openspec store setup failed"); }
            output.Ok($"OpenSpec store {store} in openspec/");
        }

        var (bcode, bout) = Machine.Run(backlog, dir, "init", name, "--defaults", "--integration-mode", "none",
            "--auto-open-browser", "false", "--include-remote", "false", "--task-prefix", prefix);
        if (bcode != 0) { Console.Error.Write(bout + "\n"); throw new FactoryException("init: backlog init failed"); }
        output.Ok($"backlog init (task IDs {prefix.ToUpperInvariant()}-1, -2, ...)");

        var fill = new Dictionary<string, string>
        {
            ["name"] = name,
            ["kind"] = kind,
            ["toolkit"] = toolkit.Version,
            ["toolkit_dir"] = rel.ToolkitCopy,
            ["release"] = rel.Dir,
        };
        var config = Rendered.Fill(templates, Workspace.ConfigFile, fill);
        if (store is not null) // listed, so doctor registers it on each machine
            config = System.Text.RegularExpressions.Regex.Replace(config, @"(?m)^stores: \[\](.*)$",
                m => $"stores:{m.Groups[1].Value}\n  - id: {store}\n    path: .                       # this workspace's own store");
        Write(Path.Combine(dir, Workspace.ConfigFile), config);
        output.Ok($"factory.yml (kind {kind}, toolkit {toolkit.Version})");
        Write(Path.Combine(dir, "GLOSSARY.md"), Rendered.Fill(templates, "GLOSSARY.md", fill));
        output.Ok("GLOSSARY.md");
        var claude = Rendered.Fill(templates, "CLAUDE.md", fill);
        Write(Path.Combine(dir, "CLAUDE.md"), claude);
        output.Ok("CLAUDE.md");
        // The render's blob is the base `factory refresh` merges local edits against.
        if (!Rendered.Record(dir, [("CLAUDE.md", claude)])) throw new FactoryException("init: cannot write .factory/rendered");
        var folders = new List<string> { "knowledge/ideas", "knowledge/research", "knowledge/questions", "knowledge/repos", "targets" };
        if (store is not null) folders.Add("architecture");
        foreach (var f in folders)
        {
            Directory.CreateDirectory(Path.Combine(dir, f));
            Write(Path.Combine(dir, f, ".gitkeep"), "");
        }
        output.Ok("knowledge/ and targets/ folders");
        if (IndexCommand.Run(["--workspace", dir], dir, output) != 0) throw new FactoryException("init: factory index failed");

        ListOnMachine(dir, output);
        output.Say("");
        output.Say($"Done. Review and commit it:  git -C {dir} add -A && git -C {dir} commit -m 'Create workspace'");
        output.Say($"Then check it:               factory doctor --workspace {dir}");
        return 0;
    }

    /// <summary>
    /// The Backlog.md task prefix from a workspace name: the initials of a multi-word name
    /// (personal-factory gives pf), else the word itself. Words are runs of ASCII letters.
    /// </summary>
    public static string DefaultPrefix(string name)
    {
        var words = SplitOn(name.ToLowerInvariant(), c => !char.IsAsciiLetterLower(c));
        return words.Count > 1 ? string.Concat(words.Select(w => w[0])) : words.FirstOrDefault() ?? "";
    }

    /// <summary>The OpenSpec store id of a team or org workspace: its name, lowercase, with runs of other characters as one dash.</summary>
    public static string StoreId(string name) =>
        string.Join('-', SplitOn(name.ToLowerInvariant(), c => !(char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c))));

    static List<string> SplitOn(string s, Func<char, bool> separator)
    {
        var words = new List<string>();
        var w = new StringBuilder();
        foreach (var c in s + " ")
        {
            if (!separator(c) && c != ' ') { w.Append(c); continue; }
            if (w.Length > 0) { words.Add(w.ToString()); w.Clear(); }
        }
        return words;
    }

    /// <summary>Appends a workspace to this machine's list unless it is there; the first is the default.</summary>
    static void ListOnMachine(string dir, Output output)
    {
        var file = Machine.WorkspacesFile;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            var lines = File.Exists(file) ? File.ReadAllLines(file) : [];
            if (lines.Contains(dir)) output.Ok($"already in {file}");
            else
            {
                var text = File.Exists(file) ? File.ReadAllText(file) : "";
                File.AppendAllText(file, (text.Length > 0 && !text.EndsWith('\n') ? "\n" : "") + dir + "\n");
                output.Ok($"added to {file}");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { throw new FactoryException($"init: cannot write {file}"); }
        var first = File.ReadLines(file).First();
        output.Say(first == dir ? "        this is the default workspace on this machine" : $"        default workspace stays {first}");
    }

    static void Write(string path, string text)
    {
        try { File.WriteAllText(path, text, Output.Utf8); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { throw new FactoryException($"init: cannot write {path}"); }
    }
}
