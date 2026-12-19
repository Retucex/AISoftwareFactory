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
        Assert.Equal(["session-start", "notices"], start.Select(g => g!["hooks"]![0]!["command"]!.GetValue<string>().Split(' ')[^1]));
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
        if (!OperatingSystem.IsLinux()) return;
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
        Assert.Equal([$"{launcher} hook session-start", $"{launcher} hook notices", $"{launcher} hook guard"], Commands().Order(StringComparer.Ordinal).OrderByDescending(c => c.EndsWith("start")).ThenByDescending(c => c.EndsWith("notices")));
        Assert.DoesNotContain(Commands(), c => c.Contains(release));
        Assert.Contains($"  ok    hooks run {launcher}\n", Doctor());

        File.Delete(launcher);
        Assert.Contains($"  FAIL  the hooks run {launcher}, which does not exist\n" + Fix, Doctor());
        Assert.Equal(0, Factory(null, "adapter", "claude-code", "--remove").ExitCode);
        Assert.Null(Settings()["hooks"]);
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

        // Unregistered: a workspace, a folder outside git, no input at all.
        foreach (var (stdin, args) in new[] { (Event(run.Workspace), "session-start"), (Event(run.Root), "session-start"), ("", "session-start"), ("not json", "guard") })
        {
            r = Factory(stdin, "hook", args);
            Assert.Equal(0, r.ExitCode);
            Assert.Equal("", r.Stdout);
        }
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
