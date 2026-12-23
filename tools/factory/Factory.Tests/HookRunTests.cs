using System.Text.Json.Nodes;
using Factory.Cli;
using Factory.Cli.Commands;

namespace Factory.Tests;

/// <summary>
/// The hooks `factory adapter claude-code` and `factory adapter copilot` write, run as each AI tool runs them
/// (decision-22): on Windows Claude Code's exec form with no shell, and Copilot's powershell command in Windows
/// PowerShell; elsewhere the command line in /bin/sh. The program they run is a working copy of the factory
/// under test, in a throwaway release.
/// </summary>
public sealed class HookRunTests : IDisposable
{
    readonly FactoryRun run = new();
    readonly string factoryHome, release, toolkit, repo, program;

    public HookRunTests()
    {
        factoryHome = Path.Combine(run.Root, "fh");
        var version = Toolkit.Load(FactoryRun.ToolkitDir).Version;
        release = Path.Combine(factoryHome, version);
        program = AdapterCommand.ReleaseBinary(release);
        // The factory under test: the AOT build is one file; a plain build needs its dll and runtime files beside it.
        var build = Path.GetDirectoryName(FactoryRun.Binary)!;
        Directory.CreateDirectory(Path.GetDirectoryName(program)!);
        File.Copy(FactoryRun.Binary, program);
        foreach (var f in new[] { "factory.dll", "factory.deps.json", "factory.runtimeconfig.json" }.Where(f => !FactoryRun.BinaryIsNative))
            File.Copy(Path.Combine(build, f), Path.Combine(Path.GetDirectoryName(program)!, f));
        FactoryRun.MakeExecutable(program);

        var own = Path.Combine(release, "toolkit", "skills");
        Directory.CreateDirectory(Path.Combine(own, ".claude-plugin"));
        File.Copy(Path.Combine(FactoryRun.ToolkitDir, "skills", ".claude-plugin", "marketplace.json"), Path.Combine(own, ".claude-plugin", "marketplace.json"));
        Write(Path.Combine(own, "factory-hello", "SKILL.md"), "---\nname: factory-hello\ndescription: Test fixture.\n---\n");
        Directory.CreateDirectory(Path.Combine(release, "skills"));
        toolkit = Path.Combine(run.Root, "toolkit");
        Write(Path.Combine(toolkit, Toolkit.LockFile), $"toolkit: {version}\n");

        run.Write("factory.yml", "kind: personal\ntoolkit: 0.1.1\n");
        run.Write("CLAUDE.md", "# Workspace\n\nCanary: WS-ALPHA\n");
        run.Write("knowledge/repos/app.md", FactoryRun.Doc("type: repo", "title: App", "resource: https://example.com/acme/app", "footprint: none"));
        Write(Path.Combine(run.Home, ".config", "factory", "workspaces"), run.Workspace + "\n");
        repo = Directory.CreateDirectory(Path.Combine(run.Root, "app")).FullName;
        Machine.Run("git", repo, "init", "-q");
        Machine.Run("git", repo, "remote", "add", "origin", "git@example.com:acme/app.git");
    }

    public void Dispose() => run.Dispose();

    static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    (string, string)[] Env => [("FACTORY_HOME", factoryHome), ("FACTORY_TOOLKIT_DIR", toolkit), ("CLAUDE_CONFIG_DIR", ""), ("COPILOT_HOME", "")];

    JsonObject Adapter(string tool, string settings, params string[] more)
    {
        var r = run.RunWith(run.Root, null, Env, ["adapter", tool, .. more]);
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        return (JsonObject)JsonNode.Parse(File.ReadAllText(Path.Combine(run.Home, settings)))!;
    }

    static JsonObject Hook(JsonObject settings, string evt, int at) => (JsonObject)settings["hooks"]![evt]![at]!["hooks"]![0]!;

    static string PowerShell => Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");

