using System.Text.Json;
using System.Text.Json.Nodes;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory hook session-start|repos|notices|guard`: the hooks the adapters install (decision-5).
/// The AI tool runs them with the event as JSON on stdin; the field names are Claude Code's,
/// which Copilot CLI also uses. --json is for Copilot CLI, which reads a hook's
/// text only as JSON: the context as {"additionalContext": ...}, a refusal as
/// {"permissionDecision": "deny", "permissionDecisionReason": ...} beside the exit code.
///
/// session-start prints the context of the workspace that registered the
/// session's repo, or that of the repos checked out below its folder, naming its CLAUDE.md instead of
/// printing it when that would pass <see cref="OutputLimit"/>; in any other folder outside a repo it prints
/// a pointer to the workspaces. repos, also run at session start, lists in a folder that holds registered
/// repos those of its workspace with their checkouts, and the other workspaces with repos there. notices, run then too,
/// prints the active notices for that repo, for those repos, or for the workspace the session started in. Each is a
/// hook of its own because Claude Code cuts each hook's output at 10,000 characters, and
/// a long workspace CLAUDE.md must not push a repo or a notice out. guard refuses a Write or Edit that would add a factory file
/// to a repo registered at footprint none (exit 2, reason on stderr), also through a patch. In a repo
/// nobody registered all do nothing, and any error lets the session go on:
/// a hook must never stop work it does not understand.
/// </summary>
public static class HookCommand
{
    /// <summary>Paths, relative to the repo root, that only the factory writes at footprint none.</summary>
    static readonly string[] FactoryDirs = ["openspec/", "backlog/", "groma/", "docs/adr/", "docs/agents/"];
    static readonly string[] FactoryFiles = ["GLOSSARY.md", "CONTEXT.md", "CONTEXT-MAP.md"];

    /// <summary>
    /// The longest hook output Claude Code passes on whole, in characters. It replaces a longer one with a file path
    /// and a short preview, and does not ask the model to read the file (https://code.claude.com/docs/en/hooks).
    /// </summary>
    const int OutputLimit = 10_000;

    /// <summary>What an agent in a repo at footprint none is told; `factory work` prints it too.</summary>
    internal const string FootprintNoneRule =
        "At footprint none, write no factory files (specs, tasks, glossary, ADRs, skill config) in this repo: they go in the workspace. Only .git/info/exclude may change.";

    public static int Run(string[] args, string cwd, Output output, TextReader input, TextWriter error)
    {
        const string Usage = "hook: usage: factory hook session-start|repos|notices|guard [--json]";
        var json = args is [_, "--json"];
        var which = args.Length == 1 || json ? args[0] : throw new FactoryException(Usage);
        if (which is not ("session-start" or "repos" or "notices" or "guard")) throw new FactoryException($"hook: unknown hook {which}");
        try
        {
            using var doc = Parse(input.ReadToEnd());
            var root = doc?.RootElement;
            var dir = Str(root, "cwd") is { Length: > 0 } c && Directory.Exists(c) ? c : cwd;
            switch (which)
            {
                case "session-start": Print(Context(dir), json, output); return 0;
                case "repos": Print(RepoList(dir), json, output); return 0;
                case "notices": Print(NoticesCommand.ForSession(dir), json, output); return 0;
                default: return Guard(root, dir, json, output, error);
            }
        }
        catch (Exception)
        {
            // Whatever it is, such as a line of the machine's lists that is no path: the session goes on.
            return 0;
        }
    }

    static void Print(string text, bool json, Output output)
    {
        if (!json) output.Writer.Write(text);
        else if (text.Length > 0) output.Say(new JsonObject { ["additionalContext"] = text }.ToJsonString());
    }

    /// <summary>What a session in this folder should know. The one place that says which workspace that comes from.</summary>
    static string Context(string dir)
    {
        if (Workspace.Outside(dir) is { } outside)
            return outside.Via == Workspace.Via.Default ? Pointer()
                : WithInstructions($"This folder holds repos registered in the factory workspace {outside.Root}.\n", outside.Root);
        if (Repos.Origin(dir) is not { } origin || Repos.Find(origin.Url) is not { } reg) return "";
        var facts = $"This repo is registered in the factory workspace {reg.Workspace} as {reg.Doc} (footprint: {reg.Footprint}).\n";
        return WithInstructions(reg.Footprint == "none" ? $"{facts}{FootprintNoneRule}\n" : facts, reg.Workspace);
    }

    /// <summary><paramref name="facts"/>, then the workspace's CLAUDE.md: its text when all of it fits, else an instruction to read it.</summary>
    static string WithInstructions(string facts, string ws)
    {
        var path = Path.Combine(ws, "CLAUDE.md");
        if (!File.Exists(path)) return facts;
        var whole = $"{facts}The workspace instructions follow; resolve their relative paths against {ws}.\n\n{File.ReadAllText(path)}";
        return whole.Length <= OutputLimit ? whole
            : $"{facts}Before anything else, read the whole of {path}: it holds the workspace instructions, which are too long to print here. Resolve their relative paths against {ws}.\n";
    }

    /// <summary>
    /// A few lines per listed workspace, for a session that is most likely about something else; "" when none is left
    /// (a listed folder may be gone). Agent-facing: conventions §7.
    /// </summary>
    static string Pointer()
    {
        var workspaces = Machine.Workspaces().Where(w => File.Exists(Path.Combine(w, Workspace.ConfigFile))).ToList();
        if (workspaces.Count == 0) return "";
        return """
            The factory workspaces on this machine hold the rules, tasks and notices of the repos listed here.
            - Before working on one of their tasks, from any folder: run `factory work <task>`.
            - Before other work in one of these repos: read the whole of its workspace's CLAUDE.md and of the repo doc, knowledge/repos/<repo>.md in that workspace, and run `factory notices` in the repo.

            """.ReplaceLineEndings("\n") + string.Concat(workspaces.Select(ws => Named(ws)));
    }

    /// <summary>A workspace, its repos and the command that lists its tasks; with <paramref name="brief"/>, how many repos and where their docs are.</summary>
    static string Named(string ws, bool brief = false)
    {
        var repos = Repos.Registered(ws);
        var ids = brief ? $"{repos.Count}, one doc each in {Path.Combine(ws, "knowledge", "repos")}" : string.Join(", ", repos.Select(r => r.Id).DefaultIfEmpty("none"));
        return $"\nWorkspace {ws}\n  repos: {ids}\n  tasks: `factory next --workspace \"{ws}\"`\n";
    }

    /// <summary>
    /// In a folder that holds registered repos: each repo of its workspace with its footprint and recorded checkout, then
    /// the other workspaces with a checkout below the folder. Else "". Starts no program: it goes by the checkout list.
    /// Past <see cref="OutputLimit"/> it says how many repos it leaves out; those checked out come first. Agent-facing: conventions §7.
    /// </summary>
    static string RepoList(string dir)
    {
        if (Workspace.Outside(dir) is not { Via: Workspace.Via.ReposBelow } found) return "";

        var others = Repos.Below(dir).Select(c => c.Workspace).Distinct(StringComparer.Ordinal).Where(ws => ws != found.Root).ToList();
        var tail = "";
        if (others.Count > 0)
        {
            const string Head = "\nThis folder also holds repos of other workspaces, whose instructions and notices are not loaded. Before working in one of those repos, read the whole of its workspace's CLAUDE.md and of the repo doc, knowledge/repos/<repo>.md in that workspace, and run `factory notices` in the repo.\n";
            tail = Head + string.Concat(others.Select(ws => Named(ws)));
            if (tail.Length > OutputLimit / 2) tail = Head + string.Concat(others.Select(ws => Named(ws, brief: true)));
        }

        var checkouts = Repos.Recorded().Where(c => c.Workspace == found.Root).ToLookup(c => c.Id, c => c.Path);
        var lines = Repos.Registered(found.Root).OrderBy(r => checkouts.Contains(r.Id) ? 0 : 1)
            .Select(r => $"- {r.Id} (footprint: {r.Footprint}): {checkouts[r.Id].FirstOrDefault() ?? "no checkout on this machine"}\n").ToList();
        var docs = Path.Combine(found.Root, "knowledge", "repos");
        var text = $"Repos of the factory workspace {found.Root} and their checkouts. Before working in one, read its repo doc, {Path.Combine(docs, "<repo>.md")}.\n\n";
        string Rest(int left) => $"- and {left} more, one doc each in {docs}\n";
        var room = OutputLimit - text.Length - tail.Length;
        var shown = lines.Count;
        if (lines.Sum(l => l.Length) > room)
        {
            room -= Rest(lines.Count).Length;
            for (shown = 0; shown < lines.Count && lines[shown].Length <= room; shown++) room -= lines[shown].Length;
        }
        return text + string.Concat(lines.Take(shown)) + (shown < lines.Count ? Rest(lines.Count - shown) : "") + tail;
    }

    static int Guard(JsonElement? root, string dir, bool json, Output output, TextWriter error)
    {
        var tool = root is { ValueKind: JsonValueKind.Object } r && r.TryGetProperty("tool_input", out var t) ? t : (JsonElement?)null;
        foreach (var file in EditedFiles(tool))
            if (Refusal(file, dir) is { } why)
            {
                error.Write(why);
                if (json) output.Say(new JsonObject { ["permissionDecision"] = "deny", ["permissionDecisionReason"] = why.TrimEnd() }.ToJsonString());
                return 2;
            }
        return 0;
    }

    /// <summary>The files a tool call writes: its path argument, or those its patch text adds, updates or moves to.</summary>
    static IEnumerable<string> EditedFiles(JsonElement? tool)
    {
        if ((Str(tool, "file_path") ?? Str(tool, "notebook_path") ?? Str(tool, "path")) is { Length: > 0 } file) return [file];
        // Copilot CLI gives a patch as the whole input; the key is for tools that wrap it.
        var patch = tool is { ValueKind: JsonValueKind.String } s ? s.GetString() : Str(tool, "input");
        return (patch ?? "").Split('\n').Select(l => l.TrimEnd('\r'))
            .SelectMany(l => PatchMarks.Where(m => l.StartsWith(m, StringComparison.Ordinal)).Select(m => l[m.Length..].Trim()))
            .Where(f => f.Length > 0);
    }

    static readonly string[] PatchMarks = ["*** Add File: ", "*** Update File: ", "*** Move to: "];

    /// <summary>Why this file may not be written, or null when it may.</summary>
    static string? Refusal(string file, string dir)
    {
        var path = Path.GetFullPath(file, dir);

        // The nearest folder that exists: a new file's folders may not yet.
        var probe = Path.GetDirectoryName(path);
        while (probe is not null && !Directory.Exists(probe)) probe = Path.GetDirectoryName(probe);
        if (probe is null || Repos.Origin(probe) is not { } origin) return null;
        if (Repos.Find(origin.Url) is not { Footprint: "none" } reg) return null;

        // Git gives the top with links resolved; resolve the file's path too, or a repo under a link reads as outside it.
        var rel = Path.GetRelativePath(Paths.Real(origin.Top), Paths.Real(path)).Replace('\\', '/');
        if (rel.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(rel) || !IsFactoryPath(rel)) return null;
        // A file the team already tracks is theirs to edit; only new factory files are refused.
        if (Machine.Run("git", origin.Top, "ls-files", "--error-unmatch", "--", rel).Code == 0) return null;

        return $"factory: {rel} is a factory file, and this repo is registered at footprint none in {reg.Workspace} ({reg.Doc}). " +
            "Write it in that workspace instead (see the repo doc for where), not in the product repo.\n";
    }

    internal static bool IsFactoryPath(string rel) =>
        FactoryFiles.Contains(rel) || FactoryDirs.Any(d => rel.StartsWith(d, StringComparison.Ordinal));

    static JsonDocument? Parse(string text) => string.IsNullOrWhiteSpace(text) ? null : JsonDocument.Parse(text);

    static string? Str(JsonElement? e, string name) =>
        e is { ValueKind: JsonValueKind.Object } o && o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
