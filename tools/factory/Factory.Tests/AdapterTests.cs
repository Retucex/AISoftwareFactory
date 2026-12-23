using System.Diagnostics;
using System.Text.Json.Nodes;
using Factory.Cli;
using Factory.Cli.Commands;

namespace Factory.Tests;

public class RepoUrlTests
{
    [Theory]
    [InlineData("https://github.com/Acme/TeensyPilot.git", "github.com/acme/teensypilot")]
    [InlineData("git@github.com:Acme/TeensyPilot.git", "github.com/acme/teensypilot")]
    [InlineData("ssh://git@github.com/Acme/TeensyPilot", "github.com/acme/teensypilot")]
    [InlineData("https://github.com/Acme/TeensyPilot/", "github.com/acme/teensypilot")]
    [InlineData("https://github.com/Acme/TeensyPilot.git/", "github.com/acme/teensypilot")]
    public void Ssh_and_https_forms_compare_equal(string url, string normal) =>
        Assert.Equal(normal, Repos.NormalizeUrl(url));

    [Theory]
    [InlineData("openspec/changes/x/proposal.md", true)]
    [InlineData("backlog/tasks/task-1.md", true)]
    [InlineData("docs/adr/0001-x.md", true)]
    [InlineData("docs/agents/domain.md", true)]
    [InlineData("CONTEXT.md", true)]
    [InlineData("GLOSSARY.md", true)]
    [InlineData("src/main.c", false)]
    [InlineData("docs/readme.md", false)]
    [InlineData("lib/GLOSSARY.md", false)]
    public void Factory_paths_are_known(string rel, bool factory) =>
        Assert.Equal(factory, HookCommand.IsFactoryPath(rel));

    [Theory]
    [InlineData("/home/a/.local/share/factory/0.1.1/toolkit/tools/factory/.build/factory hook guard", true)]
    [InlineData("\"/c/My Files/factory/.build/factory.exe\" hook session-start", true)]
    [InlineData("/opt/factory/.build/factory hook notices", true)]
    [InlineData("/opt/factory/.build/factory hook repos", true)]
    [InlineData("/opt/factory/.build/factory hook repos --json", true)]
    [InlineData("my-own-hook.sh", false)]
    [InlineData("/usr/bin/other hook guard", false)]
    public void Only_our_hooks_are_ours(string command, bool ours) =>
        Assert.Equal(ours, AdapterCommand.IsOurs(command));
}

/// <summary>
/// `factory adapter claude-code` and `factory hook` end to end, in a throwaway
/// HOME, release folder (FACTORY_HOME) and workspace, with a real git repo.
/// </summary>
public sealed class AdapterTests : IDisposable
{
    readonly FactoryRun run = new();
    readonly string factoryHome, release, repo, settings;
    const string Url = "https://example.com/acme/TeensyPilot.git";

