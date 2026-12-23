using System.Text.Json.Nodes;
using Factory.Cli;

namespace Factory.Tests;

/// <summary>
/// `factory adapter copilot` and the hooks as Copilot CLI runs them, end to end, in a throwaway HOME,
/// release folder (FACTORY_HOME) and workspace. Event shapes are those Copilot CLI 1.0.129 sent
/// (knowledge/research/copilot-cli-adapter.md).
/// </summary>
public sealed class CopilotAdapterTests : IDisposable
{
    readonly FactoryRun run = new();
    readonly string factoryHome, release, repo, settings, toolkit, launcher;
    const string Fix = "        fix: factory adapter copilot\n";

    public CopilotAdapterTests()
    {
        factoryHome = Path.Combine(run.Root, "fh");
        var version = Toolkit.Load(FactoryRun.ToolkitDir).Version;
        release = Path.Combine(factoryHome, version);
        settings = Path.Combine(run.Home, ".copilot", "settings.json");
        launcher = Path.Combine(run.Home, ".local", "bin", "factory");
        Put(Exe, "");
        Skill(Path.Combine(release, "toolkit", "skills", "factory-hello"));

        // A skills repo that publishes three of its four skills, one of them forked.
        var upstream = Path.Combine(release, "skills", "some-skills");
        foreach (var s in new[] { "tdd", "implement", "to-tickets", "draft" }) Skill(Path.Combine(upstream, "skills", s));
        Put(Path.Combine(upstream, ".claude-plugin", "plugin.json"), """{ "name": "some-skills", "skills": ["./skills/tdd", "./skills/implement/", "./skills/to-tickets"] }""");
        toolkit = Path.Combine(run.Root, "toolkit");
        Put(Path.Combine(toolkit, Toolkit.LockFile), $"""
            toolkit: {version}
            skills:
              - name: some-skills
                git: https://example.com/some-skills
                sha: 0000
                required: true
                forks:
                  - to-tickets
            """);

        run.Write("factory.yml", "kind: personal\ntoolkit: 0.1.1\n");
        run.Write("CLAUDE.md", "# Workspace\n\nCanary: \"WS-ALPHA\" é\n");
        run.Write("knowledge/repos/app.md", FactoryRun.Doc("type: repo", "title: App", "resource: https://example.com/acme/app", "footprint: none"));
        Put(Path.Combine(run.Home, ".config", "factory", "workspaces"), run.Workspace + "\n");

        repo = Directory.CreateDirectory(Path.Combine(run.Root, "app")).FullName;
        Machine.Run("git", repo, "init", "-q");
        Machine.Run("git", repo, "remote", "add", "origin", "git@example.com:acme/app.git");
    }

    public void Dispose() => run.Dispose();

    static bool Skip => OperatingSystem.IsWindows();

    string Exe => Path.Combine(release, "toolkit", "tools", "factory", ".build", OperatingSystem.IsWindows() ? "factory.exe" : "factory");

    /// <summary>What the hooks run once the launcher is there; not on Windows yet (TASK-182).</summary>
    string Hooked => OperatingSystem.IsWindows() ? Exe : launcher;