    /// <summary>Runs a hook as the AI tool would, in the repo, with the event on stdin.</summary>
    RunResult RunHook(JsonObject hook, string stdin)
    {
        if (hook["args"] is JsonArray args)
            return run.RunProgram(hook["command"]!.GetValue<string>(), repo, stdin, Env, args.Select(a => a!.GetValue<string>()).ToArray());
        if (OperatingSystem.IsWindows() && hook["powershell"] is JsonValue ps)
            return run.RunProgram(PowerShell, repo, stdin, Env, "-NoProfile", "-NonInteractive", "-Command", ps.GetValue<string>());
        return run.RunProgram("/bin/sh", repo, stdin, Env, "-c", hook["command"]!.GetValue<string>());
    }

    string Session() => new JsonObject { ["hook_event_name"] = "SessionStart", ["cwd"] = repo }.ToJsonString();

    /// <summary>What every session start hook in the settings prints, joined, for a session in a folder outside any repo that holds the repo app.</summary>
    string FolderSession(JsonObject settings, Func<string, string> text)
    {
        var src = Path.Combine(run.Home, "src");
        var app = Directory.CreateDirectory(Path.Combine(src, "app")).FullName;
        Machine.Run("git", app, "init", "-q");
        Machine.Run("git", app, "remote", "add", "origin", "git@example.com:acme/app.git");
        Write(Path.Combine(run.Home, ".config", "factory", "checkouts"), $"{run.Workspace}\tapp\t{app}\n");
        run.Write("knowledge/notices/linux.md", FactoryRun.Doc("type: notice", "title: Linux only", "status: active"));
        var said = "";
        for (var i = 0; i < settings["hooks"]!["SessionStart"]!.AsArray().Count; i++)
        {
            var r = RunHook(Hook(settings, "SessionStart", i), new JsonObject { ["hook_event_name"] = "SessionStart", ["cwd"] = src }.ToJsonString());
            Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
            said += text(r.Stdout);
        }
        Assert.Contains($"- app (footprint: none): {app}\n", said);
        return said;
    }

    static void HasEverything(string said)
    {
        foreach (var part in new[] { "Canary: WS-ALPHA", "Repos of the factory workspace", "Linux only" })
            Assert.Equal(2, said.Split(part).Length); // each once
    }

    string Edit(JsonObject input) => new JsonObject { ["hook_event_name"] = "PreToolUse", ["tool_name"] = "Write", ["cwd"] = repo, ["tool_input"] = input }.ToJsonString();

    [Fact]
    public void Claude_Code_hooks_run_and_need_no_shell_on_Windows()
    {
        var settings = Adapter("claude-code", Path.Combine(".claude", "settings.json"));
        var session = Hook(settings, "SessionStart", 0);
        var guard = Hook(settings, "PreToolUse", 0);
        if (OperatingSystem.IsWindows())
        {
            Assert.Equal(program, session["command"]!.GetValue<string>());
            Assert.Equal(["hook", "guard"], guard["args"]!.AsArray().Select(a => a!.GetValue<string>()));
            Assert.Equal(["hook", "repos"], Hook(settings, "SessionStart", 1)["args"]!.AsArray().Select(a => a!.GetValue<string>()));
        }
        else Assert.Null(session["args"]);

        var r = RunHook(session, Session());
        Assert.True(r.ExitCode == 0, r.Stderr);
        Assert.Contains("Canary: WS-ALPHA", r.Stdout);
        r = RunHook(guard, Edit(new JsonObject { ["file_path"] = Path.Combine(repo, "GLOSSARY.md") }));
        Assert.Equal(2, r.ExitCode);
        Assert.Equal(0, RunHook(guard, Edit(new JsonObject { ["file_path"] = Path.Combine(repo, "src", "main.c") })).ExitCode);

        HasEverything(FolderSession(settings, text => text));

        // Doctor reads the program and the name of either form.
        var doctor = run.RunWith(run.Root, null, Env, "doctor", "--check").Stdout;
        Assert.Contains($"  ok    hooks run {program}\n", doctor);
        Assert.DoesNotContain("adapter writes it", doctor);

        // Run again, each hook is there once; --remove takes them out, in this system's form.
        var file = Path.Combine(".claude", "settings.json");
        Assert.Equal(3, Adapter("claude-code", file)["hooks"]!["SessionStart"]!.AsArray().Count);
        Assert.Null(Adapter("claude-code", file, "--remove")["hooks"]);
    }

