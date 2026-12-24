using System.Diagnostics;
using Factory.Cli;

namespace Factory.Tests;

/// <summary>
/// For end-to-end tests of `factory footprint`: a workspace with a board, and the product repo TeensyPilot with a
/// remote (a bare repo beside it) and a second worktree. Git is real; openspec, backlog and groma are stand-ins that
/// keep what the move needs of theirs. The release passes `factory doctor`.
/// </summary>
public abstract class FootprintTestBase : RepoTestBase
{
    protected const string Id = "teensypilot", TeamRules = "# Our rules\n\nTabs, not spaces.\n";
    protected const string Doc = "knowledge/repos/teensypilot.md";
    protected readonly string ws, origin, worktree, version;
    readonly string toolkit;

    protected FootprintTestBase()
    {
        ws = run.Workspace;
        origin = Path.Combine(run.Root, "origin.git");
        worktree = Path.Combine(run.Root, "TeensyPilot-imu");
        toolkit = Path.Combine(run.Root, "toolkit");
        version = Toolkit.Load(FactoryRun.ToolkitDir).Version;
        if (Skip) return;

        // The toolkit: its own templates, and its lockfile without the pinned skills, which come from the network.
        CopyDir(Path.Combine(FactoryRun.ToolkitDir, "templates"), Path.Combine(toolkit, "templates"));
        var lockText = Read(FactoryRun.ToolkitDir, Toolkit.LockFile);
        File.WriteAllText(Path.Combine(toolkit, Toolkit.LockFile),
            lockText[..lockText.IndexOf("\nskills:", StringComparison.Ordinal)] + lockText[lockText.IndexOf("\nscanners:", StringComparison.Ordinal)..]);
        foreach (var p in Toolkit.Load(toolkit).Lock().Packages)
        {
            var dir = Directory.CreateDirectory(Path.Combine(factoryHome, version, "npm", "node_modules", p.Npm)).FullName;
            File.WriteAllText(Path.Combine(dir, "package.json"), $$"""{"name":"{{p.Npm}}","version":"{{p.Version}}"}""");
        }
        StubGroma();
        // openspec keeps this machine's stores in a file, and as the real one refuses a store with no config.yaml.
        Stub(Path.Combine(bin, "openspec"), """
            echo "openspec $*" >> "$CALLS"
            reg="$HOME/stores"
            case "$1 $2" in
              "store list") printf '{"stores":['; sep=
                  [ -f "$reg" ] && while IFS='	' read -r id root; do printf '%s{"id":"%s","root":"%s"}' "$sep" "$id" "$root"; sep=,; done < "$reg"
                  printf ']}\n' ;;
              "store register") [ -f "$3/openspec/config.yaml" ] || { echo 'Error: no healthy OpenSpec root'; exit 1; }
                  mkdir -p "$3/.openspec-store"; echo "id: $5" > "$3/.openspec-store/store.yaml"; printf '%s\t%s\n' "$5" "$3" >> "$reg" ;;
              "store setup") mkdir -p "$5/openspec/specs" "$5/openspec/changes/archive" "$5/.openspec-store"
                  echo 'schema: spec-driven' > "$5/openspec/config.yaml"; echo "id: $3" > "$5/.openspec-store/store.yaml"; printf '%s\t%s\n' "$3" "$5" >> "$reg" ;;
              "store unregister") grep -v "^$3	" "$reg" > "$reg.next"; mv "$reg.next" "$reg" ;;
              "init "*) mkdir -p openspec/specs openspec/changes/archive; echo 'schema: spec-driven' > openspec/config.yaml
                  : > openspec/specs/.gitkeep; : > openspec/changes/archive/.gitkeep ;;
              "list --specs") echo '{"specs":[]}' ;;
              "list "*) printf '{"changes":['; sep=
                  for d in openspec/changes/*/; do n=$(basename "$d"); [ -d "$d" ] && [ "$n" != archive ] && { printf '%s{"name":"%s","archived":false}' "$sep" "$n"; sep=,; }; done
                  for d in openspec/changes/archive/*/; do [ -d "$d" ] && { printf '%s{"name":"%s","archived":true}' "$sep" "$(basename "$d")"; sep=,; }; done
                  printf ']}\n' ;;
              "validate "*) echo '{"items":[]}' ;;
            esac
            """);
        Stub(Path.Combine(bin, "backlog"), """
            case "$1 $2" in
              "init "*) p=task; for a in "$@"; do [ "$last" = --task-prefix ] && p=$a; last=$a; done; mkdir -p backlog/tasks
                  printf 'statuses: ["To Do", "In Progress", "Done"]\ntask_prefix: "%s"\n' "$p" > backlog/config.yml; echo '{"tasks":[]}' > backlog/tasks.json ;;
              "task view") printf '{"task":{"id":"%s","references":[],"documentation":[]}}' "$3" ;;
              "task list") cat backlog/tasks.json ;;
              "decision list") echo '{"decisions":[]}' ;;
              "config get") [ "$3" = statuses ] && echo "To Do, In Progress, Done" || echo "" ;;
            esac
            """);

        // The workspace's own board is empty; the repo's gets a slice of the open change add-imu (Slice).
        ListWorkspaces(ws);
        File.WriteAllText(Path.Combine(ws, "factory.yml"), $"kind: personal\ntoolkit: {version}\nstores: []   # stores\n");
        Directory.CreateDirectory(Path.Combine(ws, "backlog", "tasks"));
        File.WriteAllText(Path.Combine(ws, "backlog", "config.yml"), "statuses: [\"To Do\", \"In Progress\", \"Done\"]\ntask_prefix: \"ws\"\n");
        File.WriteAllText(Path.Combine(ws, "backlog", "tasks.json"), """{"tasks":[]}""");

        Git(run.Root, "init", "-q", "--bare", "-b", "main", origin);
        Git(repo, "symbolic-ref", "HEAD", "refs/heads/main");
        Git(repo, "remote", "set-url", "origin", origin);
        File.WriteAllText(Path.Combine(repo, "main.c"), "int main() {}\n");
        File.WriteAllText(Path.Combine(repo, "CLAUDE.md"), TeamRules);
    }

