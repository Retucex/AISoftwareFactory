using Factory.Cli;
using Factory.Cli.Backlog;

namespace Factory.Tests;

public class TaskDocsTests
{
    [Theory]
    [InlineData("openspec/changes/add-imu/specs/imu/spec.md", null, "openspec/changes/archive/2026-12-19-add-imu/specs/imu/spec.md")]
    [InlineData("targets/pilot/openspec/changes/add-imu/proposal.md", "pilot", "targets/pilot/openspec/changes/archive/2026-12-19-add-imu/proposal.md")]
    [InlineData("openspec/changes/add-imu/proposal.md#why", null, "openspec/changes/archive/2026-12-19-add-imu/proposal.md#why")]
    [InlineData("openspec/changes/add-imu", null, "openspec/changes/archive/2026-12-19-add-imu")]
    [InlineData("targets/other/openspec/changes/add-imu/proposal.md", "pilot", null)]
    [InlineData("openspec/changes/add-imu-2/proposal.md", null, null)]
    [InlineData("openspec/changes/archive/2026-12-19-add-imu/proposal.md", null, null)]
    [InlineData("https://example.com/openspec/changes/add-imu/proposal.md", null, null)]
    [InlineData("docs/imu.md", null, null)]
    public void Moves_only_paths_inside_the_change(string doc, string? repo, string? moved) =>
        Assert.Equal(moved, TaskDocs.Moved(doc, "add-imu", "2026-12-19-add-imu", repo));

    [Fact]
    public void Reads_folded_documentation()
    {
        var t = Board.ReadTask("---\nid: T-1\ntitle: x\ndocumentation:\n  - >-\n    backlog/decisions/decision-8 -\n    A-long-name.md\n  - docs/a.md\nordinal: 5\n---\n")!;
        Assert.Equal(["backlog/decisions/decision-8 - A-long-name.md", "docs/a.md"], t.Documentation);
        Assert.Equal(5, t.Ordinal);
    }
}

// End to end: archive a change with stand-in tools, then relink its tasks.
public sealed class RelinkTests : RepoTestBase
{
    const string Old = "openspec/changes/add-imu/specs/imu/spec.md";
    const string New = "openspec/changes/archive/2026-12-19-add-imu/specs/imu/spec.md";

    (string, string)[] Env => [("PATH", ToolFreePath.After(bin))];

    void Setup(string root, string prefix = "", params string[] labels)
    {
        // `backlog task edit <id>` swaps the docs in the task's file; `openspec archive` moves the folder.
        Stub(Path.Combine(bin, "backlog"), """
            echo "backlog $*" >> "$CALLS"
            case "$1 $2" in
              "task list") echo '{"tasks":[]}'; exit 0 ;;
              "decision list") echo '{"decisions":[]}'; exit 0 ;;
              "config get") exit 0 ;;
              "task edit") f=$(ls backlog/tasks/"$3"*); shift 3
                while [ $# -gt 0 ]; do
                  case "$1" in
                    --remove-doc) grep -vxF "  - $2" "$f" > "$f.tmp"; mv "$f.tmp" "$f" ;;
                    --add-doc) sed "s|^documentation:|&\n  - $2|" "$f" > "$f.tmp"; mv "$f.tmp" "$f" ;;
                  esac; shift 2
                done ;;
            esac
            """);
        Stub(Path.Combine(bin, "openspec"), """
            case "$1" in
              list) if [ "$2" = --specs ]; then echo '{"specs":[]}'; else echo '{"changes":[]}'; fi ;;
              validate) echo '{"items":[]}' ;;
              archive) mkdir -p openspec/changes/archive; mv "openspec/changes/$2" "openspec/changes/archive/2026-12-19-$2" ;;
            esac
            """);
        Directory.CreateDirectory(Path.Combine(root, "backlog", "tasks"));
        File.WriteAllText(Path.Combine(root, "backlog", "config.yml"), "default_status: \"To Do\"\nstatuses: [\"To Do\", \"In Progress\", \"Done\"]\n");
        var spec = Path.Combine(root, prefix, Old);
        Directory.CreateDirectory(Path.GetDirectoryName(spec)!);
        File.WriteAllText(spec, "x");
        Task(root, "T-1", [prefix + Old, "docs/imu.md"], ["add-imu", .. labels]);
        Directory.CreateDirectory(Path.Combine(root, "docs"));
        File.WriteAllText(Path.Combine(root, "docs", "imu.md"), "x");
    }

    static void Task(string root, string id, string[] docs, string[] labels) =>
        File.WriteAllText(Path.Combine(root, "backlog", "tasks", $"{id} - a.md"),
            $"---\nid: {id}\ntitle: a\nstatus: Done\nlabels: [{string.Join(", ", labels)}]\ndependencies: []\ndocumentation:\n{string.Concat(docs.Select(d => $"  - {d}\n"))}---\n");