    public AdapterTests()
    {
        factoryHome = Path.Combine(run.Root, "fh");
        release = Path.Combine(factoryHome, Toolkit.Load(FactoryRun.ToolkitDir).Version);
        settings = Path.Combine(run.Home, ".claude", "settings.json");
        var exe = Path.Combine(release, "toolkit", "tools", "factory", ".build", OperatingSystem.IsWindows() ? "factory.exe" : "factory");
        Directory.CreateDirectory(Path.GetDirectoryName(exe)!);
        File.WriteAllText(exe, "");
        var market = Path.Combine(release, "skills", "some-skills", ".claude-plugin");
        Directory.CreateDirectory(market);
        File.WriteAllText(Path.Combine(market, "marketplace.json"), """{ "name": "someone", "plugins": [ { "name": "some-skills", "source": "./" } ] }""");
        Directory.CreateDirectory(Path.Combine(release, "skills", "plain"));
        // The factory skills, as install copies them: a fixture skill, not a shipped one.
        var own = Path.Combine(release, "toolkit", "skills");
        Directory.CreateDirectory(Path.Combine(own, ".claude-plugin"));
        File.Copy(Path.Combine(FactoryRun.ToolkitDir, "skills", ".claude-plugin", "marketplace.json"), Path.Combine(own, ".claude-plugin", "marketplace.json"));
        Directory.CreateDirectory(Path.Combine(own, "factory-hello"));
        File.WriteAllText(Path.Combine(own, "factory-hello", "SKILL.md"), "---\nname: factory-hello\ndescription: Test fixture.\n---\n");

        // The workspace registers the repo at footprint none.
        run.Write("factory.yml", "kind: personal\ntoolkit: 0.1.1\n");
        run.Write("CLAUDE.md", "# Workspace\n\nCanary: WS-ALPHA\n");
        run.Write("knowledge/repos/teensypilot.md", FactoryRun.Doc("type: repo", "title: TeensyPilot", "resource: git@example.com:acme/teensypilot.git", "footprint: none"));
        var list = Path.Combine(run.Home, ".config", "factory", "workspaces");
        Directory.CreateDirectory(Path.GetDirectoryName(list)!);
        File.WriteAllText(list, run.Workspace + "\n");

        repo = Path.Combine(run.Root, "TeensyPilot");
        Directory.CreateDirectory(Path.Combine(repo, "docs", "adr"));
        Git(repo, "init", "-q");
        Git(repo, "remote", "add", "origin", Url);
        File.WriteAllText(Path.Combine(repo, "docs", "adr", "0001-team.md"), "theirs\n");
        Git(repo, "add", "-A");
    }

    public void Dispose() => run.Dispose();

    static bool Skip => OperatingSystem.IsWindows();