    static void CopyDir(string from, string to)
    {
        foreach (var f in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(to, Path.GetRelativePath(from, f));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(f, target);
        }
    }

    protected (string, string)[] Env => [("FACTORY_HOME", factoryHome), ("CALLS", calls), ("FACTORY_TOOLKIT_DIR", toolkit), ("PATH", ToolFreePath.After(bin))];

    protected RunResult In(string dir, params string[] args) => run.RunWith(dir, null, Env, args);

    /// <summary>factory footprint teensypilot none, run in the workspace, as an agent does (no terminal).</summary>
    protected RunResult Move(params string[] args) => In(ws, ["footprint", Id, "none", .. args]);

    protected static void SetTask(string root, string id, string status, string labels) =>
        File.WriteAllText(Path.Combine(root, "backlog", "tasks", $"{id.ToLowerInvariant()} - x.md"),
            $"---\nid: {id}\ntitle: Task {id}\nstatus: {status}\nlabels: [{labels}]\ndependencies: []\n---\n");

    /// <summary>TP-1, a slice of add-imu, on the board register made in <paramref name="board"/>; the tests of whole boards make their own.</summary>
    protected virtual void Slice(string board)
    {
        File.WriteAllText(Path.Combine(board, "backlog", "tasks.json"), """{"tasks":[{"id":"TP-1","status":"To Do","labels":["add-imu"],"acceptanceCriteriaCount":1}]}""");
        SetTask(board, "TP-1", "To Do", "add-imu");
    }

    protected static void CommitAll(string dir)
    {
        Git(dir, "add", "-A");
        Commit(dir);
    }

