using System.Diagnostics;
using System.Security.Cryptography;
using Factory.Cli;
using Factory.Cli.Commands;

namespace Factory.Tests;

/// <summary>
/// install, doctor, init and env end to end, offline: a toolkit copy with its own lockfile,
/// a stub npm on PATH that "installs" stub backlog and openspec, and a local git repo as
/// the pinned skills. The real network install is <see cref="NetworkInstallTests"/>.
/// </summary>
public sealed class MachineCommandTests : IDisposable
{
    const string Version = "9.9.9";
    readonly FactoryRun run = new();
    readonly string toolkit, fakeBin, factoryHome, calls, skills, binary, rel;
    string skillsSha = "";

    public MachineCommandTests()
    {
        toolkit = Path.Combine(run.Root, "toolkit");
        fakeBin = Path.Combine(run.Root, "path");
        factoryHome = Path.Combine(run.Root, "fh");
        calls = Path.Combine(run.Root, "calls.log");
        skills = Path.Combine(run.Root, "skills-src");
        binary = Path.Combine(run.Root, "factory-bin");
        rel = Path.Combine(factoryHome, Version);
        if (Skip) return;

        // The toolkit: real docs and templates, a lockfile of its own.
        foreach (var d in new[] { "docs", "templates" }) CopyDir(Path.Combine(FactoryRun.ToolkitDir, d), Path.Combine(toolkit, d));
        File.Copy(Path.Combine(FactoryRun.ToolkitDir, "GLOSSARY.md"), Path.Combine(toolkit, "GLOSSARY.md"));
        Directory.CreateDirectory(Path.Combine(toolkit, "tools", "factory"));
        // The factory skills: a fixture skill, not a shipped one.
        Directory.CreateDirectory(Path.Combine(toolkit, "skills", "factory-hello"));
        File.WriteAllText(Path.Combine(toolkit, "skills", "factory-hello", "SKILL.md"), "---\nname: factory-hello\n---\n");

        // The pinned skills: a local repo with one commit.
        Directory.CreateDirectory(skills);
        Git(skills, "init", "-q");
        File.WriteAllText(Path.Combine(skills, "README.md"), "skills\n");
        Git(skills, "add", ".");
        Git(skills, "-c", "user.email=t@t", "-c", "user.name=t", "commit", "-qm", "skills");
        skillsSha = Git(skills, "rev-parse", "HEAD").Trim();

        // The binary install copies; its sha256 goes in the lockfile only where a test says so.
        Stub(binary, "echo stub factory");
        WriteLock(binarySha: "0000");

        // npm ci installs package.json's dependencies (optional ones unless --omit=optional) by writing
        // each one's package.json and a .bin link to a stub tool; a package named broken fails.
        Directory.CreateDirectory(fakeBin);
        Stub(Path.Combine(fakeBin, "npm"), """
            [ "$1" = -v ] && { echo 10.0.0; exit 0; }
            echo "npm $*" >> "$CALLS"
            [ "$1" = ci ] || exit 1
            prefix=; omit=
            while [ $# -gt 0 ]; do case $1 in --prefix) prefix=$2; shift ;; --omit=optional) omit=1 ;; esac; shift; done
            rm -rf "$prefix/node_modules"
            exec node -e '
              const fs = require("fs"), [prefix, omit] = process.argv.slice(1);
              const pkg = JSON.parse(fs.readFileSync(prefix + "/package.json", "utf8"));
              const deps = [[pkg.dependencies || {}, false], [omit ? {} : pkg.optionalDependencies || {}, true]];
              fs.mkdirSync(prefix + "/node_modules/.bin", { recursive: true });
              for (const [list, optional] of deps) for (const [name, version] of Object.entries(list)) {
                if (name === "broken") { if (optional) continue; process.exit(1); }
                fs.mkdirSync(prefix + "/node_modules/" + name, { recursive: true });
                fs.writeFileSync(prefix + "/node_modules/" + name + "/package.json", JSON.stringify({ name, version }));
                fs.writeFileSync(prefix + "/node_modules/.bin/" + name, "#!/bin/sh\nexec \"$STUBS/" + name + "\" \"$@\"\n", { mode: 0o755 });
              }' "$prefix" "$omit"
            """);
        // backlog init writes a config with the task prefix; openspec keeps registered stores in a file.
        var stubs = Path.Combine(run.Root, "stubs");
        Directory.CreateDirectory(stubs);
        Stub(Path.Combine(stubs, "backlog"), """
            echo "backlog $*" >> "$CALLS"
            case $1 in
              init) p=; while [ $# -gt 0 ]; do [ "$1" = --task-prefix ] && p=$2; shift; done
                    mkdir -p backlog && printf 'task_prefix: "%s"\n' "$p" > backlog/config.yml ;;
              task) echo '{"tasks":[]}' ;;
              decision) echo '{"decisions":[]}' ;;
            esac
            """);
        Stub(Path.Combine(stubs, "openspec"), """
            echo "openspec $*" >> "$CALLS"
            reg="$STUBS/registered"
            case "$1 $2" in
              "store setup") mkdir -p "$5/openspec/specs" "$5/.openspec-store" && : > "$5/.openspec-store/store.yaml" ;;
              "store list") printf '{"stores":['; sep=
                  [ -f "$reg" ] && while IFS='	' read -r id root; do printf '%s{"id":"%s","root":"%s"}' "$sep" "$id" "$root"; sep=,; done < "$reg"
                  printf ']}\n' ;;
              "store register") printf '%s\t%s\n' "$5" "$3" >> "$reg" ;;
              "list --specs") echo '{"specs":[]}' ;;
              "list --json"|"list "*) echo '{"changes":[]}' ;;
              "validate --all") echo '{"items":[]}' ;;
            esac
            """);
    }