    static void Git(string dir, params string[] args)
    {
        var psi = new ProcessStartInfo("git") { WorkingDirectory = dir, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        p.WaitForExit();
    }

    (string, string)[] Env => [("FACTORY_HOME", factoryHome), ("CLAUDE_CONFIG_DIR", "")];

    RunResult Factory(string? stdin, params string[] args) => run.RunWith(run.Root, stdin, Env, args);

    JsonObject Settings() => (JsonObject)JsonNode.Parse(File.ReadAllText(settings))!;

    static string Event(string cwd, string? file = null) => new JsonObject
    {
        ["cwd"] = cwd,
        ["tool_input"] = file is null ? null : new JsonObject { ["file_path"] = file },
    }.ToJsonString();

    [Fact]
    public void Writes_skills_hooks_and_workspace_access_and_keeps_the_rest()
    {
        if (Skip) return;
        Directory.CreateDirectory(Path.GetDirectoryName(settings)!);
        File.WriteAllText(settings, """
            {
              // the user's own
              "theme": "dark",
              "hooks": { "PreToolUse": [ { "matcher": "Bash", "hooks": [ { "type": "command", "command": "mine.sh" } ] } ] },
            }
            """);

        var r = Factory(null, "adapter", "claude-code");
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("plain: not a Claude Code plugin marketplace, skipped", r.Stdout);
        r = Factory(null, "adapter", "claude-code");
        Assert.Equal(0, r.ExitCode);

        var s = Settings();
        Assert.Equal("dark", s["theme"]!.GetValue<string>());
        Assert.Equal("directory", s["extraKnownMarketplaces"]!["someone"]!["source"]!["source"]!.GetValue<string>());
        Assert.Equal(Path.Combine(release, "skills", "some-skills"), s["extraKnownMarketplaces"]!["someone"]!["source"]!["path"]!.GetValue<string>());
        Assert.True(s["enabledPlugins"]!["some-skills@someone"]!.GetValue<bool>());
        Assert.Equal(Path.Combine(release, "toolkit", "skills"), s["extraKnownMarketplaces"]!["factory"]!["source"]!["path"]!.GetValue<string>());
        Assert.True(s["enabledPlugins"]!["factory@factory"]!.GetValue<bool>());
        Assert.Equal([run.Workspace], s["permissions"]!["additionalDirectories"]!.AsArray().Select(d => d!.GetValue<string>()));
        Assert.Null(s["permissions"]!["deny"]);

        // Run twice, each hook once; the user's Bash hook is kept.
        var start = s["hooks"]!["SessionStart"]!.AsArray();
        var pre = s["hooks"]!["PreToolUse"]!.AsArray();
        Assert.Equal(["session-start", "repos", "notices"], start.Select(g => g!["hooks"]![0]!["command"]!.GetValue<string>().Split(' ')[^1]));
        Assert.Equal(2, pre.Count);
        Assert.Equal("mine.sh", pre[0]!["hooks"]![0]!["command"]!.GetValue<string>());
        Assert.EndsWith("factory hook guard", pre[1]!["hooks"]![0]!["command"]!.GetValue<string>());
        Assert.StartsWith(release, start[0]!["hooks"]![0]!["command"]!.GetValue<string>());
        Assert.True(File.Exists(settings + ".factory-backup"));

        r = Factory(null, "adapter", "claude-code", "--remove");
        Assert.Equal(0, r.ExitCode);
        s = Settings();
        Assert.Single(s["hooks"]!["PreToolUse"]!.AsArray());
        Assert.Null(s["hooks"]!["SessionStart"]);
        Assert.Null(s["extraKnownMarketplaces"]!["someone"]);
        Assert.Null(s["enabledPlugins"]!["some-skills@someone"]);
        Assert.Null(s["extraKnownMarketplaces"]!["factory"]);
        Assert.Null(s["enabledPlugins"]!["factory@factory"]);
        Assert.Equal("dark", s["theme"]!.GetValue<string>());
        Assert.Single(s["permissions"]!["additionalDirectories"]!.AsArray());
    }

    [Fact]
    public void Denies_each_forked_original_and_removes_only_those_rules()
    {
        if (Skip) return;
        var toolkit = ForkLock();
        Directory.CreateDirectory(Path.GetDirectoryName(settings)!);
        File.WriteAllText(settings, """{ "permissions": { "deny": [ "Bash(rm -rf *)" ] } }""");
        RunResult Adapter(params string[] extra) =>
            run.RunWith(run.Root, null, [.. Env, ("FACTORY_TOOLKIT_DIR", toolkit)], ["adapter", "claude-code", .. extra]);

        var r = Adapter();
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("forked originals left out: Skill(some-skills:grill-with-docs)", r.Stdout);
        Assert.Equal(0, Adapter().ExitCode);
        Assert.Equal(["Bash(rm -rf *)", "Skill(some-skills:grill-with-docs)"],
            Settings()["permissions"]!["deny"]!.AsArray().Select(d => d!.GetValue<string>()));

        Assert.Equal(0, Adapter("--remove").ExitCode);
        Assert.Equal(["Bash(rm -rf *)"], Settings()["permissions"]!["deny"]!.AsArray().Select(d => d!.GetValue<string>()));
    }

    [Fact]
    public void Hooks_name_the_launcher_when_it_is_there()
    {
        if (OperatingSystem.IsWindows()) return;
        string[] Commands() => Settings()["hooks"]!.AsObject().SelectMany(e => e.Value!.AsArray())
            .Select(g => g!["hooks"]![0]!["command"]!.GetValue<string>()).ToArray();
        string Doctor() => Factory(null, "doctor", "--check").Stdout;
        const string Fix = "        fix: factory adapter claude-code\n";
        var exe = Path.Combine(release, "toolkit", "tools", "factory", ".build", "factory");

        var r = Factory(null, "adapter", "claude-code");
        Assert.Contains("  warn  no launcher at ", r.Stdout);
        Assert.All(Commands(), c => Assert.StartsWith(exe + " hook ", c));
        Assert.Contains($"  ok    hooks run {exe}\n", Doctor());

        // The launcher arrives: doctor says the hooks still name the release, and the adapter moves them.
        var launcher = Path.Combine(run.Home, ".local", "bin", "factory");
        Directory.CreateDirectory(Path.GetDirectoryName(launcher)!);
        File.Copy(Path.Combine(FactoryRun.ToolkitDir, "tools", "factory", "Factory.Cli", "launcher.sh"), launcher);
        Assert.Contains($"  warn  the hooks run {exe}, not the launcher, so they stay on that release after an upgrade\n" + Fix, Doctor());
        Assert.Equal(0, Factory(null, "adapter", "claude-code").ExitCode);
        Assert.Equal(new[] { "session-start", "repos", "notices", "guard" }.Select(h => $"{launcher} hook {h}"), Commands());
        Assert.DoesNotContain(Commands(), c => c.Contains(release));
        Assert.Contains($"  ok    hooks run {launcher}\n", Doctor());

        File.Delete(launcher);
        Assert.Contains($"  FAIL  the hooks run {launcher}, which does not exist\n" + Fix, Doctor());
        Assert.Equal(0, Factory(null, "adapter", "claude-code", "--remove").ExitCode);
        Assert.Null(Settings()["hooks"]);
    }

    [Fact]
    public void Doctor_warns_about_a_hook_an_older_release_did_not_write()
    {
        if (Skip) return;
        const string Missing = "  warn  not in the settings, though this release's adapter writes it: factory hook repos\n        fix: factory adapter claude-code\n";
        Assert.DoesNotContain("adapter writes it", Factory(null, "doctor", "--check").Stdout);

        Assert.Equal(0, Factory(null, "adapter", "claude-code").ExitCode);
        var current = Factory(null, "doctor", "--check");
        Assert.DoesNotContain("adapter writes it", current.Stdout);

        var s = Settings();
        s["hooks"]!["SessionStart"]!.AsArray().RemoveAt(1);
        File.WriteAllText(settings, s.ToJsonString());
        var d = Factory(null, "doctor", "--check");
        Assert.Contains(Missing, d.Stdout);
        Assert.DoesNotContain("factory adapter copilot", d.Stdout); // that adapter was never set up
        Assert.Equal(current.ExitCode, d.ExitCode); // a warning, not a failure

        // Running the adapter again adds it, once.
        Assert.Equal(0, Factory(null, "adapter", "claude-code").ExitCode);
        Assert.Equal(3, Settings()["hooks"]!["SessionStart"]!.AsArray().Count);
        Assert.DoesNotContain("adapter writes it", Factory(null, "doctor", "--check").Stdout);
    }

    [Fact]
    public void Doctor_checks_the_factory_skills_forks_and_outside_installs()
    {
        if (Skip) return;
        var toolkit = ForkLock();
        RunResult Run(params string[] args) => run.RunWith(run.Root, null, [.. Env, ("FACTORY_TOOLKIT_DIR", toolkit)], args);
        string Doctor() => Run("doctor", "--check").Stdout;
        const string Fix = "        fix: factory adapter claude-code\n";

        // No adapter set up: doctor says nothing about Claude Code.
        Assert.DoesNotContain("Claude Code (", Doctor());

        Assert.Equal(0, Run("adapter", "claude-code").ExitCode);
        var d = Doctor();
        Assert.Contains($"  ok    factory skills registered from {Path.Combine(release, "toolkit", "skills")}\n", d);
        Assert.Contains("  ok    forked original left out: Skill(some-skills:grill-with-docs)\n", d);
        Assert.DoesNotContain("info", d);

        // The deny rule gone, and the same upstream plugin enabled from another marketplace.
        var s = Settings();
        s["permissions"]!["deny"] = new JsonArray();
        s["enabledPlugins"]!["some-skills@elsewhere"] = true;
        File.WriteAllText(settings, s.ToJsonString());
        var before = File.ReadAllText(settings);
        d = Doctor();
        Assert.Contains("  FAIL  forked original not left out: no deny rule Skill(some-skills:grill-with-docs)\n" + Fix, d);
        Assert.Contains("  info  some-skills is also installed outside the factory, from elsewhere (left as it is)\n", d);
        Assert.Equal(before, File.ReadAllText(settings));

        // Registered from an older release, then missing from this one.
        s["extraKnownMarketplaces"]!["factory"]!["source"]!["path"] = "/old/toolkit/skills";
        File.WriteAllText(settings, s.ToJsonString());
        Assert.Contains($"  FAIL  factory skills registered from /old/toolkit/skills, not this release's {Path.Combine(release, "toolkit", "skills")}\n" + Fix, Doctor());
        Directory.Delete(Path.Combine(release, "toolkit", "skills"), recursive: true);
        Assert.Contains("  FAIL  factory skills missing from the release", Doctor());
    }

    // ---- model tiers (decision-13)

    /// <summary>Adds a definition to the release's factory skills and returns its path.</summary>
    string Definition(string rel, params string[] frontmatter)
    {
        var path = Path.Combine(release, "toolkit", "skills", rel);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "---\n" + string.Join("\n", frontmatter) + "\n---\n\nThe body says model: nothing.\n");
        return path;
    }

