using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory adapter claude-code|copilot [--remove]`. Copilot CLI is <see cref="CopilotAdapter"/>; this is the Claude Code step
/// (distribution.md §2, §5; decision-5). Once per machine, after `factory install`,
/// it writes the user's Claude Code settings:
///
/// - the factory skills (the release's toolkit/skills/) and each skills repo in
///   the release that is a Claude Code plugin marketplace, as a directory
///   marketplace with its plugins enabled;
/// - a permissions.deny rule Skill(&lt;plugin&gt;:&lt;skill&gt;) for each upstream skill the
///   lockfile lists under forks:, so the model never loads a forked original;
/// - three SessionStart hooks (context, repo list, notices) and a PreToolUse guard that run `factory hook`,
///   through the launcher when it is there, so an upgrade leaves them as they are;
/// - permissions.additionalDirectories with each workspace in the machine list.
///
/// It also writes the model of each tier into the release's skills and subagents (<see cref="Tiers"/>).
///
/// Running it again updates what it wrote, so it follows an upgrade or a new
/// workspace. --remove takes out the hooks, plugins and deny rules; it leaves the
/// additional directories, which may predate the factory.
/// </summary>
public static class AdapterCommand
{
    const string Usage = "adapter: usage: factory adapter claude-code|copilot [--remove]";
    const string GuardMatcher = "Write|Edit|MultiEdit|NotebookEdit";

    public static int Run(string[] args, Output output)
    {
        if (args.Length == 0 || args[0] is not ("claude-code" or "copilot")) throw new FactoryException(Usage);
        var remove = args[1..] switch
        {
            [] => false,
            ["--remove"] => true,
            _ => throw new FactoryException(Usage),
        };

        if (args[0] == "copilot") return CopilotAdapter.Run(remove, output);

        var toolkit = Toolkit.Locate();
        var release = Machine.ReleaseDir(toolkit.Version);
        var settingsPath = Path.Combine(ConfigDir, "settings.json");
        var settings = Load(settingsPath);

        var plugins = Plugins(release, output, quiet: remove);
        RemoveHooks(settings);
        var known = Obj(settings, "extraKnownMarketplaces");
        var enabled = Obj(settings, "enabledPlugins");
        var denials = ForkDenials(toolkit.Lock(), release, plugins);

        var skills = FactorySkills(release);

        if (remove)
        {
            Tiers.Write(skills, Tiers.Read(skills, null));
            foreach (var (market, _, names) in plugins)
            {
                known.Remove(market);
                foreach (var n in names) enabled.Remove($"{n}@{market}");
            }
            if (settings["permissions"] is JsonObject perms && perms["deny"] is JsonArray deny)
            {
                for (var i = deny.Count - 1; i >= 0; i--)
                    if (deny[i] is JsonValue v && v.GetValueKind() == JsonValueKind.String && denials.Contains(v.GetValue<string>()))
                        deny.RemoveAt(i);
                if (deny.Count == 0) perms.Remove("deny");
            }
            Save(settingsPath, settings);
            output.Ok($"removed the factory hooks and skills from {settingsPath}");
            output.Say("The workspaces stay in permissions.additionalDirectories; remove them there if you want.");
            return 0;
        }

        var exe = ReleaseBinary(release);
        if (!File.Exists(exe)) throw new FactoryException($"adapter: toolkit {toolkit.Version} is not installed ({exe} missing); run: factory install");
        var mapping = Tiers.ForMachine(output);
        output.Say($"Setting up Claude Code for toolkit {toolkit.Version} in {settingsPath}");

        foreach (var (market, path, names) in plugins)
        {
            if (known[market] is JsonNode prior && prior["source"]?["path"]?.ToString() is var old && old != path)
                output.Ok($"marketplace {market} was {old ?? "another source"}, now this release's copy");
            known[market] = new JsonObject { ["source"] = new JsonObject { ["source"] = "directory", ["path"] = path } };
            foreach (var n in names) enabled[$"{n}@{market}"] = true;
            var kind = path == skills ? "factory" : "pinned";
            output.Ok($"skills: {string.Join(", ", names.Select(n => $"{n}@{market}"))} ({kind}, {path})");
        }

        ApplyTiers(skills, mapping, output);

        if (denials.Count > 0)
        {
            var deny = Arr(Obj(settings, "permissions"), "deny");
            foreach (var rule in denials)
                if (!deny.Any(d => d?.GetValueKind() == JsonValueKind.String && d.GetValue<string>() == rule))
                    deny.Add((JsonNode)JsonValue.Create(rule));
            output.Ok($"forked originals left out: {string.Join(", ", denials)} (permissions.deny)");
        }

        if (Launcher.Supported && !Launcher.Ready)
            output.Warn($"no launcher at {Launcher.File}: the hooks name this release's folder (factory install writes the launcher; then run this again)");
        var program = Launcher.Ready ? Launcher.File : exe;
        var hooks = Obj(settings, "hooks");
        AddHooks(hooks, GuardMatcher, name => Run(program, name));
        output.Ok("SessionStart hook: gives a session in a registered repo its workspace's instructions");
        output.Ok("SessionStart hook: gives a session in a folder of registered repos the list of them and their checkouts");
        output.Ok("SessionStart hook: gives a session in a registered repo or a workspace its active notices");
        output.Ok($"PreToolUse guard ({GuardMatcher}): refuses new factory files in repos at footprint none");

        var dirs = Arr(Obj(settings, "permissions"), "additionalDirectories");
        var workspaces = Machine.Workspaces();
        foreach (var ws in workspaces)
        {
            if (dirs.Any(d => d?.GetValueKind() == JsonValueKind.String && d.GetValue<string>() == ws)) continue;
            dirs.Add((JsonNode)JsonValue.Create(ws));
        }
        if (workspaces.Count == 0)
            output.Warn($"no workspace in {Machine.WorkspacesFile} yet: run factory init <folder>, then this command again");
        else
            output.Ok($"read access to {workspaces.Count} workspace(s) from {Machine.WorkspacesFile}");

        Save(settingsPath, settings);
        output.Say("");
        output.Say("Done. New Claude Code sessions pick this up; the skills install on the first one.");
        output.Say("Run this again after factory init adds a workspace, or after an upgrade.");
        return 0;
    }

    /// <summary>
    /// doctor's Claude Code checks, once the adapter is set up (its hooks or the factory
    /// marketplace are in the settings): the factory skills are in the release and registered
    /// from it, each listed fork has its deny rule, and an upstream skills plugin installed
    /// outside the factory is named, information only. False when a problem was found.
    /// </summary>
    internal static bool Check(Toolkit toolkit, Output output)
    {
        var release = Machine.ReleaseDir(toolkit.Version);
        var settingsPath = Path.Combine(ConfigDir, "settings.json");
        JsonObject settings;
        try { settings = Load(settingsPath); }
        catch (FactoryException e) { output.Warn(e.Message); return true; }
        var known = settings["extraKnownMarketplaces"] as JsonObject;
        if (!HasOurHooks(settings) && known?[FactoryMarket] is null) return true;

        output.Say($"Claude Code ({settingsPath})");
        var fix = "        fix: factory adapter claude-code";
        var ok = true;
        var own = FactorySkills(release);
        if (Marketplace(own) is null)
        {
            output.Bad($"factory skills missing from the release ({own})");
            output.Say("        fix: factory install, then factory adapter claude-code");
            ok = false;
        }
        else if (known?[FactoryMarket]?["source"]?["path"]?.ToString() is not { } path)
        {
            output.Bad("factory skills not registered");
            output.Say(fix);
            ok = false;
        }
        else if (path != own)
        {
            output.Bad($"factory skills registered from {path}, not this release's {own}");
            output.Say(fix);
            ok = false;
        }
        else if (settings["enabledPlugins"]?[$"{FactoryMarket}@{FactoryMarket}"]?.GetValueKind() != JsonValueKind.True)
        {
            output.Bad($"factory plugin not enabled ({FactoryMarket}@{FactoryMarket})");
            output.Say(fix);
            ok = false;
        }
        else output.Ok($"factory skills registered from {own}");

        if (!CheckTiers(own, output)) ok = false;

        if (!CheckHooks(settings, fix, output)) ok = false;

        var plugins = Plugins(release, output, quiet: true);
        var deny = (settings["permissions"]?["deny"] as JsonArray ?? [])
            .Where(d => d?.GetValueKind() == JsonValueKind.String).Select(d => d!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);
        foreach (var rule in ForkDenials(toolkit.Lock(), release, plugins))
        {
            if (deny.Contains(rule)) output.Ok($"forked original left out: {rule}");
            else { output.Bad($"forked original not left out: no deny rule {rule}"); output.Say(fix); ok = false; }
        }

        // Upstream plugins enabled or installed from a marketplace that is not the factory's copy.
        var ours = plugins.Where(p => p.Market != FactoryMarket)
            .SelectMany(p => p.Plugins.Select(n => (Plugin: n, p.Market))).ToList();
        var keys = new SortedSet<string>(StringComparer.Ordinal);
        if (settings["enabledPlugins"] is JsonObject enabled) keys.UnionWith(enabled.Select(e => e.Key));
        if (InstalledPlugins() is JsonObject installed) keys.UnionWith(installed.Select(e => e.Key));
        foreach (var key in keys)
        {
            var at = key.LastIndexOf('@');
            if (at <= 0) continue;
            var (plugin, market) = (key[..at], key[(at + 1)..]);
            if (ours.Any(o => o.Plugin == plugin) && !ours.Contains((plugin, market)))
                output.Info($"{plugin} is also installed outside the factory, from {market} (left as it is)");
        }
        return ok;
    }

    /// <summary>
    /// doctor's check that the hooks an adapter wrote run a program that is there; false when one does not. A hook this
    /// release writes that is not in the settings, as after an upgrade, is a warning: the others still work.
    /// </summary>
    internal static bool CheckHooks(JsonObject settings, string fix, Output output)
    {
        var ok = true;
        foreach (var hook in Hooks(settings).Select(OurProgram).OfType<string>().Distinct(StringComparer.Ordinal))
        {
            if (!File.Exists(hook)) { output.Bad($"the hooks run {hook}, which does not exist"); output.Say(fix); ok = false; }
            else if (Launcher.Ready && hook != Launcher.File)
            {
                output.Warn($"the hooks run {hook}, not the launcher, so they stay on that release after an upgrade");
                output.Say(fix);
            }
            else output.Ok($"hooks run {hook}");
        }
        var there = Hooks(settings).Select(OurHook).OfType<(string, string Name)>().Select(h => h.Name).ToHashSet(StringComparer.Ordinal);
        if (OurHooks.Where(h => !there.Contains(h.Name)).Select(h => $"factory hook {h.Name}").ToList() is { Count: > 0 } missing)
        {
            output.Warn($"not in the settings, though this release's adapter writes it: {string.Join(", ", missing)}");
            output.Say(fix);
        }
        return ok;
    }

    /// <summary>Writes each tier's model into the release's definitions, and says what each one runs on.</summary>
    static void ApplyTiers(string skills, Tiers.Mapping mapping, Output output)
    {
        var definitions = Tiers.Read(skills, mapping);
        Tiers.Write(skills, definitions);
        if (mapping.From is { } from)
            output.Ok($"model tiers from {from}: {string.Join(", ", mapping.Models.Select(m => $"{m.Key} {m.Value}"))}");
        foreach (var d in definitions)
            switch (d.State)
            {
                case Tiers.State.Applied: output.Ok($"tier {d.Tier}: {d.File} runs on {d.Model}"); break;
                case Tiers.State.InSession: output.Info($"tier {d.Tier}: {d.File} runs in your session, so it stays on the session's model"); break;
                case Tiers.State.Unknown: output.Warn($"{d.File} asks for tier '{d.Tier}', which is none of {string.Join(", ", Tiers.Names)}; it stays on the session's model"); break;
            }
    }

    /// <summary>doctor's check that the release's definitions have the models their tiers map to. False when the mapping cannot be used.</summary>
    static bool CheckTiers(string skills, Output output)
    {
        Tiers.Mapping mapping;
        try { mapping = Tiers.ForMachine(output); }
        catch (FactoryException e) { output.Bad(e.Message); return false; }
        var definitions = Tiers.Read(skills, mapping);
        var behind = definitions.Where(d => d.Text != d.Wanted).Select(d => d.File).ToList();
        if (behind.Count > 0)
        {
            output.Warn($"model tiers not applied: {string.Join(", ", behind)}");
            output.Say("        fix: factory adapter claude-code");
        }
        else if (definitions.Any(d => d.State == Tiers.State.Applied)) output.Ok("model tiers applied");
        return true;
    }

    const string FactoryMarket = "factory";

    /// <summary>The plugins Claude Code has installed (plugins/installed_plugins.json), or null.</summary>
    static JsonObject? InstalledPlugins()
    {
        try
        {
            var file = Path.Combine(ConfigDir, "plugins", "installed_plugins.json");
            return File.Exists(file) ? JsonNode.Parse(File.ReadAllText(file))?["plugins"] as JsonObject : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// Every string in the user-level Claude Code and Copilot CLI files that can name a release's folder: the hooks and
    /// skills this adapter wrote, and the person's own lines. A file that cannot be read adds a doubt.
    /// </summary>
    internal static IEnumerable<(string File, IReadOnlyList<string> Strings)> SettingsTexts(List<string> doubts)
    {
        var home = Path.Combine(Paths.Home, ".claude");
        var files = new[] { ConfigDir, home }.Distinct(StringComparer.Ordinal)
            .SelectMany(dir => new[] { "settings.json", "settings.local.json", Path.Combine("plugins", "known_marketplaces.json") }.Select(name => Path.Combine(dir, name)))
            .Concat(CopilotAdapter.SettingsFiles);
        foreach (var file in files)
        {
            if (Releases.Read(file, doubts) is not { } text || string.IsNullOrWhiteSpace(text)) continue;
            var strings = new List<string>();
            try
            {
                using var doc = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                Strings(doc.RootElement, strings);
            }
            catch (JsonException e)
            {
                doubts.Add($"{file} cannot be read: {e.Message}");
                continue;
            }
            yield return (file, strings);
        }
    }

    static void Strings(JsonElement e, List<string> into)
    {
        if (e.ValueKind == JsonValueKind.String) into.Add(e.GetString()!);
        else if (e.ValueKind == JsonValueKind.Array) foreach (var item in e.EnumerateArray()) Strings(item, into);
        else if (e.ValueKind == JsonValueKind.Object)
            foreach (var p in e.EnumerateObject()) { into.Add(p.Name); Strings(p.Value, into); }
    }

    internal static bool HasOurHooks(JsonObject settings) => Hooks(settings).Any(h => OurProgram(h) is not null);

    /// <summary>Every hook in the settings, ours or not.</summary>
    static IEnumerable<JsonObject> Hooks(JsonObject settings) =>
        (settings["hooks"] as JsonObject ?? []).Select(e => e.Value).OfType<JsonArray>().SelectMany(groups => groups)
            .Select(g => (g as JsonObject)?["hooks"]).OfType<JsonArray>().SelectMany(list => list).OfType<JsonObject>();

    /// <summary>Every hook the adapters write, by its event and its `factory hook` name, in the order they write them.</summary>
    static readonly (string Event, string Name)[] OurHooks =
        [("SessionStart", "session-start"), ("SessionStart", "repos"), ("SessionStart", "notices"), ("PreToolUse", "guard")];

    static bool IsOurName(string? name) => OurHooks.Any(h => h.Name == name);

    /// <summary>Adds each of <see cref="OurHooks"/> to the settings' hooks, in the form <paramref name="hook"/> gives for its name.</summary>
    internal static void AddHooks(JsonObject hooks, string guardMatcher, Func<string, JsonObject> hook)
    {
        foreach (var (evt, name) in OurHooks)
            Arr(hooks, evt).Add((JsonNode)Group(name == "guard" ? guardMatcher : null, hook(name)));
    }

    /// <summary>
    /// The claude-code adapter's hook that runs `<paramref name="program"/> hook <paramref name="subcommand"/>`. On Windows it
    /// is in exec form, program in command and arguments in args, which needs no shell (decision-22): Claude Code runs a
    /// command line in Git Bash, or in PowerShell when Git Bash is missing, where a quoted path is no command.
    /// </summary>
    static JsonObject Run(string program, string subcommand) => OperatingSystem.IsWindows()
        ? new JsonObject { ["type"] = "command", ["command"] = program, ["args"] = new JsonArray("hook", subcommand) }
        : new JsonObject { ["type"] = "command", ["command"] = $"{Quote(program)} hook {subcommand}" };

    /// <summary>
    /// The program a hook an adapter wrote runs, from any release and in any form (a command line, Claude Code's
    /// exec form, Copilot's powershell command), or null for a hook that is not ours.
    /// </summary>
    internal static string? OurProgram(JsonObject hook) => OurHook(hook)?.Program;

    /// <summary>The program and the `factory hook` name of a hook an adapter wrote, as <see cref="OurProgram"/> says, or null.</summary>
    static (string Program, string Name)? OurHook(JsonObject hook)
    {
        static string? Str(JsonNode? n) => n is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null;
        if (hook["args"] is JsonArray args)
            return Str(hook["command"]) is { } exe && exe.Contains("factory", StringComparison.OrdinalIgnoreCase)
                && args.Count is 2 or 3 && Str(args[0]) == "hook" && Str(args[1]) is { } name && IsOurName(name) ? (exe, name) : null;
        if (Str(hook["powershell"]) is { } ps && CopilotAdapter.PowerShellHookOf(ps) is { } own && IsOurName(own.Name)) return own;
        return Str(hook["command"]) is { } command && NameIn(command) is { } called ? (Program(command), called) : null;
    }

    /// <summary>The program of a hook command this adapter wrote: what comes before ` hook `, as <see cref="Quote"/> wrote it.</summary>
    static string Program(string command)
    {
        var program = command[..command.LastIndexOf(" hook ", StringComparison.Ordinal)];
        // Copilot's guard checks first that the program is there: test ! -x <program> || <program> hook guard --json.
        if (program.StartsWith("test ! -x ", StringComparison.Ordinal)) program = program[(program.LastIndexOf(" || ", StringComparison.Ordinal) + 4)..];
        return program is ['"', .., '"'] ? program[1..^1].Replace("\\\"", "\"") : program;
    }

    /// <summary>Claude Code's user config folder: CLAUDE_CONFIG_DIR, else ~/.claude.</summary>
    static string ConfigDir =>
        Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR") is { Length: > 0 } d
            ? d
            : Path.Combine(Paths.Home, ".claude");

    /// <summary>The factory's own skills in a release: the toolkit copy's skills/ folder.</summary>
    internal static string FactorySkills(string release) => Path.Combine(release, "toolkit", "skills");

    /// <summary>The factory binary in a release.</summary>
    internal static string ReleaseBinary(string release) =>
        Path.Combine(release, "toolkit", "tools", "factory", ".build", OperatingSystem.IsWindows() ? "factory.exe" : "factory");

    /// <summary>
    /// The plugin marketplaces in the release: the factory skills, then each skills repo
    /// that is one. Each gives the marketplace name (Claude Code requires it as the
    /// settings key), its folder, and its plugins. Skills repos that are not are
    /// reported and skipped.
    /// </summary>
    static List<(string Market, string Path, string[] Plugins)> Plugins(string release, Output output, bool quiet)
    {
        var found = new List<(string, string, string[])>();
        if (Marketplace(FactorySkills(release)) is { } own) found.Add(own);
        var skills = Path.Combine(release, "skills");
        if (!Directory.Exists(skills))
        {
            if (!quiet) throw new FactoryException($"adapter: no skills in {skills}; run: factory install");
            return found;
        }
        foreach (var dir in Directory.EnumerateDirectories(skills).Where(d => !Path.GetFileName(d).StartsWith('.')).Order(StringComparer.Ordinal))
        {
            if (Marketplace(dir) is { } m) found.Add(m);
            else if (!quiet) output.Warn($"{Path.GetFileName(dir)}: not a Claude Code plugin marketplace, skipped");
        }
        return found;
    }

    /// <summary>The marketplace in a folder, or null when it has no marketplace manifest.</summary>
    static (string, string, string[])? Marketplace(string dir)
    {
        var manifest = Path.Combine(dir, ".claude-plugin", "marketplace.json");
        if (!File.Exists(manifest)) return null;
        var node = JsonNode.Parse(File.ReadAllText(manifest));
        var name = node?["name"]?.GetValue<string>();
        var names = (node?["plugins"] as JsonArray ?? []).Select(p => p?["name"]?.GetValue<string>()).OfType<string>().ToArray();
        if (string.IsNullOrEmpty(name) || names.Length == 0)
            throw new FactoryException($"adapter: {manifest} names no marketplace or plugins");
        return (name, dir, names);
    }

    /// <summary>
    /// The deny rule for each fork the lockfile lists under a skills repo, one per plugin
    /// of that repo's marketplace: Skill(&lt;plugin&gt;:&lt;skill&gt;). Matching by name, it also
    /// covers a copy of the same plugin installed outside the factory.
    /// </summary>
    static List<string> ForkDenials(Lockfile lk, string release, List<(string Market, string Path, string[] Plugins)> plugins)
    {
        var rules = new List<string>();
        foreach (var s in lk.Skills.Where(s => s.Forks.Count > 0))
        {
            var dir = Path.Combine(release, "skills", s.Name);
            foreach (var (_, _, names) in plugins.Where(p => p.Path == dir))
                rules.AddRange(names.SelectMany(n => s.Forks.Select(f => $"Skill({n}:{f})")));
        }
        return rules;
    }

    internal static JsonObject Group(string? matcher, string command) =>
        Group(matcher, new JsonObject { ["type"] = "command", ["command"] = command });

    internal static JsonObject Group(string? matcher, JsonObject hook)
    {
        var group = new JsonObject();
        if (matcher is not null) group["matcher"] = matcher;
        group["hooks"] = new JsonArray(hook);
        return group;
    }

    /// <summary>True for a hook command an adapter wrote, from any release.</summary>
    internal static bool IsOurs(string command) => NameIn(command) is not null;

    /// <summary>The `factory hook` name in a command line an adapter wrote, or null when it is not one.</summary>
    static string? NameIn(string command)
    {
        if (command.EndsWith(" --json", StringComparison.Ordinal)) command = command[..^" --json".Length];
        return command.Contains("factory", StringComparison.Ordinal)
            ? OurHooks.Select(h => h.Name).FirstOrDefault(name => command.EndsWith($" hook {name}", StringComparison.Ordinal)) : null;
    }

    /// <summary>Takes out every hook this adapter wrote; groups left empty go too.</summary>
    internal static void RemoveHooks(JsonObject settings)
    {
        if (settings["hooks"] is not JsonObject hooks) return;
        foreach (var evt in new[] { "SessionStart", "PreToolUse" })
        {
            if (hooks[evt] is not JsonArray groups) continue;
            for (var i = groups.Count - 1; i >= 0; i--)
            {
                if (groups[i]?["hooks"] is not JsonArray list) continue;
                for (var j = list.Count - 1; j >= 0; j--)
                    if (list[j] is JsonObject hook && OurProgram(hook) is not null) list.RemoveAt(j);
                if (list.Count == 0) groups.RemoveAt(i);
            }
            if (groups.Count == 0) hooks.Remove(evt);
        }
        if (hooks.Count == 0) settings.Remove("hooks");
    }

    internal static JsonObject Obj(JsonObject parent, string key)
    {
        if (parent[key] is JsonObject o) return o;
        if (parent[key] is not null) throw new FactoryException($"adapter: settings key {key} is not an object; fix it by hand");
        return (JsonObject)(parent[key] = new JsonObject());
    }

    internal static JsonArray Arr(JsonObject parent, string key)
    {
        if (parent[key] is JsonArray a) return a;
        if (parent[key] is not null) throw new FactoryException($"adapter: settings key {key} is not a list; fix it by hand");
        return (JsonArray)(parent[key] = new JsonArray());
    }

    internal static string Quote(string path) => path.Contains(' ') || path.Contains('"') ? "\"" + path.Replace("\"", "\\\"") + "\"" : path;

    internal static JsonObject Load(string path)
    {
        if (!File.Exists(path)) return [];
        try
        {
            return JsonNode.Parse(File.ReadAllText(path), documentOptions: new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            }) as JsonObject ?? throw new FactoryException($"adapter: {path} is not a JSON object");
        }
        catch (JsonException e)
        {
            throw new FactoryException($"adapter: cannot read {path}: {e.Message}");
        }
    }

    /// <summary>Writes the settings, keeping the previous file as settings.json.factory-backup.</summary>
    internal static void Save(string path, JsonObject settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (File.Exists(path)) File.Copy(path, path + ".factory-backup", overwrite: true);
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            settings.WriteTo(writer);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, Encoding.UTF8.GetString(stream.ToArray()) + "\n", Output.Utf8);
        File.Move(tmp, path, overwrite: true);
    }
}
