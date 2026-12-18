using System.Text.Json;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory hook session-start|notices|guard`: the Claude Code hooks the adapter installs
/// (decision-5). Claude Code runs them with the event as JSON on stdin.
///
/// session-start prints the context of the workspace that registered the
/// session's repo. notices, also run at session start, prints the active notices
/// for that repo, or for the workspace the session started in; it is a hook of
/// its own because Claude Code cuts each hook's output at 10,000 characters, and
/// a long workspace CLAUDE.md must not push a notice out. guard refuses a Write or Edit that would add a factory file
/// to a repo registered at footprint none (exit 2, reason on stderr). In a repo
/// nobody registered all do nothing, and any error lets the session go on:
/// a hook must never stop work it does not understand.
/// </summary>
public static class HookCommand
{
    /// <summary>Paths, relative to the repo root, that only the factory writes at footprint none.</summary>
    static readonly string[] FactoryDirs = ["openspec/", "backlog/", "groma/", "docs/adr/", "docs/agents/"];
    static readonly string[] FactoryFiles = ["GLOSSARY.md", "CONTEXT.md", "CONTEXT-MAP.md"];

    public static int Run(string[] args, string cwd, Output output, TextReader input, TextWriter error)
    {
        var which = args.Length == 1 ? args[0] : throw new FactoryException("hook: usage: factory hook session-start|notices|guard");
        if (which is not ("session-start" or "notices" or "guard")) throw new FactoryException($"hook: unknown hook {which}");
        try
        {
            using var doc = Parse(input.ReadToEnd());
            var root = doc?.RootElement;
            var dir = Str(root, "cwd") is { Length: > 0 } c && Directory.Exists(c) ? c : cwd;
            switch (which)
            {
                case "session-start": return SessionStart(dir, output);
                case "notices": output.Writer.Write(NoticesCommand.ForSession(dir)); return 0;
                default: return Guard(root, dir, error);
            }
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException or FactoryException)
        {
            return 0;
        }
    }

    static int SessionStart(string dir, Output output)
    {
        if (Repos.Origin(dir) is not { } origin || Repos.Find(origin.Url) is not { } reg) return 0;
        var path = Path.Combine(reg.Workspace, "CLAUDE.md");
        var instructions = File.Exists(path) ? File.ReadAllText(path) : null;
        output.Say($"This repo is registered in the factory workspace {reg.Workspace} as {reg.Doc} (footprint: {reg.Footprint}).");
        if (reg.Footprint == "none")
        {
            output.Say("At footprint none, write no factory files (specs, tasks, glossary, ADRs, skill config) in this repo: they go in the workspace. Only .git/info/exclude may change.");
        }
        if (instructions is null) return 0;
        output.Say($"The workspace instructions follow; resolve their relative paths against {reg.Workspace}.");
        output.Say("");
        output.Writer.Write(instructions);
        return 0;
    }

    static int Guard(JsonElement? root, string dir, TextWriter error)
    {
        var tool = root?.TryGetProperty("tool_input", out var t) == true ? t : (JsonElement?)null;
        var file = Str(tool, "file_path") ?? Str(tool, "notebook_path");
        if (string.IsNullOrEmpty(file)) return 0;
        var path = Path.GetFullPath(file, dir);

        // The nearest folder that exists: a new file's folders may not yet.
        var probe = Path.GetDirectoryName(path);
        while (probe is not null && !Directory.Exists(probe)) probe = Path.GetDirectoryName(probe);
        if (probe is null || Repos.Origin(probe) is not { } origin) return 0;
        if (Repos.Find(origin.Url) is not { Footprint: "none" } reg) return 0;

        // Git gives the top with links resolved; resolve the file's path too, or a repo under a link reads as outside it.
        var rel = Path.GetRelativePath(Paths.Real(origin.Top), Paths.Real(path)).Replace('\\', '/');
        if (rel.StartsWith("../", StringComparison.Ordinal) || Path.IsPathRooted(rel) || !IsFactoryPath(rel)) return 0;
        // A file the team already tracks is theirs to edit; only new factory files are refused.
        if (Machine.Run("git", origin.Top, "ls-files", "--error-unmatch", "--", rel).Code == 0) return 0;

        error.Write($"factory: {rel} is a factory file, and this repo is registered at footprint none in {reg.Workspace} ({reg.Doc}). " +
                    "Write it in that workspace instead (see the repo doc for where), not in the product repo.\n");
        return 2;
    }

    internal static bool IsFactoryPath(string rel) =>
        FactoryFiles.Contains(rel) || FactoryDirs.Any(d => rel.StartsWith(d, StringComparison.Ordinal));

    static JsonDocument? Parse(string text) => string.IsNullOrWhiteSpace(text) ? null : JsonDocument.Parse(text);

    static string? Str(JsonElement? e, string name) =>
        e is { ValueKind: JsonValueKind.Object } o && o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