    static string? ModelOf(string path) => Cli.Okf.Frontmatter.Parse(File.ReadAllText(path)).Values.GetValueOrDefault("model");

    const string AdapterFix = "        fix: factory adapter claude-code\n";

    [Fact]
    public void Tiers_become_models_only_where_the_work_runs_in_a_subagent()
    {
        if (Skip) return;
        var scout = Definition("agents/factory-scout.md", "name: factory-scout", "description: Finds files.", "tier: fast");
        var nested = Definition("agents/review/factory-judge.md", "name: factory-judge", "tier: deep", "tools: Read");
        var forked = Definition("factory-sweep/SKILL.md", "name: factory-sweep", "tier: fast  # cheap", "context: fork");
        var inline = Definition("factory-think/SKILL.md", "name: factory-think", "tier: deep");
        var plain = Definition("agents/factory-plain.md", "name: factory-plain", "tier: default");
        var none = Definition("agents/factory-none.md", "name: factory-none");
        var odd = Definition("agents/factory-odd.md", "name: factory-odd", "tier: turbo");
        string[] all = [scout, nested, forked, inline, plain, none, odd];
        var shipped = all.Select(File.ReadAllText).ToArray();

        var r = Factory(null, "adapter", "claude-code");
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        var once = all.Select(File.ReadAllText).ToArray();
        Assert.Equal(0, Factory(null, "adapter", "claude-code").ExitCode);
        Assert.Equal(once, all.Select(File.ReadAllText));

        Assert.Equal(["haiku", "opus", "haiku", null, null, null, null], all.Select(ModelOf));
        Assert.Contains("tier: deep\nmodel: opus\ntools: Read\n", File.ReadAllText(nested));
        Assert.Contains("  ok    tier fast: agents/factory-scout.md runs on haiku\n", r.Stdout);
        Assert.Contains("  info  tier deep: factory-think/SKILL.md runs in your session, so it stays on the session's model\n", r.Stdout);
        Assert.Contains("  warn  agents/factory-odd.md asks for tier 'turbo', which is none of fast, default, deep", r.Stdout);
        // The person's own model choice lives in the settings: never written.
        Assert.Null(Settings()["model"]);
        Assert.Null(Settings()["env"]);

        Assert.Equal(0, Factory(null, "adapter", "claude-code", "--remove").ExitCode);
        Assert.Equal(shipped, all.Select(File.ReadAllText));
    }

