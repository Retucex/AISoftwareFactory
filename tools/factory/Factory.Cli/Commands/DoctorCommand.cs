using System.Text.Json;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory doctor [--yes|--check] [--workspace DIR]`: checks this machine against a workspace:
/// prerequisites, factory.yml, the release's binary and pinned tools, an AI tool's adapter
/// setup (Claude Code, Copilot CLI), and its OpenSpec stores.
/// Offers each fix; --yes takes them, except cloning a referenced store, which only a person's
/// yes does (decision-20); --check (or no terminal) only reports.
/// </summary>
public static class DoctorCommand
{
    enum Mode { Ask, Yes, Check }

    public static int Run(string[] args, string cwd, Output output, TextReader input)
    {
        var mode = Mode.Ask;
        string? workspace = null;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--yes": mode = Mode.Yes; break;
                case "--check": mode = Mode.Check; break;
                case "--workspace": workspace = i + 1 < args.Length ? args[++i] : ""; break;
                default: throw new FactoryException($"doctor: unknown option {args[i]}");
            }
        }

        bool Confirm(string question)
        {
            return mode == Mode.Yes || Ask(question);
        }

        // A person's own yes: --yes does not stand in for it.
        bool Ask(string question)
        {
            if (mode != Mode.Ask || Console.IsInputRedirected) return false;
            output.Writer.Write($"        {question} [y/N] ");
            return input.ReadLine()?.Trim() is "y" or "Y" or "yes";
        }

        var toolkit = Toolkit.Locate();
        var lk = toolkit.Lock();
        var rel = toolkit.Release;
        var problems = false;

        output.Say("Prerequisites");
        if (!Release.CheckPrereqs(lk.NodeMin, output)) problems = true;

        output.Say("Workspace");
        if (!string.IsNullOrEmpty(workspace))
        {
            var dir = Path.GetFullPath(workspace, cwd);
            if (!File.Exists(Path.Combine(dir, Workspace.ConfigFile))) throw new FactoryException($"doctor: no factory.yml in {workspace}");
            workspace = Paths.Real(dir);
        }
        else
            workspace = Toolkit.FindUp(Paths.Real(cwd), Workspace.ConfigFile);
        Yaml? config = null;
        if (workspace is null)
            output.Warn("no factory.yml here or above; checking tools only");
        else
        {
            output.Ok(Path.Combine(workspace, Workspace.ConfigFile));
            config = Yaml.Load(Path.Combine(workspace, Workspace.ConfigFile));
            var kind = config.Scalar("kind") ?? "";
            if (kind is "personal" or "team" or "org") output.Ok($"kind: {kind}");
            else { output.Bad($"kind must be personal, team or org (found '{kind}')"); problems = true; }
            var wanted = config.Scalar("toolkit");
            if (wanted is null) { output.Bad("factory.yml has no toolkit version"); problems = true; }
            else if (wanted != toolkit.Version)
            {
                output.Bad($"workspace wants toolkit {wanted}; this factory is {toolkit.Version}");
                var other = Path.Combine(Machine.ReleaseDir(wanted), "bin", "factory");
                output.Say(Paths.IsExecutable(other)
                    ? $"        run: {other} doctor"
                    : $"        install toolkit {wanted}, or change 'toolkit:' in factory.yml to upgrade");
                return 1;
            }
            else output.Ok($"toolkit {toolkit.Version}");
        }

        output.Say($"Pinned tools ({rel.Dir})");
        if (!CheckBinary(lk, rel, output)) problems = true;
        var missing = false;
        foreach (var p in lk.Packages)
        {
            var got = rel.InstalledVersion(p.Npm);
            var found = got is null ? "missing" : $"found {got}";
            if (got == p.Version && rel.HasTool(p.Bin))
            {
                if (Runs(rel, p.Bin)) output.Ok($"{p.Name} {p.Version}");
                else if (!p.Required) output.Warn($"{p.Name} {p.Version} (optional) is installed but does not run");
                else { output.Bad($"{p.Name} {p.Version} is installed but does not run ({p.Bin} --version fails)"); missing = true; }
            }
            else if (!p.Required) output.Warn($"{p.Name} {p.Version} (optional) {found}");
            else { output.Bad($"{p.Name} {p.Version} {found}"); missing = true; }
        }
        foreach (var s in lk.Skills)
        {
            var got = rel.SkillSha(s.Name);
            if (got == s.Sha) output.Ok($"{s.Name} {s.Short}");
            else if (!s.Required) output.Warn($"{s.Name} {s.Short} (optional) missing");
            else { output.Bad($"{s.Name} {s.Short} {(got is null ? "missing" : $"found {got[..Math.Min(7, got.Length)]}")}"); missing = true; }
        }
        if (missing)
        {
            if (Confirm($"Install the missing tools into {rel.Dir}? (nothing global)"))
            {
                if (!InstallCommand.Install(toolkit, skipOptional: false, output)) problems = true;
            }
            else
            {
                output.Say($"        fix: {Backlog.LinkCheck.InstallCommand(toolkit)}");
                problems = true;
            }
        }

        if (Launcher.Supported) CheckLauncher(output, Confirm, rel.Binary);

        if (!AdapterCommand.Check(toolkit, output)) problems = true;
        if (!CopilotAdapter.Check(toolkit, output)) problems = true;

        if (workspace is not null && config!.Items("stores") is { Count: > 0 } stores)
        {
            output.Say("OpenSpec stores");
            if (!CheckStores(stores, workspace, toolkit, output, Confirm, Ask, fetch: mode != Mode.Check)) problems = true;
        }

        output.Say("");
        output.Say(problems ? "Problems found." : "All good.");
        return problems ? 1 : 0;
    }

    /// <summary>
    /// Whether the release's <paramref name="bin"/> starts and exits 0 on --version: a package can be
    /// installed at the right version yet not run, as when its platform binary was left out (TASK-84).
    /// </summary>
    static bool Runs(Release rel, string bin)
    {
        var file = Path.Combine(rel.Bin, OperatingSystem.IsWindows() ? bin + ".cmd" : bin);
        try { return Machine.RunSplit(file, rel.Dir, "--version").Code == 0; }
        catch (FactoryException) { return false; }
    }

    /// <summary>The launcher is there, current and on PATH. Warnings only: `factory env` works without it.</summary>
    static void CheckLauncher(Output output, Func<string, bool> confirm, string binary)
    {
        output.Say("Launcher");
        var state = Launcher.Now();
        if (state is Launcher.State.Missing or Launcher.State.Older && confirm($"Write the launcher {Launcher.File}?"))
            Launcher.Write(output, binary);
        else if (state == Launcher.State.Foreign) output.Warn($"{Launcher.File} is not the factory's launcher; move it away and run factory install to use a bare factory");
        else if (state is Launcher.State.Current or Launcher.State.Newer) output.Ok(Launcher.File);
        else
        {
            output.Warn($"{Launcher.File} {(state == Launcher.State.Missing ? "is missing" : "is older than this release's")}");
            output.Say("        fix: factory doctor --yes, or factory install");
        }
        if (Launcher.Ready && !Launcher.OnPath)
        {
            output.Warn("~/.local/bin is not on PATH, so a bare factory is not found here");
            output.Say($"        fix: {Launcher.PathWhere}: {Launcher.PathLine}");
        }
    }

    /// <summary>The release's factory binary must be the one the lockfile hashes.</summary>
    static bool CheckBinary(Lockfile lk, Release rel, Output output)
    {
        var platform = Release.Platform();
        var want = lk.BinarySha(platform);
        if (!File.Exists(rel.Binary))
        {
            if (!Directory.Exists(rel.ToolkitCopy)) return true; // nothing installed yet; the tools below say so
            output.Bad($"factory binary missing: {rel.Binary}");
        }
        else if (want is null) { output.Warn($"factory binary: the lockfile lists none for {platform}; sha256 not checked"); return true; }
        else if (Release.Sha256(rel.Binary) == want) { output.Ok($"factory binary {platform} (sha256 matches)"); return true; }
        else if (File.Exists(rel.LocalBuildMarker)) { output.Warn("factory binary is a local build; sha256 not checked"); return true; }
        else output.Bad($"factory binary sha256 does not match the lockfile: {rel.Binary}");
        output.Say($"        fix: {Release.BootstrapCommand("<toolkit checkout>")}");
        return false;
    }

    /// <summary>Registers each listed store on this machine, or says how.</summary>
    static bool CheckStores(IReadOnlyList<IReadOnlyDictionary<string, string>> stores, string workspace, Toolkit toolkit,
        Output output, Func<string, bool> confirm, Func<string, bool> ask, bool fetch)
    {
        if (Machine.Tool(toolkit, "openspec") is not { } openspec)
        {
            output.Bad("openspec not installed; cannot check stores");
            return false;
        }
        var registered = Registered(openspec, workspace);
        var ok = true;
        foreach (var store in stores)
        {
            if (!store.TryGetValue("id", out var id) || id.Length == 0) continue;
            if (!store.TryGetValue("path", out var path) || path.Length == 0)
            {
                if (store.TryGetValue("git", out var git) && git.Length > 0)
                {
                    if (!CheckReferenced(id, git, store.GetValueOrDefault("ref"), registered, openspec, workspace, output, ask, fetch)) ok = false;
                    continue;
                }
                output.Bad($"store {id} has neither path nor git"); ok = false; continue;
            }
            path = Path.GetFullPath(path, workspace);
            if (!Directory.Exists(path)) { output.Bad($"store {id}: folder not found: {path}"); ok = false; continue; }
            path = Paths.Real(path);
            if (registered.TryGetValue(id, out var root))
            {
                if (Directory.Exists(root) && Paths.Real(root) == path) output.Ok($"{id} registered");
                else
                {
                    output.Bad($"{id} is registered at {root}, not {path}");
                    output.Say($"        fix: openspec store unregister {id}, then run doctor again");
                    ok = false;
                }
            }
            else if (confirm($"Register OpenSpec store {id} at {path} on this machine?"))
            {
                var (code, outText) = Machine.Run(openspec, workspace, "store", "register", path, "--id", id, "--yes");
                if (code == 0) output.Ok($"{id} registered");
                else
                {
                    output.Bad($"{id}: openspec store register failed");
                    foreach (var line in outText.Split('\n'))
                        if (line.StartsWith("Error:", StringComparison.Ordinal) || line.StartsWith("Fix:", StringComparison.Ordinal))
                            output.Say("        " + line.TrimEnd('\r'));
                    ok = false;
                }
            }
            else
            {
                output.Bad($"{id} not registered");
                output.Say($"        fix: openspec store register {path} --id {id}");
                ok = false;
            }
        }
        return ok;
    }

    /// <summary>
    /// A referenced store (listed with git: and no path:, decision-14): its
    /// local path is the folder OpenSpec has registered for its id. A clone of
    /// another repo is a problem (decision-19). One not registered is cloned into the
    /// stores folder and registered, only on a person's yes (decision-20).
    /// </summary>
    static bool CheckReferenced(string id, string git, string? gitRef, Dictionary<string, string> registered,
        string openspec, string workspace, Output output, Func<string, bool> ask, bool fetch)
    {
        if (registered.TryGetValue(id, out var root))
        {
            if (!Directory.Exists(root))
            {
                output.Bad($"{id} is registered at {root}, which does not exist");
                output.Say($"        fix: openspec store unregister {id}, then run doctor again");
                return false;
            }
            var (code, origin, _) = Machine.RunSplit("git", root, "remote", "get-url", "origin");
            if (code == 0 && Repos.NormalizeUrl(origin) != Repos.NormalizeUrl(git))
            {
                output.Bad($"{id} is registered at {root}, a clone of {origin.Trim()}, but factory.yml lists {git}");
                output.Say("        fix: if that clone is the right one (a fork, or the repo moved), list its URL in factory.yml");
                output.Say("        or, if another workspace uses it: give this store another id in factory.yml, and in its own repo if .openspec-store/store.yaml is committed there");
                output.Say($"        or, if nothing uses it: openspec store unregister {id}, then run doctor again");
                return false;
            }
            output.Ok($"{id} registered at {root}");
            if (code != 0) output.Warn($"{id}: {root} has no origin remote; factory.yml lists {git}");
            else if (fetch) Freshness(id, root, gitRef, output);
            else output.Say($"        {id}: freshness not checked (--check contacts no remote)");
            return true;
        }
        var dir = Machine.StoreDir(id);
        var branch = gitRef is { Length: > 0 } ? $" at {gitRef}" : "";
        if (ask($"Clone OpenSpec store {id} from {git}{branch} into {dir} and register it?"))
            return Clone(id, git, gitRef, dir, openspec, workspace, output);
        output.Bad($"{id} not registered");
        output.Say($"        fix: git clone{(gitRef is { Length: > 0 } r ? $" --branch {r}" : "")} {git} {dir}, then openspec store register {dir} --id {id}");
        output.Say($"        or, for a clone you already have: openspec store register <folder> --id {id}");
        return false;
    }

    /// <summary>Clones a referenced store into <paramref name="dir"/>, at its ref when given, and registers it.</summary>
    static bool Clone(string id, string git, string? gitRef, string dir, string openspec, string workspace, Output output)
    {
        if (Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any())
        {
            output.Bad($"{id}: {dir} already exists and is not registered");
            output.Say($"        fix: openspec store register {dir} --id {id}, or move it away and run doctor again");
            return false;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(dir)!);
        string[] args = gitRef is { Length: > 0 } r ? ["clone", "-q", "--branch", r, git, dir] : ["clone", "-q", git, dir];
        var (code, text) = Machine.Run("git", workspace, args);
        if (code != 0)
        {
            output.Bad($"{id}: git clone {git} failed");
            foreach (var line in text.Split('\n').Where(l => l.Trim().Length > 0).Take(3)) output.Say("        " + line.TrimEnd('\r'));
            return false;
        }
        var (rc, outText) = Machine.Run(openspec, workspace, "store", "register", dir, "--id", id, "--yes");
        if (rc != 0)
        {
            output.Bad($"{id}: cloned into {dir}, but openspec store register failed");
            foreach (var line in outText.Split('\n'))
                if (line.StartsWith("Error:", StringComparison.Ordinal) || line.StartsWith("Fix:", StringComparison.Ordinal))
                    output.Say("        " + line.TrimEnd('\r'));
            return false;
        }
        output.Ok($"{id} cloned into {dir} and registered");
        return true;
    }

    /// <summary>
    /// Fetches a referenced store's clone and warns when its HEAD is behind its
    /// ref (`ref:`, else the remote's default branch). Never fails, and never
    /// pulls, checks out or otherwise changes the clone: the person pulls.
    /// </summary>
    static void Freshness(string id, string root, string? gitRef, Output output)
    {
        if (Machine.Run("git", root, "fetch", "-q", "--tags", "origin").Code != 0)
        {
            output.Warn($"{id}: freshness not checked: git fetch from origin failed");
            return;
        }
        var name = gitRef is { Length: > 0 } r ? r : DefaultBranch(root);
        string? target = name is null ? null
            : new[] { $"refs/remotes/origin/{name}", $"refs/tags/{name}" }
                .FirstOrDefault(t => Machine.Run("git", root, "rev-parse", "-q", "--verify", t + "^{commit}").Code == 0);
        if (target is null)
        {
            output.Warn($"{id}: freshness not checked: origin has no {(name is null ? "default branch" : name)}");
            return;
        }
        var (code, count, _) = Machine.RunSplit("git", root, "rev-list", "--count", $"HEAD..{target}");
        if (code != 0 || !int.TryParse(count.Trim(), out var behind)) output.Warn($"{id}: freshness not checked: cannot compare with {name}");
        else if (behind > 0) output.Warn($"{id} is {behind} commit(s) behind {name}: pull in {root} when you are ready (doctor never changes the clone)");
        else output.Ok($"{id} is up to date with {name}");
    }

    /// <summary>The remote's default branch: origin/HEAD as clone set it, else asked of the remote.</summary>
    static string? DefaultBranch(string root)
    {
        var (code, head, _) = Machine.RunSplit("git", root, "symbolic-ref", "-q", "--short", "refs/remotes/origin/HEAD");
        if (code == 0 && head.Trim().StartsWith("origin/", StringComparison.Ordinal)) return head.Trim()["origin/".Length..];
        var (rc, text, _) = Machine.RunSplit("git", root, "ls-remote", "--symref", "origin", "HEAD");
        var line = rc == 0 ? text.Split('\n').FirstOrDefault(l => l.StartsWith("ref: refs/heads/", StringComparison.Ordinal)) : null;
        return line?["ref: refs/heads/".Length..].Split('\t')[0].Trim();
    }

    /// <summary>The stores openspec has registered on this machine: id to root folder.</summary>
    internal static Dictionary<string, string> Registered(string openspec, string cwd)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        var (_, stdout, _) = Machine.RunSplit(openspec, cwd, "store", "list", "--json");
        try
        {
            using var doc = JsonDocument.Parse(stdout);
            if (doc.RootElement.TryGetProperty("stores", out var list) && list.ValueKind == JsonValueKind.Array)
                foreach (var s in list.EnumerateArray())
                    if (s.TryGetProperty("id", out var id) && id.GetString() is { } i &&
                        s.TryGetProperty("root", out var root) && root.GetString() is { } r)
                        map.TryAdd(i, r);
        }
        catch (JsonException) { }
        return map;
    }
}
