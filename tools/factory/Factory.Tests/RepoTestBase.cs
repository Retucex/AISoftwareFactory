using System.Diagnostics;
using Factory.Cli;

namespace Factory.Tests;

/// <summary>
/// A workspace (two, ws and ws2) and a product repo for end-to-end tests of
/// register and map, with stub openspec, backlog and (on request) groma
/// scripts in a throwaway release folder (FACTORY_HOME): no network, no real store.
/// </summary>
public abstract class RepoTestBase : IDisposable
{
    protected readonly FactoryRun run = new();
    protected readonly string ws2, repo, factoryHome, calls, bin;

    protected RepoTestBase()
    {
        ws2 = Path.Combine(run.Root, "ws2");
        repo = Path.Combine(run.Root, "TeensyPilot");
        factoryHome = Path.Combine(run.Root, "fh");
        calls = Path.Combine(run.Root, "calls.log");
        foreach (var ws in new[] { run.Workspace, ws2 }) MakeWorkspace(ws);
        Directory.CreateDirectory(repo);
        Git(repo, "init", "-q");
        Git(repo, "remote", "add", "origin", "https://example.com/acme/TeensyPilot.git");

        bin = Path.Combine(factoryHome, Toolkit.Load(FactoryRun.ToolkitDir).Version, "bin");
        Directory.CreateDirectory(bin);
        // openspec store setup <id> --path <p>: make the store folders; openspec init: make openspec/;
        // the list and validate commands answer an empty board, for the index's link check.
        Stub(Path.Combine(bin, "openspec"), """
            echo "openspec $*" >> "$CALLS"
            if [ "$1 $2" = "list --specs" ]; then echo '{"specs":[]}'; exit 0; fi
            if [ "$1" = list ]; then echo '{"changes":[]}'; exit 0; fi
            if [ "$1" = validate ]; then echo '{"items":[]}'; exit 0; fi
            if [ "$1" = store ]; then mkdir -p "$5/openspec" "$5/.openspec-store"; else mkdir -p openspec; fi
            """);
        Stub(Path.Combine(bin, "backlog"), """
            echo "backlog $*" >> "$CALLS"
            if [ "$1 $2" = "task list" ]; then echo '{"tasks":[]}'; exit 0; fi
            if [ "$1 $2" = "decision list" ]; then echo '{"decisions":[]}'; exit 0; fi
            [ "$1" = init ] || exit 0
            p=task; for a in "$@"; do [ "$last" = --task-prefix ] && p=$a; last=$a; done
            mkdir -p backlog && printf 'task_prefix: "%s"\n' "$p" > backlog/config.yml
            """);
    }

    public void Dispose()
    {
        run.Dispose();
        GC.SuppressFinalize(this);
    }

    protected void MakeWorkspace(string ws)
    {
        Directory.CreateDirectory(Path.Combine(ws, "knowledge", "repos"));
        File.WriteAllText(Path.Combine(ws, "factory.yml"), "kind: personal\ntoolkit: 0.1.1\nstores: []   # stores\n");
        Git(ws, "init", "-q");
    }

    protected void ListWorkspaces(params string[] list)
    {
        var file = Path.Combine(run.Home, ".config", "factory", "workspaces");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllLines(file, list);
    }

    protected static void Stub(string path, string body)
    {
        File.WriteAllText(path, "#!/bin/sh\n" + body + "\n");
        FactoryRun.MakeExecutable(path);
    }

    protected static string Git(string dir, params string[] args)
    {
        var psi = new ProcessStartInfo("git") { WorkingDirectory = dir, RedirectStandardOutput = true, RedirectStandardError = true };
        // No background maintenance: its lock files in .git would show up in a Snapshot.
        foreach (var a in (string[])["-c", "maintenance.auto=false", "-c", "gc.auto=0", .. args]) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var stdout = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return stdout;
    }

    // The stub tools are shell scripts, so the end-to-end tests skip on Windows.
    protected static bool Skip => OperatingSystem.IsWindows();

    protected RunResult Register(string? stdin, params string[] args) => RegisterWith([], stdin, args);

    protected RunResult RegisterWith((string, string)[] env, string? stdin, params string[] args) =>
        Factory(env, stdin, ["register", .. args]);

    /// <summary>Runs factory in the test root with the stub release.</summary>
    protected RunResult Factory((string, string)[] env, string? stdin, params string[] args) => FactoryIn(run.Root, env, stdin, args);

    /// <summary>Runs factory in <paramref name="cwd"/> with the stub release.</summary>
    protected RunResult FactoryIn(string cwd, (string, string)[] env, string? stdin, params string[] args) =>
        run.RunWith(cwd, stdin, [("FACTORY_HOME", factoryHome), ("CALLS", calls), .. env], args);

    /// <summary>The discover answer the stub groma gives: C# pinned by the lockfile, a made-up one not.</summary>
    protected const string Discover = """{"recommendations":[{"id":"csharp","package":"@groma/scanner-csharp","status":"installable"},{"id":"plankalkul","package":"@groma/scanner-plankalkul","status":"installable"}]}""";

