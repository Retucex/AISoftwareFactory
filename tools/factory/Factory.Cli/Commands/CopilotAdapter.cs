using System.Text.RegularExpressions;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory adapter copilot [--remove]`: sets up GitHub Copilot CLI (change copilot-adapter,
/// knowledge/research/copilot-cli-adapter.md). It writes the user's settings.json:
///
/// - skillDirectories: the release's factory skills, and each skill the pinned skills repos publish,
///   one by one, without those the lockfile lists under forks:. Not a plugin, as in Claude Code:
///   Copilot runs a plugin's skill only as /plugin:skill, and the skills name each other as /skill;
/// - hooks: the same three `factory hook` commands. Copilot reads a hook's text only as
///   JSON, hence --json, and blocks every edit when a guard cannot run, hence <see cref="GuardCommand"/>.
///
/// Copilot has no user-level setting for read access to the workspace: it asks once per repo.
/// </summary>
static partial class CopilotAdapter
{
    const string GuardMatcher = "Write|Edit";
    const string Fix = "        fix: factory adapter copilot";

    /// <summary>Copilot CLI's user folder: COPILOT_HOME, else ~/.copilot.</summary>
    static string ConfigDir =>
        Environment.GetEnvironmentVariable("COPILOT_HOME") is { Length: > 0 } d ? d : DefaultDir;

    static string DefaultDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".copilot");

    static string SettingsPath => Path.Combine(ConfigDir, "settings.json");

    /// <summary>The settings files that can name a release.</summary>
    internal static IEnumerable<string> SettingsFiles =>
        new[] { SettingsPath, Path.Combine(DefaultDir, "settings.json") }.Distinct(StringComparer.Ordinal);

    internal static int Run(bool remove, Output output)
    {
        var toolkit = Toolkit.Locate();
        var release = Machine.ReleaseDir(toolkit.Version);
        var settings = AdapterCommand.Load(SettingsPath);

        if (remove)
        {
            AdapterCommand.RemoveHooks(settings);
            RemoveSkills(settings);
            AdapterCommand.Save(SettingsPath, settings);
            output.Ok($"removed the factory hooks and skills from {SettingsPath}");
            return 0;
        }

        var exe = AdapterCommand.ReleaseBinary(release);
        if (!File.Exists(exe)) throw new FactoryException($"adapter: toolkit {toolkit.Version} is not installed ({exe} missing); run: factory install");
        output.Say($"Setting up Copilot CLI for toolkit {toolkit.Version} in {SettingsPath}");

        var skills = Skills(toolkit.Lock(), release, output);
        AdapterCommand.RemoveHooks(settings);
        RemoveSkills(settings);
        var dirs = AdapterCommand.Arr(settings, "skillDirectories");
        foreach (var dir in skills) dirs.Add((JsonNode)JsonValue.Create(dir));
        output.Ok($"skills: the factory's ({skills[0]}) and {skills.Count - 1} pinned upstream");

        if (Launcher.Supported && !Launcher.Ready)
            output.Warn($"no launcher at {Launcher.File}: the hooks name this release's folder (factory install writes the launcher; then run this again)");
        var program = Launcher.Ready ? Launcher.File : exe;
        var hooks = AdapterCommand.Obj(settings, "hooks");
        AdapterCommand.Arr(hooks, "SessionStart").Add((JsonNode)AdapterCommand.Group(null, Hook(program, "session-start")));
        AdapterCommand.Arr(hooks, "SessionStart").Add((JsonNode)AdapterCommand.Group(null, Hook(program, "notices")));
        AdapterCommand.Arr(hooks, "PreToolUse").Add((JsonNode)AdapterCommand.Group(GuardMatcher, Hook(program, "guard")));
        output.Ok("SessionStart hooks: a session in a registered repo gets its workspace's instructions and active notices");
        output.Ok($"PreToolUse guard ({GuardMatcher}): refuses new factory files in repos at footprint none");
        if (Machine.Workspaces().Count == 0)
            output.Warn($"no workspace in {Machine.WorkspacesFile} yet: run factory init <folder>");

        AdapterCommand.Save(SettingsPath, settings);
        output.Say("");
        output.Say("Done. New Copilot CLI sessions pick this up. Copilot asks the first time a session reads your");
        output.Say("workspace from another repo; with copilot -p, pass --add-dir <workspace>.");
        output.Say("Run this again after an upgrade.");
        return 0;
    }

    /// <summary>
    /// doctor's checks, once the adapter is set up: the listed skills are this release's, and the
    /// hooks run a program that is there. False when a problem was found.
    /// </summary>
    internal static bool Check(Toolkit toolkit, Output output)
    {
        JsonObject settings;
        try { settings = AdapterCommand.Load(SettingsPath); }
        catch (FactoryException e) { output.Warn(e.Message); return true; }
        var listed = Listed(settings).Where(IsOurs).ToList();
        if (listed.Count == 0 && !AdapterCommand.HasOurHooks(settings)) return true;

        output.Say($"Copilot CLI ({SettingsPath})");
        var ok = true;
        try
        {
            var wanted = Skills(toolkit.Lock(), Machine.ReleaseDir(toolkit.Version), null);
            if (wanted.ToHashSet(StringComparer.Ordinal).SetEquals(listed)) output.Ok($"factory and pinned skills listed from {Machine.ReleaseDir(toolkit.Version)}");
            else
            {
                var odd = listed.Except(wanted).FirstOrDefault();
                output.Bad(odd is null ? $"skill not listed: {wanted.Except(listed).First()}" : $"skill listed that is not one of this release's: {odd}");
                output.Say(Fix);
                ok = false;
            }
        }
        catch (FactoryException e) { output.Bad(e.Message); ok = false; }

        return AdapterCommand.CheckHooks(settings, Fix, output) && ok;
    }

    /// <summary>
    /// The hook that runs `<paramref name="program"/> hook <paramref name="subcommand"/> --json`. The guard passes when
    /// the program is gone: Copilot denies the tool call when a PreToolUse command fails, so a launcher someone
    /// deleted would block every edit on the machine. On Windows Copilot runs a hook's powershell command
    /// (decision-22); elsewhere its command, in a POSIX shell. The output is JSON with non-ASCII escaped, which
    /// PowerShell passes on unchanged.
    /// </summary>
    static JsonObject Hook(string program, string subcommand)
    {
        if (OperatingSystem.IsWindows())
        {
            var q = "'" + program.Replace("'", "''") + "'";
            return new JsonObject
            {
                ["type"] = "command",
                ["powershell"] = subcommand == "guard"
                    ? $"if (Test-Path -LiteralPath {q}) {{ & {q} hook guard --json; exit $LASTEXITCODE }}"
                    : $"& {q} hook {subcommand} --json",
            };
        }
        var p = AdapterCommand.Quote(program);
        return new JsonObject
        {
            ["type"] = "command",
            ["command"] = subcommand == "guard" ? $"test ! -x {p} || {p} hook guard --json" : $"{p} hook {subcommand} --json",
        };
    }

    [GeneratedRegex(@"^(?:if \(Test-Path -LiteralPath '(?:[^']|'')*'\) \{ )?& '((?:[^']|'')*)' hook (session-start|notices|guard) --json(?:; exit \$LASTEXITCODE \})?$", RegexOptions.CultureInvariant)]
    private static partial Regex PowerShellHook();

    /// <summary>The program of a powershell hook command this adapter wrote, or null.</summary>
    internal static string? PowerShellProgram(string command) =>
        PowerShellHook().Match(command) is { Success: true } m && m.Groups[1].Value.Contains("factory", StringComparison.OrdinalIgnoreCase)
            ? m.Groups[1].Value.Replace("''", "'") : null;

    /// <summary>The factory's skills folder, then each published upstream skill that is no forked original.</summary>
    static List<string> Skills(Lockfile lk, string release, Output? output)
    {
        var own = AdapterCommand.FactorySkills(release);
        if (!Directory.Exists(own)) throw new FactoryException($"adapter: factory skills missing from the release ({own}); run: factory install");
        var found = new List<string> { own };
        foreach (var repo in lk.Skills)
        {
            var dir = Path.Combine(release, "skills", repo.Name);
            var published = Published(dir);
            if (published.Count == 0) output?.Warn($"{repo.Name}: publishes no skills, skipped");
            found.AddRange(published.Where(s => !repo.Forks.Contains(Path.GetFileName(s))));
        }
        return found;
    }

    /// <summary>
    /// The folder of each skill a skills repo publishes: those its plugin manifest names, which can be
    /// fewer than it holds. The manifest gives a list of skill folders, or one folder of them.
    /// </summary>
    static List<string> Published(string repo)
    {
        var manifest = Path.Combine(repo, ".claude-plugin", "plugin.json");
        if (!File.Exists(manifest)) return [];
        JsonNode? skills;
        try { skills = JsonNode.Parse(File.ReadAllText(manifest))?["skills"]; }
        catch (JsonException e) { throw new FactoryException($"adapter: cannot read {manifest}: {e.Message}"); }
        string Full(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path, repo));
        IEnumerable<string> folders;
        if (skills is JsonArray list) folders = Texts(list).Select(Full);
        else
        {
            var root = Full(skills is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : "skills");
            folders = Directory.Exists(root) ? Directory.EnumerateDirectories(root).Order(StringComparer.Ordinal) : [];
        }
        return folders.Where(f => File.Exists(Path.Combine(f, "SKILL.md"))).ToList();
    }

    static IEnumerable<string> Texts(JsonArray list) =>
        list.Where(n => n?.GetValueKind() == JsonValueKind.String).Select(n => n!.GetValue<string>());

    static IEnumerable<string> Listed(JsonObject settings) => settings["skillDirectories"] is JsonArray list ? Texts(list) : [];

    /// <summary>True for a folder this adapter listed, from any release: toolkit/skills or skills/ in a release's folder.</summary>
    static bool IsOurs(string dir)
    {
        var rel = Path.GetRelativePath(Machine.DataDir, dir).Replace('\\', '/').Split('/');
        return rel.Length >= 3 && rel[0] != ".." && (rel[1] == "skills" || (rel.Length == 3 && rel[1] == "toolkit" && rel[2] == "skills"));
    }

    static void RemoveSkills(JsonObject settings)
    {
        if (settings["skillDirectories"] is not JsonArray list) return;
        for (var i = list.Count - 1; i >= 0; i--)
            if (list[i] is JsonValue v && v.GetValueKind() == JsonValueKind.String && IsOurs(v.GetValue<string>())) list.RemoveAt(i);
        if (list.Count == 0) settings.Remove("skillDirectories");
    }
}