    [Fact]
    public void Default_workspace_overrides_the_tier_mapping()
    {
        if (Skip) return;
        var scout = Definition("agents/factory-scout.md", "name: factory-scout", "tier: fast");
        var judge = Definition("agents/factory-judge.md", "name: factory-judge", "tier: deep");
        string Doctor(out int code) { var d = Factory(null, "doctor", "--check"); code = d.ExitCode; return d.Stdout; }
        const string Behind = "  warn  model tiers not applied: agents/factory-scout.md\n" + AdapterFix;

        Assert.Equal(0, Factory(null, "adapter", "claude-code").ExitCode);
        Assert.Contains("  ok    model tiers applied\n", Doctor(out var before));

        run.Write("factory.yml", "kind: personal\ntoolkit: 0.1.1\ntiers:\n  claude-code:\n    fast: some-model[1m]\n  other-tool:\n    fast: theirs\n");
        Assert.Contains(Behind, Doctor(out var after));
        Assert.Equal(before, after); // a warning, not a failure
        Assert.Equal("haiku", ModelOf(scout)); // doctor changes nothing

        var r = Factory(null, "adapter", "claude-code");
        Assert.Equal(0, r.ExitCode);
        Assert.Equal(["some-model[1m]", "opus"], new[] { scout, judge }.Select(ModelOf));
        Assert.Contains($"model tiers from {Path.Combine(run.Workspace, "factory.yml")}", r.Stdout);
        Assert.Contains("  ok    model tiers applied\n", Doctor(out _));

        // A reinstall brings the shipped text back; the override gone brings the adapter's model back.
        Definition("agents/factory-scout.md", "name: factory-scout", "tier: fast");
        Assert.Contains(Behind, Doctor(out _));
        run.Write("factory.yml", "kind: personal\ntoolkit: 0.1.1\ntiers:\n");
        Assert.Equal(0, Factory(null, "adapter", "claude-code").ExitCode);
        Assert.Equal("haiku", ModelOf(scout));
    }