    protected static string CSharpPin => Toolkit.Load(FactoryRun.ToolkitDir).Lock().Scanners.Single(s => s.Id == "csharp").Source;

    /// <summary>
    /// A stub groma in the release: records its calls, and keeps a map's
    /// scanners in a `plugins` file in the map folder (.groma, else groma).
    /// GROMA_DISCOVER replaces discover's answer; GROMA_SCAN_ERROR adds a scanner error to the scan's output;
    /// the Backlog.md work source is a `worksources` file, and GROMA_NO_BACKLOG makes adding it fail,
    /// as does a `backlog` first on PATH that is not the release's (real groma installs one globally when it finds none);
    /// As real groma, init leaves a map that exists and a block that is there, and nothing works with two map folders.
    /// GROMA_DRIFT (`&lt;id&gt; &lt;source&gt;`) moves a scanner during the scan, as real groma sometimes does.
    /// </summary>
    protected void StubGroma() => Stub(Path.Combine(bin, "groma"), $$"""
        echo "groma $*" >> "$CALLS"
        if [ -e .groma ]; then d=.groma; else d=groma; fi
        if [ -e .groma ] && [ -e groma/project.md ]; then echo 'Both groma/ and .groma/ exist; keep one Groma directory'; exit 1; fi
        case "$1" in
          init) for to; do :; done
                if [ ! -e "$to/project.md" ]; then
                  mkdir -p "$to"; echo '---' > "$to/project.md"; : > "$to/plugins"; echo '{"scanners": [], "webHost": "127.0.0.1"}' > "$to/config.json"
                fi
                if [ -e CLAUDE.md ]; then f=CLAUDE.md; else f=AGENTS.md; fi
                if [ -e "$f" ] && grep -q 'groma:start' "$f"; then exit 0; fi
                printf '\n<!-- groma:start -->\nUse groma.\n<!-- groma:end -->\n' >> "$f" ;;
          scanner) if [ -n "$GROMA_DISCOVER" ]; then echo "$GROMA_DISCOVER"; else echo '{{Discover}}'; fi ;;
          plugin) case "$2" in
              add) if [ "$3" = backlog ]; then
                     if [ -n "$GROMA_NO_BACKLOG" ]; then echo 'no backlog'; exit 1; fi
                     if [ "$(command -v backlog)" != "$(dirname "$0")/backlog" ]; then echo 'groma would install backlog globally'; exit 1; fi
                     echo backlog > "$d/worksources"; exit 0
                   fi
                   id=$(echo "$3" | sed 's|^@groma/scanner-||; s|@.*||'); echo "$id $3" >> "$d/plugins" ;;
              update) grep -v "^$3 " "$d/plugins" > "$d/next"; echo "$3 $4" >> "$d/next"; mv "$d/next" "$d/plugins" ;;
              remove) if [ -e "$d/worksources" ]; then rm "$d/worksources"; else exit 1; fi ;;
              list) while read id src; do printf 'scanner\t%s\tfound\t%s\n' "$id" "$src"; done < "$d/plugins"
                    if [ -e "$d/worksources" ]; then printf 'workSource\tbacklog\tfound\t1.0.0\n'; fi ;;
            esac ;;
          scan) echo ok; echo 'created 2, refreshed 0, matched 0'
                if [ -n "$GROMA_SCAN_ERROR" ]; then echo "$GROMA_SCAN_ERROR"; fi
                if [ -n "$GROMA_DRIFT" ]; then set -- $GROMA_DRIFT; grep -v "^$1 " "$d/plugins" > "$d/next"; echo "$1 $2" >> "$d/next"; mv "$d/next" "$d/plugins"; fi ;;
        esac
        """);

    /// <summary>
    /// Every entry below <paramref name="dir"/>, .git included, with each file's content and each link's target.
    /// Links are not followed: one may lead back up.
    /// </summary>
    protected static string[] Snapshot(string dir)
    {
        static IEnumerable<FileSystemInfo> Below(DirectoryInfo d) => d.EnumerateFileSystemInfos()
            .SelectMany(e => e is DirectoryInfo sub && e.LinkTarget is null ? Below(sub).Prepend(e) : [e]);
        return Below(new DirectoryInfo(dir))
            .Select(e => $"{Path.GetRelativePath(dir, e.FullName)} -> {e.LinkTarget} "
                + (e is FileInfo && e.LinkTarget is null ? Convert.ToHexString(File.ReadAllBytes(e.FullName)) : "")).Order(StringComparer.Ordinal).ToArray();
    }

    protected string[] GromaCalls() => File.Exists(calls) ? File.ReadAllLines(calls).Where(l => l.StartsWith("groma ")).ToArray() : [];

    protected static string Read(string root, string rel) => File.ReadAllText(Path.Combine(root, rel));

    protected static void Commit(string dir) => Git(dir, "-c", "user.name=t", "-c", "user.email=t@example.com", "commit", "-qm", "c");
}