    static void Put(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    static void Skill(string dir) => Put(Path.Combine(dir, "SKILL.md"), $"---\nname: {Path.GetFileName(dir)}\ndescription: Test fixture.\n---\n");

    (string, string)[] Env => [("FACTORY_HOME", factoryHome), ("FACTORY_TOOLKIT_DIR", toolkit), ("CLAUDE_CONFIG_DIR", ""), ("COPILOT_HOME", "")];

    RunResult Factory(string? stdin, params string[] args) => run.RunWith(run.Root, stdin, Env, args);

    void Adapter(params string[] more)
    {
        var r = Factory(null, ["adapter", "copilot", .. more]);
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
    }

    JsonObject Settings() => (JsonObject)JsonNode.Parse(File.ReadAllText(settings))!;

    static string[] Texts(JsonNode? list) => list?.AsArray().Select(n => n!.GetValue<string>()).ToArray() ?? [];

    string[] Commands(string evt) => Settings()["hooks"]?[evt]?.AsArray().Select(g => g!["hooks"]![0]!["command"]!.GetValue<string>()).ToArray() ?? [];

    string[] Wanted => [Path.Combine(release, "toolkit", "skills"), Path.Combine(release, "skills", "some-skills", "skills", "tdd"), Path.Combine(release, "skills", "some-skills", "skills", "implement")];

    void Launcher() => Put(launcher, File.ReadAllText(Path.Combine(FactoryRun.ToolkitDir, "tools", "factory", "Factory.Cli", "launcher.sh")));

    static string Event(string cwd, JsonNode? input = null) =>
        new JsonObject { ["hook_event_name"] = input is null ? "SessionStart" : "PreToolUse", ["cwd"] = cwd, ["tool_input"] = input }.ToJsonString();

    [Fact]
    public void Lists_published_skills_without_forks_and_keeps_the_persons_settings()
    {
        if (Skip) return;
        Launcher();
        Put(settings, """
            {
              // mine
              "theme": "dark",
              "skillDirectories": ["/mine/skills"],
              "hooks": { "PreToolUse": [ { "type": "command", "command": "mine.sh" } ] },
            }
            """);
        var before = File.ReadAllText(settings);
        Adapter();
        Assert.Equal(before, File.ReadAllText(settings + ".factory-backup"));
        Adapter();

        // Neither the forked original nor the unpublished draft; run twice, everything once.
        Assert.Equal(["/mine/skills", .. Wanted], Texts(Settings()["skillDirectories"]));
        Assert.Equal([$"{Hooked} hook session-start --json", $"{Hooked} hook repos --json", $"{Hooked} hook notices --json"], Commands("SessionStart"));
        var pre = Settings()["hooks"]!["PreToolUse"]!.AsArray();
        Assert.Equal(2, pre.Count);
        Assert.Equal("mine.sh", pre[0]!["command"]!.GetValue<string>());
        Assert.Equal("Write|Edit", pre[1]!["matcher"]!.GetValue<string>());

        Adapter("--remove");
        var s = Settings();
        Assert.Equal("dark", s["theme"]!.GetValue<string>());
        Assert.Equal(["/mine/skills"], Texts(s["skillDirectories"]));
        Assert.Single(s["hooks"]!.AsObject());
        Assert.Single(s["hooks"]!["PreToolUse"]!.AsArray());
    }

    [Fact]
    public void An_upgrade_replaces_the_older_releases_skills()
    {
        if (Skip) return;
        var old = Path.Combine(factoryHome, "0.0.1");
        Put(settings, new JsonObject { ["skillDirectories"] = new JsonArray(Path.Combine(old, "toolkit", "skills"), Path.Combine(old, "skills", "some-skills", "skills", "gone")) }.ToJsonString());
        Assert.Contains("  FAIL  skill listed that is not one of this release's: " + old, Factory(null, "doctor", "--check").Stdout);
        Adapter();
        Assert.Equal(Wanted, Texts(Settings()["skillDirectories"]));
    }

    [Fact]
    public void Copilot_home_moves_the_settings()
    {
        if (Skip) return;
        var elsewhere = Path.Combine(run.Root, "cop");
        var r = run.RunWith(run.Root, null, [.. Env[..3], ("COPILOT_HOME", elsewhere)], "adapter", "copilot");
        Assert.Equal(0, r.ExitCode);
        Assert.True(File.Exists(Path.Combine(elsewhere, "settings.json")));
        Assert.False(File.Exists(settings));
    }

    [Fact]
    public void Writes_nothing_when_it_cannot_set_up()
    {
        if (Skip) return;
        Put(settings, "{ \"theme\": ");
        Assert.Equal(1, Factory(null, "adapter", "copilot").ExitCode);
        Assert.Equal("{ \"theme\": ", File.ReadAllText(settings));

        File.Delete(settings);
        File.Delete(Exe);
        var r = Factory(null, "adapter", "copilot");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("run: factory install", r.Stderr);
        Assert.False(File.Exists(settings));
        Assert.Equal(1, Factory(null, "adapter", "copilot", "--other").ExitCode);
    }

    [Fact]
    public void The_guard_command_lets_edits_through_when_its_program_is_gone()
    {
        if (Skip) return;
        // Stands in for the launcher: refuses everything, from a path with a space.
        var program = Path.Combine(run.Root, "my factory");
        Put(program, "#!/bin/sh\nexit 2\n");
        FactoryRun.MakeExecutable(program);
        Launcher();
        Adapter();
        var command = Assert.Single(Commands("PreToolUse"));
        Assert.Equal($"test ! -x {Hooked} || {Hooked} hook guard --json", command);

        var script = Path.Combine(run.Root, "hook.sh");
        Put(script, command.Replace(Hooked, $"\"{program}\""));
        Assert.Equal(2, run.Sh(script, run.Root, Env).ExitCode);
        File.Delete(program);
        Assert.Equal(0, run.Sh(script, run.Root, Env).ExitCode);
    }

    [Fact]
    public void Doctor_checks_the_setup_once_it_is_there()
    {
        if (Skip) return;
        string Doctor() => Factory(null, "doctor", "--check").Stdout;
        Assert.DoesNotContain("Copilot", Doctor());

        Adapter();
        Assert.Contains($"  ok    factory and pinned skills listed from {release}\n", Doctor());
        Assert.Contains($"  ok    hooks run {Exe}\n", Doctor());
        if (!OperatingSystem.IsWindows())
        {
            Launcher();
            Assert.Contains($"  warn  the hooks run {Exe}, not the launcher, so they stay on that release after an upgrade\n" + Fix, Doctor());
            Adapter();
            Assert.Contains($"  ok    hooks run {launcher}\n", Doctor());
            File.Delete(launcher);
            Assert.Contains($"  FAIL  the hooks run {launcher}, which does not exist\n" + Fix, Doctor());
        }

        var s = Settings();
        Assert.DoesNotContain("adapter writes it", Doctor());
        s["hooks"]!["SessionStart"]!.AsArray().RemoveAt(1);
        File.WriteAllText(settings, s.ToJsonString());
        Assert.Contains("  warn  not in the settings, though this release's adapter writes it: factory hook repos\n" + Fix, Doctor());

        s["skillDirectories"]!.AsArray().RemoveAt(1);
        File.WriteAllText(settings, s.ToJsonString());
        Assert.Contains($"  FAIL  skill not listed: {Wanted[1]}\n" + Fix, Doctor());

        Adapter("--remove");
        Assert.DoesNotContain("Copilot", Doctor());
    }

    [Fact]
    public void Session_hooks_print_their_text_as_json()
    {
        if (Skip) return;
        run.Write("knowledge/notices/linux.md", FactoryRun.Doc("type: notice", "title: Linux only", "status: active"));
        var unregistered = Directory.CreateDirectory(Path.Combine(run.Root, "other")).FullName;
        Machine.Run("git", unregistered, "init", "-q");
        foreach (var hook in new[] { "session-start", "notices" })
        {
            var plain = Factory(Event(repo), "hook", hook);
            var json = Factory(Event(repo), "hook", hook, "--json");
            Assert.Equal(0, json.ExitCode);
            Assert.NotEqual("", plain.Stdout);
            var o = JsonNode.Parse(json.Stdout)!.AsObject();
            Assert.Equal(plain.Stdout, Assert.Single(o).Value!.GetValue<string>());
            Assert.True(o.ContainsKey("additionalContext"));

            // Nothing to say: no JSON either.
            var none = Factory(Event(unregistered), "hook", hook, "--json");
            Assert.Equal((0, ""), (none.ExitCode, none.Stdout));
        }
        Assert.Contains("WS-ALPHA\" é", JsonNode.Parse(Factory(Event(repo), "hook", "session-start", "--json").Stdout)!["additionalContext"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("*** Begin Patch\n*** Add File: src/a.c\n+x\n*** Add File: openspec/changes/x/proposal.md\n+x\n*** End Patch", "openspec/changes/x/proposal.md")]
    [InlineData("*** Begin Patch\r\n*** Update File: notes.md\r\n*** Move to: docs/adr/0002-x.md\r\n*** End Patch", "docs/adr/0002-x.md")]
    [InlineData("*** Begin Patch\n*** Delete File: docs/adr/0009-draft.md\n*** End Patch", null)]
    [InlineData("*** Begin Patch\n*** Add File: src/a.c\n+*** Add File: openspec/x.md\n*** End Patch", null)]
    [InlineData("not a patch", null)]
    public void Guard_reads_the_files_a_patch_writes(string patch, string? refused)
    {
        if (Skip) return;
        foreach (var input in new JsonNode[] { JsonValue.Create(patch), new JsonObject { ["input"] = patch } })
        {
            var r = Factory(Event(repo, input), "hook", "guard");
            Assert.Equal(refused is null ? 0 : 2, r.ExitCode);
            Assert.Equal(refused is null ? "" : $"factory: {refused} is a factory file", r.Stderr.Split(',')[0]);
        }
    }

    [Fact]
    public void Guard_reads_the_path_key()
    {
        if (Skip) return;
        RunResult Guard(string path) => Factory(Event(repo, new JsonObject { ["path"] = path, ["file_text"] = "x" }), "hook", "guard");
        Assert.Equal(2, Guard(Path.Combine(repo, "docs", "adr", "0002-x.md")).ExitCode);
        Assert.Equal(0, Guard(Path.Combine(repo, "src", "main.c")).ExitCode);
        // With --json the reason is on stdout too, where Copilot takes it for the model; an edit that passes prints nothing.
        var r = Factory(Event(repo, new JsonObject { ["path"] = "GLOSSARY.md" }), "hook", "guard", "--json");
        Assert.Equal(2, r.ExitCode);
        var o = JsonNode.Parse(r.Stdout)!;
        Assert.Equal("deny", o["permissionDecision"]!.GetValue<string>());
        Assert.Equal(r.Stderr.TrimEnd(), o["permissionDecisionReason"]!.GetValue<string>());
        r = Factory(Event(repo, new JsonObject { ["path"] = "src/main.c" }), "hook", "guard", "--json");
        Assert.Equal((0, ""), (r.ExitCode, r.Stdout));
        // An event that is JSON but no object is not understood, so it passes.
        Assert.Equal(0, Factory("[]", "hook", "guard").ExitCode);
    }
}
