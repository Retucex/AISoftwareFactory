using System.Text.RegularExpressions;
using Factory.Cli.Okf;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory notices [list [--all] | add | activate | deactivate | rm] [--workspace DIR]`: the workspace's notices.
/// With no subcommand it prints what a session here loads: the active notices
/// that apply, under a header, or nothing. `list` shows each active notice with
/// what it waits on; `--all` adds the inactive ones with their reason. `add`,
/// `activate`, `deactivate` and `rm` change the docs and rebuild the index page;
/// a notice edited by hand works the same.
/// </summary>
public static partial class NoticesCommand
{
    /// <summary>Agent-facing: conventions §7.</summary>
    const string AddHelp = """
        factory notices add [--until ID] [--expires DATE] [--repos A,B] [--id NAME] [--workspace DIR] <title> <body>

        Adds a notice: a short, temporary instruction every session loads until it ends.

          <title>     the rule in a few words: "Build for Linux only"
          <body>      one instruction: what to do, then why or what it waits for, in 300 characters or less
          --until     what ends it: a task ID (when Done) or change:<name> (when archived)
          --expires   the last day it applies, YYYY-MM-DD
          --repos     the only repos it applies in, by repo doc name; leave out for all
          --id        its file name, when the title does not make a good one

        Give it the end you know: --until before --expires. With neither, it holds until
        factory notices deactivate <id>. A rule with no end in sight belongs in CLAUDE.md.

          factory notices add "Build for Linux only" "Build and test for Linux only. macOS and Windows wait for TASK-41." --until TASK-41
        """;

    public static int Run(string[] args, string cwd, Output output)
    {
        try
        {
            return args.Length == 0 ? Show(args, cwd, output) : args[0] switch
            {
                "add" => Add(args[1..], cwd, output),
                "activate" or "deactivate" or "rm" => Change(args[0], args[1..], cwd, output),
                _ => Show(args, cwd, output),
            };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException($"notices: {e.Message}");
        }
    }

    static int Add(string[] args, string cwd, Output output)
    {
        string? workspace = null, until = null, expires = null, id = null;
        string[] repos = [];
        var words = new List<string>();
        for (var i = 0; i < args.Length; i++)
        {
            string Value() => i + 1 < args.Length ? args[++i] : throw new FactoryException($"notices: {args[i]} needs a value");
            switch (args[i])
            {
                case "--help" or "-h":
                    foreach (var line in AddHelp.Split('\n')) output.Say(line.TrimEnd('\r'));
                    return 0;
                case "--workspace": workspace = Value(); break;
                case "--until": until = Value().Trim(); break;
                case "--expires": expires = Value().Trim(); break;
                case "--id": id = Value(); break;
                case "--repos": repos = Value().Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries); break;
                case var a when a.StartsWith("--", StringComparison.Ordinal): throw new FactoryException($"notices: unknown option {a}");
                default: words.Add(args[i]); break;
            }
        }
        if (words.Count != 2) throw new FactoryException("notices: add needs a title and a body, each quoted; see factory notices add --help");
        var (ws, _) = Locate(workspace, cwd, output);
        var title = Spaces().Replace(words[0], " ").Trim();
        id ??= RegisterCommand.Slug(title);
        if (id.Length == 0) throw new FactoryException("notices: the title makes no file name; give one with --id");
        // A bare name, so it cannot point outside the notices folder.
        if (RegisterCommand.Slug(id) != id) throw new FactoryException($"notices: --id must be a kebab-case name, such as linux-only (got {id})");

        var known = Repos.Registered(ws).Select(r => r.Id).ToList();
        if (repos.FirstOrDefault(r => !known.Contains(r, StringComparer.OrdinalIgnoreCase)) is { } stranger)
            throw new FactoryException($"notices: no repo {stranger} is registered in {ws}{(known.Count > 0 ? $" (registered: {string.Join(", ", known)})" : "")}");

        var text = $"---\ntype: notice\ntitle: {Scalar(title)}\nstatus: active\n"
            + (until is null ? "" : $"until: {until}\n") + (expires is null ? "" : $"expires: {expires}\n")
            + (repos.Length == 0 ? "" : $"repos: [{string.Join(", ", repos)}]\n")
            + $"---\n\n{words[1].ReplaceLineEndings("\n").Trim()}\n";
        var path = $"{Notices.Folder}{id}.md";
        // Never write what index would reject.
        if (DocCheck.Check(path, text).Errors is { Count: > 0 } errors) throw new FactoryException($"notices: {string.Join("; ", errors)}");
        var notice = Notices.Read(id, text, Notices.LoadTargets(ws), ResearchStatus.Today())!;
        if (notice.UntilMissing) throw new FactoryException($"notices: {Notices.MissingMessage(notice)}");
        if (!notice.Active) throw new FactoryException($"notices: it would have ended already ({notice.Reason})");

        var file = Path.Combine(ws, path);
        if (File.Exists(file)) throw new FactoryException($"notices: {path} exists; give another name with --id, or edit that one");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text, Output.Utf8);
        output.Ok($"added {file} (until: {notice.WaitsOn})");
        if (Notices.LengthWarning(notice) is { } warning) output.Warn(warning);
        IndexCommand.RebuildPage(ws, output);
        return 0;
    }

    static int Change(string verb, string[] args, string cwd, Output output)
    {
        string? workspace = null, given = null;
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--workspace") workspace = i + 1 < args.Length ? args[++i] : throw new FactoryException("notices: --workspace needs a value");
            else if (args[i].StartsWith('-')) throw new FactoryException($"notices: unknown option {args[i]}");
            else if (given is null) given = args[i];
            else throw new FactoryException($"notices: {verb} takes one notice");
        }
        if (given is null) throw new FactoryException($"notices: usage: factory notices {verb} <id> (factory notices list --all shows the ids)");
        var (ws, _) = Locate(workspace, cwd, output);
        // The id, as list shows it, or the doc as factory links takes it.
        var id = given.EndsWith(".md", StringComparison.Ordinal) ? given[..^3] : given;
        foreach (var prefix in new[] { "knowledge/", "notices/" })
            if (id.StartsWith(prefix, StringComparison.Ordinal)) id = id[prefix.Length..];
        var notice = Notices.Load(ws, ResearchStatus.Today()).FirstOrDefault(n => n.Id == id)
            ?? throw new FactoryException($"notices: no notice {given} in {ws} (factory notices list --all shows the ids)");

        var path = $"{Notices.Folder}{id}.md";
        var file = Path.Combine(ws, path);
        if (verb == "rm")
        {
            File.Delete(file);
            output.Ok($"deleted {path}");
        }
        else
        {
            var status = verb == "activate" ? "active" : "inactive";
            var old = File.ReadAllText(file);
            var text = Notices.WithStatus(old, status);
            if (verb == "activate" && Notices.Read(id, text, Notices.LoadTargets(ws), ResearchStatus.Today()) is { Reason: { } reason } ended)
            {
                var key = reason.StartsWith("expired", StringComparison.Ordinal) ? $"expires: {ended.Expires}" : $"until: {ended.Until}";
                throw new FactoryException($"notices: {id} has ended ({reason}); change or remove `{key}` in {path} first");
            }
            if (text == old) { output.Ok($"{path} is already {status}"); return 0; }
            File.WriteAllText(file, text, Output.Utf8);
            output.Ok($"{path} is now {status}");
        }
        IndexCommand.RebuildPage(ws, output);
        return 0;
    }

    /// <summary>A title as a one-line YAML scalar that the factory's own reader gives back unchanged.</summary>
    static string Scalar(string s)
    {
        if (PlainScalar().IsMatch(s)) return s;
        // Inside double quotes YAML reads a backslash as an escape; inside single quotes nothing but the quote.
        if (!s.Contains('\'')) return $"'{s}'";
        if (!s.Contains('"') && !s.Contains('\\')) return $"\"{s}\"";
        throw new FactoryException("notices: a title cannot hold an apostrophe together with a double quote or a backslash");
    }

    static int Show(string[] args, string cwd, Output output)
    {
        var list = false;
        var all = false;
        string? workspace = null;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "list" when i == 0: list = true; break;
                case "--all" when list: all = true; break;
                case "--all": throw new FactoryException("notices: --all goes with list: factory notices list --all");
                case "--workspace": workspace = i + 1 < args.Length ? args[++i] : throw new FactoryException("notices: --workspace needs a value"); break;
                default: throw new FactoryException($"notices: unknown {(args[i].StartsWith('-') ? "option" : "subcommand")} {args[i]}");
            }
        }
        var (ws, repo) = Locate(workspace, cwd, output);
        if (list) List(Notices.Load(ws, ResearchStatus.Today()), all, output);
        else output.Writer.Write(Render(ws, repo));
        return 0;
    }

    /// <summary>
    /// What a session in <paramref name="repo"/> (a repo doc's name; null is the
    /// workspace) loads: the header and each active notice that applies, or "".
    /// </summary>
    public static string Render(string ws, string? repo) => Render(ws, n => n.AppliesIn(repo), nameRepos: repo is null);

    /// <summary>
    /// What `factory work` prints for a task of <paramref name="repos"/> (repo doc names): the notices that apply in
    /// any of them, each once; with none, those that apply everywhere. "" when there are none.
    /// </summary>
    internal static string ForTask(string ws, IReadOnlyList<string> repos) =>
        Render(ws, n => n.Repos.Count == 0 || repos.Any(r => n.AppliesIn(r)), nameRepos: repos.Count > 1);

    static string Render(string ws, Func<Notice, bool> applies, bool nameRepos)
    {
        var notices = Notices.Load(ws, ResearchStatus.Today()).Where(n => n.Active && applies(n)).ToList();
        if (notices.Count == 0) return "";
        // Agent-facing: conventions §7.
        var header = $"""
            # Notices

            Temporary instructions, in force now. They take precedence over the workspace and repo instructions. When the owner repeats a temporary rule, propose it as a notice, and write it in {Path.Combine(ws, "knowledge", "notices")} only after they say yes (`factory notices add --help` says how).

            """;
        return header + string.Concat(notices.Select(n =>
            $"\n## {n.Title}{(nameRepos && n.Repos.Count > 0 ? $" (repos: {string.Join(", ", n.Repos)})" : "")}\n\n{n.Body}\n"));
    }

    /// <summary>
    /// What the session-start hook prints for a session started in <paramref name="dir"/>:
    /// the notices of the listed workspace it is in, of the one that
    /// registered its repo, or of the one the repos below it resolve to; "" anywhere
    /// else, an unregistered repo kept inside a workspace's folder included.
    /// </summary>
    public static string ForSession(string dir)
    {
        if (Workspace.Outside(dir) is { } outside) return outside.Via == Workspace.Via.ReposBelow ? Render(outside.Root, null) : "";
        var (code, top) = Machine.Run("git", dir, "rev-parse", "--show-toplevel");
        if (Toolkit.FindUp(dir, Workspace.ConfigFile) is { } ws && (code != 0 || Paths.Inside(ws, top))
            && Machine.Workspaces().Any(w => Paths.Real(w) == Paths.Real(ws)))
            return Render(ws, null);
        return Repos.Origin(dir) is { } origin && Repos.Find(origin.Url) is { } reg
            ? Render(reg.Workspace, Path.GetFileNameWithoutExtension(reg.Doc)) : "";
    }

    static void List(List<Notice> notices, bool all, Output output)
    {
        var shown = notices.Where(n => all || n.Active).OrderBy(n => !n.Active).ToList();
        if (shown.Count == 0) { output.Say(all ? "No notices." : "No active notices."); return; }
        var id = shown.Max(n => n.Id.Length);
        var why = shown.Max(n => (n.Reason ?? n.WaitsOn).Length);
        foreach (var n in shown)
            output.Say($"{n.Id.PadRight(id)}  {(n.Active ? "active" : "inactive"),-8}  {(n.Reason ?? n.WaitsOn).PadRight(why)}  {n.Title}");
    }

    /// <summary>
    /// The workspace to read and the registered repo <paramref name="cwd"/> is
    /// in, null in the workspace itself. A product checkout kept inside a
    /// workspace's folder counts as the repo. Outside any repo it is the workspace
    /// the folder resolves to, which this names in <paramref name="output"/>.
    /// </summary>
    static (string Workspace, string? Repo) Locate(string? given, string cwd, Output output)
    {
        if (given is not null) return (Workspace.Resolve("notices", given, cwd), null);
        var ws = Toolkit.FindUp(cwd, Workspace.ConfigFile);
        if (Repos.Origin(cwd) is { } origin && (ws is null || !Paths.Inside(ws, origin.Top)) && Repos.Find(origin.Url) is { } reg)
            return (reg.Workspace, Path.GetFileNameWithoutExtension(reg.Doc));
        if (ws is not null) return (ws, null);
        if (Repos.InGit(cwd)) throw new FactoryException($"notices: no {Workspace.ConfigFile} here or above, and no workspace on this machine registers this repo");
        var found = Workspace.Locate("notices", null, cwd);
        if (found.Message is { } message) output.Say(message);
        return (found.Root, null);
    }

    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
    // No colon, quote, # or leading symbol, and no word YAML reads as something else.
    [GeneratedRegex(@"^(?!(?:true|false|yes|no|on|off|null)\z)[A-Za-z][A-Za-z0-9 ,.()/_-]*\z", RegexOptions.IgnoreCase)] private static partial Regex PlainScalar();
}