    [Theory]
    [InlineData("  claude-code:\n    default: opus\n", "default")]
    [InlineData("  claude-code:\n    turbo: opus\n", "turbo")]
    [InlineData("  claude-code:\n    fast:\n", "fast")]
    [InlineData("  claude-code:\n    fast: [a, b]\n", "fast")]
    [InlineData("  claude-code:\n    fast: \"a: b\"\n", "fast")]
    [InlineData("  claude-code:\n    fast: \"a\\nhooks: x\"\n", "fast")]
    [InlineData("  claude-code: haiku\n", "claude-code")]
    [InlineData("  - fast\n", "tiers")]
    public void Refuses_a_tier_override_it_cannot_use(string tiers, string named)
    {
        if (Skip) return;
        var scout = Definition("agents/factory-scout.md", "name: factory-scout", "tier: fast");
        Assert.Equal(0, Factory(null, "adapter", "claude-code").ExitCode);
        var (before, definition) = (File.ReadAllText(settings), File.ReadAllText(scout));
        File.Delete(settings + ".factory-backup");

        run.Write("factory.yml", "kind: personal\ntoolkit: 0.1.1\ntiers:\n" + tiers);
        var r = Factory(null, "adapter", "claude-code");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains(Path.Combine(run.Workspace, "factory.yml"), r.Stderr);
        Assert.Contains(named, r.Stderr);
        Assert.Equal(before, File.ReadAllText(settings));
        Assert.False(File.Exists(settings + ".factory-backup"));
        Assert.Equal(definition, File.ReadAllText(scout));
        Assert.Contains("  FAIL  ", Factory(null, "doctor", "--check").Stdout.Split("Claude Code (")[1].Split('\n').Single(l => l.Contains("tiers")));

        // Taking the adapter out needs no mapping.
        Assert.Equal(0, Factory(null, "adapter", "claude-code", "--remove").ExitCode);
        Assert.Null(ModelOf(scout));
    }

    [Fact]
    public void Another_workspaces_tier_mapping_is_named_as_not_used()
    {
        if (Skip) return;
        var scout = Definition("agents/factory-scout.md", "name: factory-scout", "tier: fast");
        string Other(string name, string yaml)
        {
            var dir = Directory.CreateDirectory(Path.Combine(run.Root, name)).FullName;
            File.WriteAllText(Path.Combine(dir, "factory.yml"), "kind: personal\ntoolkit: 0.1.1\n" + yaml);
            return dir;
        }
        var differs = Other("differs", "tiers:\n  claude-code:\n    fast: theirs\n");
        var same = Other("same", "tiers:\n  claude-code:\n    fast: haiku\n");
        var broken = Other("broken", "tiers:\n  claude-code:\n    turbo: x\n");
        File.WriteAllLines(Path.Combine(run.Home, ".config", "factory", "workspaces"),
            [run.Workspace, differs, same, broken, Path.Combine(run.Root, "gone")]);

        // Run from the other workspace: the default one still decides.
        var r = run.RunWith(differs, null, Env, ["adapter", "claude-code"]);
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Equal("haiku", ModelOf(scout));
        Assert.Contains($"  warn  tiers: in {Path.Combine(differs, "factory.yml")} is not used: the default workspace, {run.Workspace}, sets the mapping\n", r.Stdout);
        Assert.DoesNotContain(Path.Combine(same, "factory.yml"), r.Stdout);
        Assert.Contains($"  warn  {Path.Combine(broken, "factory.yml")}", r.Stdout);
    }