    [Fact]
    public void Copilot_hooks_run_and_the_guard_passes_when_its_program_is_gone()
    {
        var settings = Adapter("copilot", Path.Combine(".copilot", "settings.json"));
        var session = Hook(settings, "SessionStart", 0);
        var guard = Hook(settings, "PreToolUse", 0);
        Assert.Equal(OperatingSystem.IsWindows(), session["powershell"] is not null);
        Assert.Equal(!OperatingSystem.IsWindows(), session["command"] is not null);

        var r = RunHook(session, Session());
        Assert.True(r.ExitCode == 0, r.Stderr);
        Assert.Contains("Canary: WS-ALPHA", JsonNode.Parse(r.Stdout)!["additionalContext"]!.GetValue<string>());
        r = RunHook(guard, Edit(new JsonObject { ["path"] = "GLOSSARY.md" }));
        Assert.Equal(2, r.ExitCode);
        Assert.Equal("deny", JsonNode.Parse(r.Stdout)!["permissionDecision"]!.GetValue<string>());
        Assert.Equal(0, RunHook(guard, Edit(new JsonObject { ["path"] = "src/main.c" })).ExitCode);
        HasEverything(FolderSession(settings, text => JsonNode.Parse(text)!["additionalContext"]!.GetValue<string>()));
        var doctor = run.RunWith(run.Root, null, Env, "doctor", "--check").Stdout;
        Assert.Contains($"  ok    hooks run {program}\n", doctor);
        Assert.DoesNotContain("adapter writes it", doctor);

        File.Delete(program);
        Assert.Equal(0, RunHook(guard, Edit(new JsonObject { ["path"] = "GLOSSARY.md" })).ExitCode);
        r = run.RunWith(run.Root, null, Env, "doctor", "--check");
        Assert.Contains($"  FAIL  the hooks run {program}, which does not exist\n        fix: factory adapter copilot\n", r.Stdout);
    }
}

public class OurHookTests
{
    [Theory]
    [InlineData("""{ "type": "command", "command": "C:\\Users\\me\\.local\\bin\\factory.exe", "args": ["hook", "guard"] }""", "C:\\Users\\me\\.local\\bin\\factory.exe")]
    [InlineData("""{ "type": "command", "command": "C:\\Users\\me\\.local\\bin\\factory.exe", "args": ["hook", "repos"] }""", "C:\\Users\\me\\.local\\bin\\factory.exe")]
    [InlineData("""{ "type": "command", "powershell": "& 'C:\\f\\factory.exe' hook repos --json" }""", "C:\\f\\factory.exe")]
    [InlineData("""{ "type": "command", "powershell": "& 'C:\\f\\factory.exe' hook other --json" }""", null)]
    [InlineData("""{ "type": "command", "command": "node", "args": ["hook", "guard"] }""", null)]
    [InlineData("""{ "type": "command", "command": "C:\\factory.exe", "args": ["other"] }""", null)]
    [InlineData("""{ "type": "command", "powershell": "& 'C:\\Users\\o''brien\\.local\\bin\\factory.exe' hook session-start --json" }""", "C:\\Users\\o'brien\\.local\\bin\\factory.exe")]
    [InlineData("""{ "type": "command", "powershell": "if (Test-Path -LiteralPath 'C:\\f\\factory.exe') { & 'C:\\f\\factory.exe' hook guard --json; exit $LASTEXITCODE }" }""", "C:\\f\\factory.exe")]
    [InlineData("""{ "type": "command", "powershell": "& 'C:\\mine.exe' hook guard --json" }""", null)]
    [InlineData("""{ "type": "command", "command": "test ! -x /h/factory || /h/factory hook guard --json" }""", "/h/factory")]
    [InlineData("""{ "type": "command", "command": "\"/c/My Files/factory.exe\" hook notices" }""", "/c/My Files/factory.exe")]
    [InlineData("""{ "type": "command", "command": "mine.sh" }""", null)]
    public void The_program_of_each_form_is_read(string hook, string? program) =>
        Assert.Equal(program, Factory.Cli.Commands.AdapterCommand.OurProgram((JsonObject)JsonNode.Parse(hook)!));
}