    public void Dispose() => run.Dispose();

    // The stubs are shell scripts, so these tests skip on Windows.
    static bool Skip => OperatingSystem.IsWindows();

    void WriteLock(string binarySha, string packages = "")
    {
        // The npm package.json and lock install reads: backlog and openspec, plus any optional extra.
        var npm = Path.Combine(toolkit, "tools", "factory", "npm");
        Directory.CreateDirectory(npm);
        var optional = packages.Contains("broken") ? "\"broken\": \"1.0.0\"" : "";
        File.WriteAllText(Path.Combine(npm, "package.json"),
            $"{{ \"dependencies\": {{ \"backlog\": \"1.2.3\", \"openspec\": \"2.0.0\" }}, \"optionalDependencies\": {{ {optional} }} }}\n");
        File.WriteAllText(Path.Combine(npm, "package-lock.json"), $"{{ \"lockfileVersion\": 3, \"optional\": \"{optional.Replace("\"", "")}\" }}\n");

        File.WriteAllText(Path.Combine(toolkit, Toolkit.LockFile), $"""
            # test lockfile
            toolkit: {Version}
            node: 18.0.0
            packages:
              - name: backlog
                npm: backlog
                version: 1.2.3
                bin: backlog
                required: true
              - name: openspec
                npm: "openspec"
                version: 2.0.0
                bin: openspec
                required: true
            {packages}
            skills:
              - name: test-skills
                git: {skills}
                sha: {skillsSha}
                required: true
            binaries:
              - platform: {Release.Platform()}
                url: https://example.com/factory
                sha256: {binarySha}

            """);
    }

    RunResult Factory(params string[] args) => FactoryIn(run.Root, args);

    RunResult FactoryIn(string cwd, params string[] args) => run.RunWith(cwd, null, Env, args);

    (string, string)[] Env =>
    [
        ("FACTORY_TOOLKIT_DIR", toolkit), ("FACTORY_HOME", factoryHome), ("FACTORY_BIN", binary),
        ("CALLS", calls), ("STUBS", Path.Combine(run.Root, "stubs")),
        ("PATH", ToolFreePath.After(fakeBin)),
    ];

    string WorkspacesList => Path.Combine(run.Home, ".config", "factory", "workspaces");

    void Install() => Assert.Equal(0, Factory("install").ExitCode);

    [Fact]
    public void Install_puts_every_tool_in_the_release_and_again_is_a_no_op()
    {
        if (Skip) return;
        var r = Factory("install");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"Installing toolkit {Version} into {rel}", r.Stdout);
        Assert.Contains("  ok    backlog 1.2.3\n", r.Stdout);
        Assert.Contains($"  ok    test-skills {skillsSha[..7]}\n", r.Stdout);
        Assert.Contains("  warn  factory binary is a local build", r.Stdout);
        Assert.Contains(!OperatingSystem.IsWindows() ? "eval \"$(factory env)\"" : $"eval \"$({rel}/bin/factory env)\"", r.Stdout);
        foreach (var f in new[] { "bin/backlog", "bin/openspec", "bin/factory", "toolkit/docs/conventions.md", "toolkit/docs/bridges.md", "toolkit/templates/workspace/CLAUDE.md",
                     "toolkit/tools/factory/.build/factory", "toolkit/tools/factory/.build/factory.local-build", "skills/test-skills/README.md",
                     "toolkit/skills/factory-hello/SKILL.md" })
            Assert.True(File.Exists(Path.Combine(rel, f)), f);
        Assert.Equal(Path.Combine(rel, "toolkit", "tools", "factory", ".build", "factory"), new FileInfo(Path.Combine(rel, "bin", "factory")).LinkTarget);

        r = Factory("install");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  ok    backlog 1.2.3 already installed", r.Stdout);
        Assert.Contains($"  ok    test-skills {skillsSha[..7]} already checked out", r.Stdout);
        Assert.Single(File.ReadAllLines(calls), l => l.StartsWith("npm ci", StringComparison.Ordinal));
        Assert.True(File.Exists(Path.Combine(rel, "toolkit", "tools", "factory", "npm", "package-lock.json")));
    }

    string LauncherFile => Path.Combine(run.Home, ".local", "bin", "factory");

    [Fact]
    public void Install_writes_the_launcher_and_leaves_anything_else_there_alone()
    {
        if (OperatingSystem.IsWindows()) return;
        var r = Factory("install");
        Assert.Contains($"  ok    launcher {LauncherFile}\n", r.Stdout);
        Assert.Contains("  export PATH=\"$HOME/.local/bin:$PATH\"\n", r.Stdout);
        var ours = File.ReadAllText(LauncherFile);
        // It runs the release just installed.
        r = run.RunAt(LauncherFile, [.. Env, ("FACTORY_TOOLKIT_DIR", "")], "version");
        Assert.Equal((0, "stub factory\n"), (r.ExitCode, r.Stdout));

        // Older: replaced. Newer (another release wrote it), another program, a link: kept.
        File.WriteAllText(LauncherFile, ours.Replace("# factory-launcher 1\n", "# factory-launcher 0\n"));
        Install();
        Assert.Equal(ours, File.ReadAllText(LauncherFile));
        var newer = ours.Replace("# factory-launcher 1\n", "# factory-launcher 99\n");
        File.WriteAllText(LauncherFile, newer);
        Install();
        Assert.Equal(newer, File.ReadAllText(LauncherFile));
        File.WriteAllText(LauncherFile, "#!/bin/sh\necho mine\n");
        r = Factory("install");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"  warn  {LauncherFile} is not the factory's launcher; left as it is\n", r.Stdout);
        Assert.Contains($"eval \"$({rel}/bin/factory env)\"", r.Stdout);
        Assert.Equal("#!/bin/sh\necho mine\n", File.ReadAllText(LauncherFile));
        File.Delete(LauncherFile);
        var target = Path.Combine(run.Root, "target");
        File.WriteAllText(target, ours.Replace("# factory-launcher 1\n", "# factory-launcher 0\n"));
        File.CreateSymbolicLink(LauncherFile, target);
        Install();
        Assert.Contains("# factory-launcher 0\n", File.ReadAllText(target));
    }

    [Fact]
    public void Doctor_checks_the_launcher_and_path_without_failing()
    {
        if (OperatingSystem.IsWindows()) return;
        Install();
        var r = Factory("doctor", "--check");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"  ok    {LauncherFile}\n", r.Stdout);
        Assert.Contains("  warn  ~/.local/bin is not on PATH", r.Stdout);
        Assert.Contains("add to your shell profile: export PATH=\"$HOME/.local/bin:$PATH\"\n", r.Stdout);
        var onPath = Env.Select(e => e.Item1 == "PATH" ? ("PATH", e.Item2 + ":" + Path.GetDirectoryName(LauncherFile)) : e).ToArray();
        Assert.DoesNotContain("is not on PATH", run.RunWith(run.Root, null, onPath, "doctor", "--check").Stdout);

        File.Delete(LauncherFile);
        r = Factory("doctor", "--check");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"  warn  {LauncherFile} is missing\n", r.Stdout);
        Assert.False(File.Exists(LauncherFile));
        Assert.Equal(0, Factory("doctor", "--yes").ExitCode);
        Assert.True(File.Exists(LauncherFile));

        File.WriteAllText(LauncherFile, "mine\n");
        r = Factory("doctor", "--yes");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"  warn  {LauncherFile} is not the factory's launcher", r.Stdout);
        Assert.Equal("mine\n", File.ReadAllText(LauncherFile));
    }

    [Fact]
    public void Install_reports_a_failed_package_and_skips_optional_ones_when_asked()
    {
        if (Skip) return;
        WriteLock("0000", """
              - name: broken
                npm: broken
                version: 1.0.0
                bin: broken
                required: false
            """);
        var r = Factory("install", "--skip-optional");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  skip  broken (optional)", r.Stdout);
        Assert.StartsWith("npm ci --prefix", File.ReadAllLines(calls).Last());
        // Never --omit=optional: that also drops the required tools' own optional dependencies (backlog.md's platform binary).
        Assert.DoesNotContain("--omit", File.ReadAllLines(calls).Last());
        Assert.False(File.Exists(Path.Combine(rel, "bin", "broken")) || new FileInfo(Path.Combine(rel, "bin", "broken")).LinkTarget is not null);
        r = Factory("install");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  warn  broken 1.0.0 (optional): npm install failed", r.Stdout);
        Assert.Equal(1, Factory("install", "--bogus").ExitCode);
    }

    [Fact]
    public void Install_without_a_binary_says_how_to_get_one()
    {
        if (Skip) return;
        File.Delete(binary);
        var r = Factory("install");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("install: no factory binary; run: sh", r.Stderr);
    }

    [Fact]
    public void Env_prints_sh_and_pwsh_lines()
    {
        if (Skip) return;
        Directory.CreateDirectory(rel); // env refuses a release that is not installed (MissingReleaseTests)
        var r = Factory("env");
        Assert.Equal((0, $"export FACTORY_RELEASE=\"{rel}\"\nexport PATH=\"{rel}/bin:$PATH\"\n"), (r.ExitCode, r.Stdout));
        r = Factory("env", "--shell", "pwsh");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"$env:FACTORY_RELEASE = '{rel}'", r.Stdout);
        Assert.Contains($"$env:PATH = '{rel}/bin' + [IO.Path]::PathSeparator + $env:PATH", r.Stdout);
        Assert.Equal(1, Factory("env", "--shell", "fish").ExitCode);
    }

    [Fact]
    public void Doctor_before_install_fails_and_names_the_fix()
    {
        if (Skip) return;
        var r = Factory("doctor", "--check");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("  warn  no factory.yml here or above; checking tools only", r.Stdout);
        Assert.Contains("  FAIL  backlog 1.2.3 missing", r.Stdout);
        Assert.Contains("tools/factory/factory install", r.Stdout);
        Assert.EndsWith("Problems found.\n", r.Stdout);
    }

    [Fact]
    public void Doctor_yes_installs_what_is_missing()
    {
        if (Skip) return;
        var r = Factory("doctor", "--yes");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  ok    backlog 1.2.3\n", r.Stdout);
        Assert.Equal(0, Factory("doctor", "--check").ExitCode);
    }

    [Fact]
    public void Doctor_checks_the_binary_against_the_lockfile()
    {
        if (Skip) return;
        Install();
        var r = Factory("doctor", "--check");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  warn  factory binary is a local build; sha256 not checked", r.Stdout);

        // The release's own binary: its sha256 is the lockfile's.
        File.Delete(Path.Combine(rel, "toolkit", "tools", "factory", ".build", "factory.local-build"));
        WriteLock(Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(binary))));
        r = Factory("doctor", "--check");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"  ok    factory binary {Release.Platform()} (sha256 matches)", r.Stdout);
        Assert.EndsWith("All good.\n", r.Stdout);

        File.AppendAllText(Path.Combine(rel, "toolkit", "tools", "factory", ".build", "factory"), "x");
        r = Factory("doctor", "--check");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("  FAIL  factory binary sha256 does not match the lockfile", r.Stdout);
    }

    [Fact]
    public void Doctor_fails_when_a_pinned_tool_is_installed_but_does_not_run()
    {
        if (Skip) return;
        Install();
        Assert.Equal(0, Factory("doctor", "--check").ExitCode);

        // backlog's package and link are in place at the pinned version, but the program behind them is gone.
        File.Delete(Path.Combine(run.Root, "stubs", "backlog"));
        var r = Factory("doctor", "--check");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("  FAIL  backlog 1.2.3 is installed but does not run (backlog --version fails)", r.Stdout);
        Assert.Contains("  ok    openspec 2.0.0\n", r.Stdout);
        Assert.Contains("tools/factory/factory install", r.Stdout);
    }

    [Fact]
    public void Doctor_reports_a_bad_kind_and_a_toolkit_mismatch()
    {
        if (Skip) return;
        Install();
        var ws = Path.Combine(run.Root, "w");
        Directory.CreateDirectory(ws);
        File.WriteAllText(Path.Combine(ws, "factory.yml"), $"kind: solo\ntoolkit: {Version}\n");
        var r = Factory("doctor", "--check", "--workspace", ws);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("  FAIL  kind must be personal, team or org (found 'solo')", r.Stdout);

        File.WriteAllText(Path.Combine(ws, "factory.yml"), "kind: team\ntoolkit: 0.0.0-other\n");
        r = Factory("doctor", "--check", "--workspace", ws);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains($"  FAIL  workspace wants toolkit 0.0.0-other; this factory is {Version}", r.Stdout);
        Assert.Contains("install toolkit 0.0.0-other, or change 'toolkit:' in factory.yml to upgrade", r.Stdout);

        Assert.Equal(1, Factory("doctor", "--check", "--workspace", run.Root).ExitCode);
    }

    [Fact]
    public void Doctor_resolves_a_referenced_store_through_the_registry()
    {
        if (Skip) return;
        Install();
        // A local bare repo stands in for the team's store; no network.
        var origin = Path.Combine(run.Root, "org-platform.git");
        Directory.CreateDirectory(origin);
        Git(origin, "init", "-q", "--bare");
        var clone = Path.Combine(run.Root, "my-clone");
        Git(run.Root, "clone", "-q", origin, clone);
        var ws = Path.Combine(run.Root, "w");
        Directory.CreateDirectory(ws);
        File.WriteAllText(Path.Combine(ws, "factory.yml"),
            $"kind: team\ntoolkit: {Version}\nstores:\n  - id: org-platform\n    git: {origin}\n    ref: v2\n");

        // Not registered: --check names both fixes, clones nothing and fails.
        var r = Factory("doctor", "--check", "--workspace", ws);
        Assert.Equal(1, r.ExitCode);
        var dir = Path.Combine(factoryHome, "stores", "org-platform");
        Assert.Contains("  FAIL  org-platform not registered\n", r.Stdout);
        Assert.Contains($"        fix: git clone --branch v2 {origin} {dir}, then openspec store register {dir} --id org-platform\n", r.Stdout);
        Assert.Contains("        or, for a clone you already have: openspec store register <folder> --id org-platform\n", r.Stdout);
        Assert.False(Directory.Exists(dir));

        // Registered at an existing clone of the URL: fine.
        File.WriteAllText(Path.Combine(run.Root, "stubs", "registered"), $"org-platform\t{clone}\n");
        r = Factory("doctor", "--check", "--workspace", ws);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"  ok    org-platform registered at {clone}\n", r.Stdout);
        Assert.DoesNotContain("has origin", r.Stdout);

        // A clone of another repo: a failure naming both URLs and the fixes, with no word on freshness.
        Git(clone, "remote", "set-url", "origin", "https://example.com/other.git");
        foreach (var mode in new[] { "--check", "--yes" })
        {
            r = Factory("doctor", mode, "--workspace", ws);
            Assert.Equal(1, r.ExitCode);
            Assert.Contains($"  FAIL  org-platform is registered at {clone}, a clone of https://example.com/other.git, but factory.yml lists {origin}\n", r.Stdout);
            Assert.Contains("give this store another id in factory.yml", r.Stdout);
            Assert.Contains("openspec store unregister org-platform, then run doctor again\n", r.Stdout);
            Assert.DoesNotContain("freshness", r.Stdout);
            Assert.DoesNotContain("ok    org-platform", r.Stdout);
        }

        // The SSH and HTTPS forms of one repo are the same.
        File.WriteAllText(Path.Combine(ws, "factory.yml"),
            $"kind: team\ntoolkit: {Version}\nstores:\n  - id: org-platform\n    git: git@example.com:other.git\n");
        r = Factory("doctor", "--check", "--workspace", ws);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"  ok    org-platform registered at {clone}\n", r.Stdout);
    }

    [Fact]
    public void Doctor_clones_a_missing_referenced_store_at_its_ref()
    {
        if (Skip) return;
        Install();
        // The team's store: v2 is tagged, then main moves on.
        var origin = Path.Combine(run.Root, "org-platform.git");
        var work = Path.Combine(run.Root, "work");
        Directory.CreateDirectory(origin);
        Git(origin, "init", "-q", "--bare");
        Git(run.Root, "clone", "-q", origin, work);
        Directory.CreateDirectory(Path.Combine(work, "openspec", "specs"));
        File.WriteAllText(Path.Combine(work, "openspec", "specs", "README.md"), "v2\n");
        Git(work, "add", ".");
        Git(work, "-c", "user.email=t@t", "-c", "user.name=t", "commit", "-qm", "v2");
        Git(work, "tag", "v2");
        var v2 = Git(work, "rev-parse", "HEAD").Trim();
        File.WriteAllText(Path.Combine(work, "openspec", "specs", "README.md"), "v3\n");
        Git(work, "-c", "user.email=t@t", "-c", "user.name=t", "commit", "-qam", "v3");
        Git(work, "push", "-q", "origin", "HEAD", "v2");

        var ws = Path.Combine(run.Root, "w");
        Directory.CreateDirectory(ws);
        File.WriteAllText(Path.Combine(ws, "factory.yml"),
            $"kind: team\ntoolkit: {Version}\nstores:\n  - id: org-platform\n    git: {origin}\n    ref: v2\n");
        var dir = Path.Combine(factoryHome, "stores", "org-platform");

        // Declined (no terminal to ask): nothing cloned, both fixes named, a problem.
        var r = Factory("doctor", "--workspace", ws);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("  FAIL  org-platform not registered\n", r.Stdout);
        Assert.Contains("        or, for a clone you already have:", r.Stdout);
        Assert.False(Directory.Exists(dir));

        // --yes is no one's agreement to a clone: the same.
        r = Factory("doctor", "--yes", "--workspace", ws);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("  FAIL  org-platform not registered\n", r.Stdout);
        Assert.Contains($"        fix: git clone --branch v2 {origin} {dir}", r.Stdout);
        Assert.False(Directory.Exists(dir));

        // A person's yes in a terminal: cloned at v2, registered, and fine from then on.
        if (!FactoryRun.HasTerminal) return;
        r = run.RunInTerminal("n\n", Env, "doctor", "--workspace", ws);
        Assert.Equal(1, r.ExitCode);
        Assert.False(Directory.Exists(dir));
        r = run.RunInTerminal("y\n", Env, "doctor", "--workspace", ws);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"Clone OpenSpec store org-platform from {origin} at v2 into {dir} and register it? [y/N]", r.Stdout);
        Assert.Contains($"  ok    org-platform cloned into {dir} and registered\n", r.Stdout);
        Assert.Equal(v2, Git(dir, "rev-parse", "HEAD").Trim());
        Assert.Contains($"openspec store register {dir} --id org-platform --yes", File.ReadAllText(calls));
        r = Factory("doctor", "--check", "--workspace", ws);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"  ok    org-platform registered at {dir}\n", r.Stdout);
    }

    [Fact]
    public void Doctor_reports_how_far_a_referenced_store_is_behind_and_changes_nothing()
    {
        if (Skip) return;
        Install();
        var origin = Path.Combine(run.Root, "org-platform.git");
        var work = Path.Combine(run.Root, "work");
        Directory.CreateDirectory(origin);
        Git(origin, "init", "-q", "--bare", "-b", "main");
        Git(run.Root, "clone", "-q", origin, work);
        void Commit(string msg)
        {
            File.WriteAllText(Path.Combine(work, "spec.md"), msg + "\n");
            Git(work, "add", ".");
            Git(work, "-c", "user.email=t@t", "-c", "user.name=t", "commit", "-qm", msg);
            Git(work, "push", "-q", "origin", "HEAD:main");
        }
        Commit("one");
        var clone = Path.Combine(run.Root, "my-clone");
        Git(run.Root, "clone", "-q", origin, clone);
        var head = Git(clone, "rev-parse", "HEAD").Trim();
        File.WriteAllText(Path.Combine(run.Root, "stubs", "registered"), $"org-platform\t{clone}\n");
        var ws = Path.Combine(run.Root, "w");
        Directory.CreateDirectory(ws);
        File.WriteAllText(Path.Combine(ws, "factory.yml"), $"kind: team\ntoolkit: {Version}\nstores:\n  - id: org-platform\n    git: {origin}\n");

        var r = Factory("doctor", "--workspace", ws);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  ok    org-platform is up to date with main\n", r.Stdout);

        Commit("two"); Commit("three"); Commit("four");
        r = Factory("doctor", "--workspace", ws);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"  warn  org-platform is 3 commit(s) behind main: pull in {clone} when you are ready (doctor never changes the clone)\n", r.Stdout);
        Assert.Equal(head, Git(clone, "rev-parse", "HEAD").Trim());
        Assert.Equal("main", Git(clone, "rev-parse", "--abbrev-ref", "HEAD").Trim());
        Assert.Equal("", Git(clone, "status", "--porcelain").Trim());

        // --check contacts no remote: a commit it has not fetched stays unfetched.
        Commit("five");
        var fetched = Git(clone, "rev-parse", "origin/main").Trim();
        r = Factory("doctor", "--check", "--workspace", ws);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("org-platform: freshness not checked (--check contacts no remote)\n", r.Stdout);
        Assert.Equal(fetched, Git(clone, "rev-parse", "origin/main").Trim());

        // Offline: the remote is gone. A warning, not a failure.
        Directory.Move(origin, origin + ".away");
        r = Factory("doctor", "--workspace", ws);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  warn  org-platform: freshness not checked: git fetch from origin failed\n", r.Stdout);
    }

    [Fact]
    public void Doctor_finds_the_workspace_from_a_subfolder_and_registers_its_store()
    {
        if (Skip) return;
        Install();
        var ws = Path.Combine(run.Root, "w");
        Directory.CreateDirectory(Path.Combine(ws, "sub"));
        Directory.CreateDirectory(Path.Combine(ws, "targets", "app-a"));
        File.WriteAllText(Path.Combine(ws, "factory.yml"),
            $"kind: team\ntoolkit: {Version}\nstores:\n  - id: app-a\n    path: targets/app-a   # a store\n  - id: gone\n    path: targets/gone\n");

        var r = FactoryIn(Path.Combine(ws, "sub"), "doctor", "--check");
        Assert.Equal(1, r.ExitCode);
        Assert.Contains($"  ok    {Paths.Real(ws)}/factory.yml", r.Stdout);
        Assert.Contains("  FAIL  app-a not registered", r.Stdout);
        Assert.Contains($"        fix: openspec store register {Paths.Real(ws)}/targets/app-a --id app-a", r.Stdout);
        Assert.Contains("  FAIL  store gone: folder not found:", r.Stdout);

        File.WriteAllText(Path.Combine(ws, "factory.yml"), $"kind: team\ntoolkit: {Version}\nstores:\n  - id: app-a\n    path: targets/app-a\n");
        r = Factory("doctor", "--yes", "--workspace", ws);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  ok    app-a registered", r.Stdout);
        r = Factory("doctor", "--check", "--workspace", ws);
        Assert.Equal(0, r.ExitCode);
        Assert.EndsWith("All good.\n", r.Stdout);
    }

    [Fact]
    public void Init_before_install_fails()
    {
        if (Skip) return;
        var r = Factory("init", Path.Combine(run.Root, "early"));
        Assert.Equal(1, r.ExitCode);
        Assert.Contains("backlog is not installed", r.Stderr);
    }

    [Fact]
    public void Init_creates_a_workspace_that_passes_doctor_index_and_refresh()
    {
        if (Skip) return;
        Install();
        var n = Path.Combine(run.Root, "new-ws");
        var r = Factory("init", n);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("this is the default workspace on this machine", r.Stdout);
        Assert.Contains("  ok    backlog init (task IDs NW-1, -2, ...)", r.Stdout);
        Assert.Contains("task_prefix: \"nw\"", File.ReadAllText(Path.Combine(n, "backlog", "config.yml")));
        var claude = File.ReadAllText(Path.Combine(n, "CLAUDE.md"));
        // Toolkit files are named through the CLI, so an upgrade leaves this file as it is (change factory-launcher).
        Assert.Contains("run `factory path docs/workflow.md`, then read the file it prints", claude);
        Assert.Contains("`eval \"$(factory env)\"`", claude);
        Assert.DoesNotContain(factoryHome, claude);
        Assert.DoesNotContain(Version, claude);
        Assert.DoesNotContain("{{", claude);
        Assert.Contains("outward-facing actions** (pushing", claude);
        Assert.DoesNotContain("straight to `main`", claude);
        // Agents read a repo's map before its code and refresh it after a structural slice (change groma-maps).
        Assert.Contains("run `groma view --plain`", claude);
        Assert.Contains("run `factory map <repo>`", claude);
        // Every task has a need and a checkable criterion, and the template it points to is in the release (change task-template).
        Assert.Contains("a description that gives the need and at least one acceptance criterion a reviewer can check", claude);
        Assert.Contains("read `templates/task.md` in the toolkit", claude);
        Assert.Contains("**Before working on a task, run `factory work <id>`**, also when you move to another repo's task", claude);
        Assert.True(File.Exists(Path.Combine(rel, "toolkit", "templates", "task.md")));
        // A rule the person gives goes in the workspace's files, not only in the agent's memory (change rules-not-in-memory).
        Assert.Contains("**Nothing lasting lives only in chat or in your own memory.**", claude);
        Assert.Contains("a rule or preference that later sessions need, write it in a file the workspace carries", claude);
        // Where to start for each thing a session is given (change start-points-template).
        var start = claude[claude.IndexOf("\n## Start points\n", StringComparison.Ordinal)..claude.IndexOf("\n## Toolkit\n", StringComparison.Ordinal)];
        foreach (var row in new[]
        {
            "| nothing, or `continue` | `factory next`", "| a task | `backlog task view <id> --plain`",
            "| a change | `factory links change:<name>`", "| a decision or knowledge doc | `factory links <decision-n or path>`",
            "| a topic, no item | `knowledge/index.md` (rule 10), `backlog search <words> --plain`",
            "| a registered repo's code | `groma view --plain` to find the element, then `groma view <element-id> --plain`",
        })
            Assert.Contains("\n" + row, start);
        Assert.DoesNotContain("{{", claude);
        foreach (var f in new[] { "knowledge/repos/.gitkeep", "targets/.gitkeep", "GLOSSARY.md", "knowledge/index.md", ".factory/rendered" })
            Assert.True(File.Exists(Path.Combine(n, f)), f);
        Assert.StartsWith($"# Workspace settings.", File.ReadAllText(Path.Combine(n, "factory.yml")));
        Assert.Contains("kind: personal", File.ReadAllText(Path.Combine(n, "factory.yml")));
        Assert.Equal([Paths.Real(n)], File.ReadAllLines(WorkspacesList));   // init records the path with links resolved (macOS temp is under a link)

        Assert.Contains("Every rendered file is current", Factory("refresh", "--check", "--workspace", n).Stdout);
        Assert.EndsWith("All good.\n", Factory("doctor", "--check", "--workspace", n).Stdout);
        Assert.Contains("up to date", Factory("index", "--check", "--workspace", n).Stdout);
    }

    [Fact]
    public void Init_on_a_workspace_only_lists_it()
    {
        if (Skip) return;
        Install();
        var n = Path.Combine(run.Root, "new-ws");
        Assert.Equal(0, Factory("init", n).ExitCode);
        var before = Snapshot(n);
        var r = Factory("init", n);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("nothing in it changes", r.Stdout);
        Assert.Contains("already in", r.Stdout);
        Assert.Equal(before, Snapshot(n));
        Assert.Equal([Paths.Real(n)], File.ReadAllLines(WorkspacesList));   // init records the path with links resolved (macOS temp is under a link)

        r = Factory("init", "--kind", "team", "--prefix", "tw", Path.Combine(run.Root, "team-ws"));
        Assert.Equal(0, r.ExitCode);
        Assert.Contains($"default workspace stays {Paths.Real(n)}", r.Stdout);
    }

    [Fact]
    public void Init_writes_the_playbook_rule()
    {
        if (Skip) return;
        Install();
        var n = Path.Combine(run.Root, "pb-ws");
        Assert.Equal(0, Factory("init", n).ExitCode);
        var claude = File.ReadAllText(Path.Combine(n, "CLAUDE.md"));
        Assert.Contains("Follow the playbook in test, release and operate", claude);
        Assert.Contains("`targets/<repo>/agents/playbook.md` at `footprint: none`", claude);
        Assert.Contains("`docs/agents/playbook.md` in the repo at `specs` and `full`", claude);
        Assert.Contains("the repo's wins", claude);
        Assert.Contains("an action it does not mention keeps the ask-first rule", claude);
        Assert.Contains("never widens a repo's footprint or overrides its team's rules", claude);
        Assert.Contains("Never stop only because there is no playbook", claude);
        // The rest is in the toolkit doc the rule sends agents to.
        Assert.Contains("read `docs/workflow.md` §1 in the toolkit", claude);
        Assert.Contains("writes one only on a yes", File.ReadAllText(Path.Combine(FactoryRun.ToolkitDir, "docs", "workflow.md")));
    }

    [Fact]
    public void Init_makes_a_team_workspace_its_own_store()
    {
        if (Skip) return;
        Install();
        var t = Path.Combine(run.Root, "Team WS");
        var r = Factory("init", "--kind", "team", "--prefix", "tw", t);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("  ok    OpenSpec store team-ws in openspec/", r.Stdout);
        Assert.True(Directory.Exists(Path.Combine(t, "architecture")));
        Assert.Contains("stores:              # OpenSpec stores to register on each machine: id and path, or id and git (another workspace's store)\n  - id: team-ws\n    path: .", File.ReadAllText(Path.Combine(t, "factory.yml")));
        r = Factory("doctor", "--yes", "--workspace", t);
        Assert.Contains("  ok    team-ws registered", r.Stdout);
    }

    [Fact]
    public void Init_writes_names_with_sed_metacharacters_as_given()
    {
        if (Skip) return;
        Install();
        var r = Factory("init", "--name", "R&D", "--prefix", "rd", Path.Combine(run.Root, "rd"));
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("# R&D", File.ReadAllText(Path.Combine(run.Root, "rd", "GLOSSARY.md")));
        r = Factory("init", "--name", "a|b", Path.Combine(run.Root, "ab"));
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("# a|b", File.ReadAllText(Path.Combine(run.Root, "ab", "GLOSSARY.md")));
        Assert.Contains("task IDs AB-1", r.Stdout);
    }

    [Fact]
    public void Init_refuses_a_busy_folder_and_bad_prefixes()
    {
        if (Skip) return;
        Install();
        var busy = Path.Combine(run.Root, "busy");
        Directory.CreateDirectory(busy);
        File.WriteAllText(Path.Combine(busy, "file"), "");
        Assert.Contains("not empty", Factory("init", busy).Stderr);
        Assert.Contains("reserved", Factory("init", "--prefix", "doc", Path.Combine(run.Root, "x")).Stderr);
        Assert.Contains("letters only", Factory("init", "--prefix", "a1", Path.Combine(run.Root, "y")).Stderr);
        Assert.Contains("--kind must be", Factory("init", "--kind", "solo", Path.Combine(run.Root, "z")).Stderr);
        Assert.Contains("usage", Factory("init").Stderr);
    }

    [Theory]
    [InlineData("personal-factory", "pf")]
    [InlineData("Acme", "acme")]
    [InlineData("R&D lab", "rdl")]
    [InlineData("ws2", "ws")]
    public void Default_prefix_is_the_initials_of_a_multi_word_name(string name, string prefix) =>
        Assert.Equal(prefix, InitCommand.DefaultPrefix(name));

    [Theory]
    [InlineData("Team WS", "team-ws")]
    [InlineData("-Acme  Org-", "acme-org")]
    [InlineData("R&D 2", "r-d-2")]
    public void Store_id_is_the_name_in_kebab_case(string name, string id) =>
        Assert.Equal(id, InitCommand.StoreId(name));

    static string Snapshot(string dir) => string.Join('\n', Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories)
        .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}.git{Path.DirectorySeparatorChar}"))
        .Order(StringComparer.Ordinal).Select(f => f + " " + File.ReadAllText(f).GetHashCode()));

    static void Stub(string path, string body)
    {
        File.WriteAllText(path, "#!/bin/sh\n" + body + "\n");
        FactoryRun.MakeExecutable(path);
    }

    static void CopyDir(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var f in Directory.EnumerateFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
        foreach (var d in Directory.EnumerateDirectories(from)) CopyDir(d, Path.Combine(to, Path.GetFileName(d)));
    }

    static string Git(string dir, params string[] args)
    {
        var psi = new ProcessStartInfo("git") { WorkingDirectory = dir, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var stdout = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return stdout;
    }
}