    [Fact]
    public void After_an_archive_relink_leaves_no_stale_link()
    {
        if (Skip) return;
        Setup(run.Workspace);

        var early = FactoryIn(run.Workspace, Env, null, "relink", "add-imu");
        Assert.Equal(1, early.ExitCode);
        Assert.Contains("is not archived yet", early.Stderr);
        Assert.Contains("openspec archive add-imu", early.Stderr);

        Machine.Run(Path.Combine(bin, "openspec"), run.Workspace, "archive", "add-imu");
        FactoryIn(run.Workspace, Env, null, "index");
        var index = FactoryIn(run.Workspace, Env, null, "index", "--check");
        Assert.Equal(0, index.ExitCode);
        Assert.Contains($"  warn  tasks: T-1's documentation {Old} does not exist: change add-imu is archived, so run factory relink add-imu\n", index.Stdout);

        var r = FactoryIn(run.Workspace, Env, null, "relink", "add-imu");
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("T-1: 1 link(s) now in openspec/changes/archive/2026-12-19-add-imu/", r.Stdout);
        var task = Read(run.Workspace, "backlog/tasks/T-1 - a.md");
        Assert.Contains($"  - {New}\n", task);
        Assert.Contains("  - docs/imu.md\n", task);
        Assert.DoesNotContain(Old, task);

        Assert.DoesNotContain("does not exist", FactoryIn(run.Workspace, Env, null, "index", "--check").Stdout);
        var again = FactoryIn(run.Workspace, Env, null, "relink", "add-imu");
        Assert.Equal(0, again.ExitCode);
        Assert.Contains("no task's documentation points at add-imu's old folder", again.Stdout);
        Assert.Equal(1, FactoryIn(run.Workspace, Env, null, "relink", "add-imv").ExitCode);
    }

    [Fact]
    public void A_target_stores_paths_are_relinked_and_an_ambiguous_name_asks_for_the_repo()
    {
        if (Skip) return;
        Setup(run.Workspace, "targets/pilot/");
        Machine.Run(Path.Combine(bin, "openspec"), Path.Combine(run.Workspace, "targets", "pilot"), "archive", "add-imu");
        Directory.CreateDirectory(Path.Combine(run.Workspace, "openspec", "changes", "archive", "2026-12-01-add-imu"));

        var both = FactoryIn(run.Workspace, Env, null, "relink", "add-imu");
        Assert.Equal(1, both.ExitCode);
        Assert.Contains("pass --repo NAME", both.Stderr);

        Assert.Equal(0, FactoryIn(run.Workspace, Env, null, "relink", "--repo", "pilot", "add-imu").ExitCode);
        Assert.Contains($"  - targets/pilot/{New}\n", Read(run.Workspace, "backlog/tasks/T-1 - a.md"));
    }

    [Theory]
    [InlineData("none")]
    [InlineData("specs")]
    public void A_board_in_targets_is_relinked_there(string footprint)
    {
        if (Skip) return;
        ListWorkspaces(run.Workspace);
        File.WriteAllText(Path.Combine(run.Workspace, "knowledge", "repos", "teensypilot.md"),
            FactoryRun.Doc("type: repo", "title: TeensyPilot", "resource: https://example.com/acme/TeensyPilot.git", $"footprint: {footprint}"));
        Setup(run.Workspace);
        Directory.Delete(Path.Combine(run.Workspace, "openspec"), true);
        var target = Path.Combine(run.Workspace, "targets", "teensypilot");
        Setup(target);
        if (footprint == "specs") Directory.Move(Path.Combine(target, "openspec"), Path.Combine(repo, "openspec"));
        Machine.Run(Path.Combine(bin, "openspec"), footprint == "specs" ? repo : target, "archive", "add-imu");

        Assert.Equal(0, FactoryIn(repo, Env, null, "relink", "add-imu").ExitCode);
        Assert.Contains($"  - {New}\n", Read(target, "backlog/tasks/T-1 - a.md"));
    }

    [Fact]
    public void In_a_repo_at_full_the_repos_board_is_relinked()
    {
        if (Skip) return;
        ListWorkspaces(run.Workspace);
        File.WriteAllText(Path.Combine(run.Workspace, "knowledge", "repos", "teensypilot.md"),
            FactoryRun.Doc("type: repo", "title: TeensyPilot", "resource: https://example.com/acme/TeensyPilot.git", "footprint: full"));
        Setup(repo);
        Machine.Run(Path.Combine(bin, "openspec"), repo, "archive", "add-imu");

        Assert.Equal(0, FactoryIn(repo, Env, null, "relink", "add-imu").ExitCode);
        Assert.Contains($"  - {New}\n", Read(repo, "backlog/tasks/T-1 - a.md"));
    }

    [Fact]
    public void Index_reports_a_missing_file_but_not_in_a_repo_this_machine_lacks()
    {
        if (Skip) return;
        Setup(run.Workspace);
        File.WriteAllText(Path.Combine(run.Workspace, "knowledge", "repos", "pilot.md"),
            FactoryRun.Doc("type: repo", "title: Pilot", "resource: https://example.com/acme/pilot.git", "footprint: specs"));
        Task(run.Workspace, "T-2", ["docs/old.md", "https://example.com/a.md"], []);
        Task(run.Workspace, "T-3", ["docs/pinout.md"], ["pilot"]);

        var r = FactoryIn(run.Workspace, Env, null, "index");
        Assert.Equal(["  warn  tasks: T-2's documentation docs/old.md does not exist"], r.Stdout.Split('\n').Where(l => l.Contains("does not exist")));
    }
}
