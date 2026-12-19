using Factory.Cli;
using Factory.Cli.Work;

namespace Factory.Tests;

// Reads from the owning tools: side by side, each call once (TASK-161). The tools are shell scripts, so these skip on Windows.
public sealed class ToolReadsTests : IDisposable
{
    readonly FactoryRun f = new();
    public void Dispose() => f.Dispose();

    string Script(string name, string body)
    {
        var path = f.Write(name, "#!/bin/sh\n" + body + "\n");
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(path, (UnixFileMode)0b111_101_101);
        return path;
    }

    [Fact]
    public void Makes_the_same_call_once_and_another_folder_or_argument_again()
    {
        if (OperatingSystem.IsWindows()) return;
        var tool = Script("tool", $"echo run >> '{f.Workspace}/log'; echo \"$1\"");
        var reads = new ToolReads();

        reads.Start(tool, f.Workspace, "a");
        Assert.Equal("a\n", reads.Call(tool, f.Workspace, "a"));
        Assert.Equal("a\n", reads.Call(tool, f.Workspace, "a"));
        Assert.Equal("b\n", reads.Call(tool, f.Workspace, "b"));
        Assert.Equal("a\n", reads.Call(tool, f.Home, "a"));

        Assert.Equal(3, File.ReadAllLines(Path.Combine(f.Workspace, "log")).Length);
    }

    [Fact]
    public void Runs_started_calls_side_by_side()
    {
        if (OperatingSystem.IsWindows()) return;
        // Each waits for the other's mark, so one after the other would never end.
        var tool = Script("tool", "touch \"$1\"; n=0; while [ ! -e \"$2\" ]; do n=$((n+1)); [ $n -gt 200 ] && exit 1; sleep 0.05; done");
        var reads = new ToolReads();
        reads.Start(tool, f.Workspace, "a", "b");
        reads.Start(tool, f.Workspace, "b", "a");
        Assert.Equal(0, reads.Run(tool, f.Workspace, "a", "b").Code);
        Assert.Equal(0, reads.Run(tool, f.Workspace, "b", "a").Code);
    }

    [Fact]
    public void A_failed_call_names_the_tool_and_what_it_said()
    {
        if (OperatingSystem.IsWindows()) return;
        var tool = Script("tool", "echo broken >&2; exit 3");
        var reads = new ToolReads();
        Assert.Equal(3, reads.Run(tool, f.Workspace, "list").Code);
        var e = Assert.Throws<FactoryException>(() => reads.Call(tool, f.Workspace, "list"));
        Assert.Equal($"links: tool list failed in {f.Workspace}: broken", e.Message);
    }

    [Fact]
    public void A_tool_the_factory_runs_sends_no_openspec_telemetry()
    {
        if (OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("OPENSPEC_TELEMETRY") is not null) return;
        Assert.Equal("0\n", new ToolReads().Call(Script("tool", "echo \"$OPENSPEC_TELEMETRY\""), f.Workspace));
    }

    [Fact]
    public void Reads_a_decisions_text_from_its_file_only_when_it_has_the_expected_shape()
    {
        f.Write("backlog/decisions/decision-1 - Use-it.md", "---\nid: decision-1\ntitle: Use it\n---\n## Context\n\n---\n\n### Related\n- TASK-1\n\n");
        f.Write("backlog/decisions/decision-12 - Other-ID-inside.md", "---\nid: decision-2\n---\nx\n");
        f.Write("backlog/decisions/decision-3 - No-frontmatter.md", "## Context\n");
        f.Write("backlog/decisions/decision-4 - Twice.md", "---\nid: decision-4\n---\na\n");
        f.Write("backlog/decisions/decision-4 - Twice-again.md", "---\nid: decision-4\n---\nb\n");
        f.Write("backlog/decisions/readme.md", "---\nid: decision-5\n---\nx\n");

        var only = Assert.Single(WorkLoader.DecisionTexts(f.Workspace));
        Assert.Equal(("decision-1", "## Context\n\n---\n\n### Related\n- TASK-1"), (only.Key, only.Value));
    }

    const string Top = "Systems\n-------\nshop  system  Shop\n\nExternal systems\n----------------\nnone\n";
    const string Shop = "Element\n-------\nshop  system  Shop\n\nChildren\n--------\ncore  container  core\nrun  component  Run  run.mjs\n\nFlows\n-----\nnone\n";

    [Fact]
    public void Reads_the_elements_under_a_heading()
    {
        Assert.Equal([("shop", "system")], MapElements.Section(Top, "Systems"));
        Assert.Equal([("core", "container"), ("run", "component")], MapElements.Section(Shop, "Children"));
        Assert.Empty(MapElements.Section(Top, "External systems"));
        Assert.Empty(MapElements.Section(Top, "Children"));
    }

    [Fact]
    public void Many_elements_are_found_in_their_containers_and_only_the_rest_one_by_one()
    {
        if (OperatingSystem.IsWindows()) return;
        // index asks for every element its specs name; a stub groma logs what it was asked.
        f.Write("factory.yml", "name: x\n");
        f.Write("backlog/config.yml", "project_name: x\n");
        f.Write("groma/project.md", "---\ntype: Groma Project\n---\n");
        f.Write("openspec/specs/a/spec.md", "x");
        Script("bin/backlog", """
            case "$*" in
              "task list --json") echo '{"tasks":[]}' ;;
              "decision list --json") echo '{"decisions":[]}' ;;
              *) echo "" ;;
            esac
            """);
        Script("bin/openspec", """
            case "$*" in
              "list --specs --json") echo '{"specs":[{"id":"a"}]}' ;;
              "list --all --json") echo '{"changes":[]}' ;;
              validate*) echo '{"items":[]}' ;;
              show*) echo '{"overview":"Code: groma:core, groma:run, groma:one, groma:two, groma:three, groma:gone."}' ;;
            esac
            """);
        Script("bin/groma", $$"""
            echo "$*" >> '{{f.Workspace}}/asked'
            case "$2" in
              --plain) printf '{{Top.Replace("\n", "\\n")}}' ;;
              shop) printf '{{Shop.Replace("\n", "\\n")}}' ;;
              core) printf 'Children\n--------\none  component  One\ntwo  component  Two\nthree  component  Three\n' ;;
              *) exit 1 ;;
            esac
            """);

        var r = f.RunWith(f.Workspace, null, [("PATH", ToolFreePath.After(Path.Combine(f.Workspace, "bin")))], "index", "--workspace", f.Workspace);

        Assert.Contains("spec:a names groma:gone on its Code: line, which is not on the map", r.Stdout + r.Stderr);
        Assert.DoesNotContain("names groma:three", r.Stdout + r.Stderr);
        var asked = File.ReadAllLines(Path.Combine(f.Workspace, "asked")).Where(l => l.StartsWith("view")).Order(StringComparer.Ordinal);
        Assert.Equal(["view --plain --max-count 100000", "view core --plain --max-count 100000", "view gone --plain", "view shop --plain --max-count 100000"], asked);
    }
}