/// <summary>The npm package.json the toolkit ships pins exactly what factory.lock.yml does.</summary>
public class NpmLockTests
{
    [Fact]
    public void Npm_package_json_and_lock_match_the_lockfile()
    {
        var lk = Lockfile.Load(Path.Combine(FactoryRun.ToolkitDir, Toolkit.LockFile));
        var npm = Path.Combine(FactoryRun.ToolkitDir, "tools", "factory", "npm");
        using var pkg = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(npm, "package.json")));
        using var lockJson = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(npm, "package-lock.json")));
        var locked = lockJson.RootElement.GetProperty("packages");
        var expected = new List<string>();
        foreach (var p in lk.Packages)
        {
            var section = pkg.RootElement.GetProperty(p.Required ? "dependencies" : "optionalDependencies");
            Assert.True(section.TryGetProperty(p.Npm, out var v) && v.GetString() == p.Version, $"{p.Npm} {p.Version} in package.json");
            Assert.Equal(p.Version, locked.GetProperty("node_modules/" + p.Npm).GetProperty("version").GetString());
            expected.Add(p.Npm);
        }
        var listed = new[] { "dependencies", "optionalDependencies" }
            .SelectMany(k => pkg.RootElement.TryGetProperty(k, out var d) ? d.EnumerateObject().Select(o => o.Name) : []);
        Assert.Equal(expected.Order(StringComparer.Ordinal), listed.Order(StringComparer.Ordinal));
    }
}