    protected static void Put(string root, string rel, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, rel))!);
        File.WriteAllText(Path.Combine(root, rel), text);
    }

    /// <summary>Registers the repo at specs with an open change, a playbook and a glossary, all merged and pushed; then the second worktree.</summary>
    protected void AtSpecs(params string[] register) => At("specs", () => { }, register);

    /// <summary><see cref="AtSpecs"/> for another footprint; <paramref name="more"/> adds to the repo before all is merged.</summary>
    protected void At(string footprint, Action more, params string[] register)
    {
        CommitAll(repo);
        var r = In(run.Root, ["register", "--workspace", ws, "--footprint", footprint, .. register, repo]);
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Put(repo, "openspec/specs/motor/spec.md", "# motor\n");
        Put(repo, "openspec/changes/add-imu/proposal.md", "## Why\n");
        Put(repo, "docs/agents/playbook.md", "# Playbook\n\nAsk first.\n");
        Put(repo, "GLOSSARY.md", "# Terms\n\n**Arming**: motors may spin.\n");
        Slice(footprint == "full" ? repo : Path.Combine(ws, "targets", Id));
        more();
        CommitAll(repo);
        Git(repo, "push", "-q", "-u", "origin", "main");
        Git(repo, "worktree", "add", "-q", "-b", "imu", worktree);
        CommitAll(ws);
        Assert.Equal("", Git(ws, "status", "--porcelain") + Git(repo, "status", "--porcelain"));
        Assert.True(File.Exists(Path.Combine(ws, Doc)));
    }

    /// <summary>Registers the repo at none with an open change, a playbook and a glossary in the workspace; then the second worktree.</summary>
    protected void AtNone(params string[] register)
    {
        CommitAll(repo);
        Git(repo, "push", "-q", "-u", "origin", "main");
        var r = In(run.Root, ["register", "--workspace", ws, .. register, repo]);
        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Slice(Path.Combine(ws, "targets", Id));
        Put(ws, $"targets/{Id}/openspec/specs/motor/spec.md", "# motor\n");
        Put(ws, $"targets/{Id}/openspec/changes/add-imu/proposal.md", "## Why\n");
        Put(ws, $"targets/{Id}/agents/playbook.md", "# Playbook\n\nAsk first.\n");
        Put(ws, $"targets/{Id}/GLOSSARY.md", "# Terms\n\n**Arming**: motors may spin.\n");
        Git(repo, "worktree", "add", "-q", "-b", "imu", worktree);
        CommitAll(ws);
        Assert.Equal("", Git(ws, "status", "--porcelain") + Git(repo, "status", "--porcelain"));
    }

    /// <summary>What a refused move must leave as it was: both working trees, the branches and the machine's lists.</summary>
    protected string State()
    {
        string Tree(string dir) => string.Join('\n', Snapshot(dir).Where(l => !l.StartsWith(".git/", StringComparison.Ordinal)));
        var stores = Path.Combine(run.Home, "stores");
        return string.Join("\n--\n", Tree(ws), Tree(repo), Git(repo, "for-each-ref", "refs/heads"), Git(repo, "rev-parse", "--abbrev-ref", "HEAD"),
            Read(repo, ".git/info/exclude"), File.Exists(stores) ? File.ReadAllText(stores) : "", Read(run.Home, ".config/factory/checkouts"));
    }

    /// <summary>Runs the move and asserts that it refused, for this reason, and changed nothing.</summary>
    protected void Refuses(string why, params string[] args)
    {
        var before = State();
        var r = Move(args);
        Assert.Equal(1, r.ExitCode);
        Assert.Contains(why, r.Stderr);
        Assert.Equal(before, State());
    }

    protected void Merge(string branch)
    {
        CommitAll(repo);
        Git(repo, "push", "-q", "origin", $"{branch}:main");
        Git(repo, "switch", "-q", "main");
        Git(repo, "pull", "-q", "--ff-only");
    }

    // The changes of a repo at specs are in its checkout, which the workspace does not count.
    protected void PassesChecks(bool atNone = true) => PassesChecks($"1 task(s) and {(atNone ? 1 : 0)} change(s) agree");

    protected void PassesChecks(string agree)
    {
        var doctor = In(ws, "doctor", "--check");
        Assert.True(doctor.ExitCode == 0 && doctor.Stdout.EndsWith("All good.\n", StringComparison.Ordinal), doctor.Stdout + doctor.Stderr);
        if (Read(ws, Doc).Contains("\nstore:")) Assert.Contains($"  ok    {Id} registered\n", doctor.Stdout);
        var index = In(ws, "index", "--check");
        Assert.True(index.ExitCode == 0, index.Stdout + index.Stderr);
        Assert.DoesNotContain("  warn  ", index.Stdout);
        Assert.Contains(agree, index.Stdout);
    }
}