    [Fact]
    public void Shipped_definitions_name_no_model_and_only_known_tiers()
    {
        var skills = Path.Combine(FactoryRun.ToolkitDir, "skills");
        var files = Tiers.Definitions(skills).ToList();
        Assert.Contains("factory-promote/SKILL.md", files);
        foreach (var f in files)
        {
            var fm = Cli.Okf.Frontmatter.Parse(File.ReadAllText(Path.Combine(skills, f)));
            Assert.DoesNotContain("model", fm.Keys);
            Assert.Contains(fm.Values.GetValueOrDefault("tier", "default"), Tiers.Names);
        }
    }

    /// <summary>A toolkit whose lockfile lists one fork, grill-with-docs, under the skills repo some-skills.</summary>
    string ForkLock()
    {
        var toolkit = Path.Combine(run.Root, "toolkit");
        Directory.CreateDirectory(toolkit);
        File.WriteAllText(Path.Combine(toolkit, Toolkit.LockFile), $"""
            toolkit: {Toolkit.Load(FactoryRun.ToolkitDir).Version}
            skills:
              - name: some-skills
                git: https://example.com/some-skills
                sha: 0000
                required: true
                forks:
                  - grill-with-docs
              - name: plain
                git: https://example.com/plain
                sha: 0000
                required: true
                forks: []
            """);
        return toolkit;
    }

    [Fact]
    public void Refuses_a_release_that_is_not_installed()
    {
        if (Skip) return;
        Directory.Delete(Path.Combine(release, "toolkit"), recursive: true);
        var r = Factory(null, "adapter", "claude-code");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("run: factory install", r.Stderr);
        Assert.False(File.Exists(settings));
    }

    [Fact]
    public void Session_start_prints_the_workspace_context_in_a_registered_repo_only()
    {
        if (Skip) return;
        var sub = Directory.CreateDirectory(Path.Combine(repo, "src")).FullName;
        var r = Factory(Event(sub), "hook", "session-start");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"registered in the factory workspace {run.Workspace}", r.Stdout);
        Assert.Contains("At footprint none", r.Stdout);
        Assert.Contains("Canary: WS-ALPHA", r.Stdout);

        // A workspace loads its own instructions; an event that cannot be read says nothing.
        foreach (var (stdin, args) in new[] { (Event(run.Workspace), "session-start"), ("not json", "session-start"), ("not json", "guard") })
        {
            r = Factory(stdin, "hook", args);
            Assert.Equal(0, r.ExitCode);
            Assert.Equal("", r.Stdout);
        }
    }

    /// <summary>What session-start gives a session in the repo, as text and as the additionalContext of --json: the same.</summary>
    string SessionStart()
    {
        var plain = Factory(Event(repo), "hook", "session-start");
        var json = Factory(Event(repo), "hook", "session-start", "--json");
        Assert.Equal((0, 0), (plain.ExitCode, json.ExitCode));
        Assert.Equal(plain.Stdout, JsonNode.Parse(json.Stdout)!["additionalContext"]!.GetValue<string>());
        return plain.Stdout;
    }

    [Fact]
    public void Session_start_names_instructions_that_do_not_fit()
    {
        if (Skip) return;
        run.Write("CLAUDE.md", "Canary: WS-ALPHA\n" + new string('x', 12_000 - 17));
        var text = SessionStart();
        Assert.True(text.Length < 10_000, $"{text.Length} characters");
        Assert.Contains($"{run.Workspace} as {Path.Combine(run.Workspace, "knowledge", "repos", "teensypilot.md")} (footprint: none)", text);
        Assert.Contains("At footprint none", text);
        Assert.Contains($"Before anything else, read the whole of {Path.Combine(run.Workspace, "CLAUDE.md")}", text);
        Assert.DoesNotContain("WS-ALPHA", text);

        // At the limit the text is printed; one character more and it is named.
        run.Write("CLAUDE.md", "x");
        var rest = SessionStart().Length - 1;
        run.Write("CLAUDE.md", new string('x', 10_000 - rest));
        Assert.Equal(10_000, SessionStart().Length);
        run.Write("CLAUDE.md", new string('x', 10_001 - rest));
        Assert.Contains("Before anything else, read the whole of", SessionStart());
    }

    [Fact]
    public void Session_start_prints_the_shipped_instructions_with_room_to_spare()
    {
        if (Skip) return;
        // As `factory init` renders it, for the longest kind.
        var shipped = Rendered.Fill(Path.Combine(FactoryRun.ToolkitDir, "templates"), Path.Combine("workspace", "CLAUDE.md"), new Dictionary<string, string> { ["kind"] = "personal" });
        run.Write("CLAUDE.md", shipped);
        var text = SessionStart();
        Assert.EndsWith(shipped, text);
        // The room below the hook's limit of 10,000 is for a person's own rules: shorten the template rather than raise this.
        Assert.True(text.Length <= 9_000, $"{text.Length} characters");
    }

    [Fact]
    public void Session_start_without_instructions_names_the_workspace_and_the_repo_doc()
    {
        if (Skip) return;
        File.Delete(Path.Combine(run.Workspace, "CLAUDE.md"));
        Assert.Contains($"{run.Workspace} as {Path.Combine(run.Workspace, "knowledge", "repos", "teensypilot.md")} (footprint: none)", SessionStart());
    }

    [Fact]
    public void Session_start_names_no_forked_original()
    {
        if (Skip) return;
        // factory-glossary knows where a footprint puts the glossary and decisions, so nothing redirects domain-modeling.
        run.Write("CLAUDE.md", File.ReadAllText(Path.Combine(FactoryRun.ToolkitDir, "templates", "workspace", "CLAUDE.md")));
        var r = Factory(Event(repo), "hook", "session-start");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("targets/<repo>/GLOSSARY.md", r.Stdout);
        foreach (var fork in new[] { "domain-modeling", "grill-with-docs", "to-tickets" }) Assert.DoesNotContain(fork, r.Stdout);

        // No workspace CLAUDE.md: the footprint rule still stands on its own.
        File.Delete(Path.Combine(run.Workspace, "CLAUDE.md"));
        r = Factory(Event(repo), "hook", "session-start");
        Assert.Contains("At footprint none", r.Stdout);
        Assert.DoesNotContain("domain-modeling", r.Stdout);
    }

    [Fact]
    public void Guard_refuses_new_factory_files_at_footprint_none()
    {
        if (Skip) return;
        RunResult Guard(string file) => Factory(Event(repo, file), "hook", "guard");

        var r = Guard("openspec/changes/add-x/proposal.md");
        Assert.Equal(2, r.ExitCode);
        Assert.Contains("footprint none", r.Stderr);
        Assert.Equal(2, Guard(Path.Combine(repo, "CONTEXT.md")).ExitCode);
        Assert.Equal(2, Guard("docs/adr/0002-new.md").ExitCode);
        // The team's own tracked file, code, and the workspace itself pass.
        Assert.Equal(0, Guard("docs/adr/0001-team.md").ExitCode);
        Assert.Equal(0, Guard("src/main.c").ExitCode);
        Assert.Equal(0, Guard(Path.Combine(run.Workspace, "targets", "teensypilot", "openspec", "x.md")).ExitCode);

        // At footprint specs the factory files belong in the repo.
        run.Write("knowledge/repos/teensypilot.md", FactoryRun.Doc("type: repo", "resource: " + Url, "footprint: specs"));
        Assert.Equal(0, Guard("openspec/changes/add-x/proposal.md").ExitCode);
    }
}
