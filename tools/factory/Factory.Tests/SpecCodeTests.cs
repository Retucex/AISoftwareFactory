using Factory.Cli.Backlog;
using Factory.Cli.Work;

namespace Factory.Tests;

/// <summary>The elements on specs' Code: lines, checked against the maps by `factory index`.</summary>
public class SpecCodeTests
{
    [Fact]
    public void Reads_the_elements_on_the_Code_line()
    {
        Assert.Equal([("pilot", "doctorcommand"), ("pilot", "imu-driver")],
            SpecCode.Elements("Check a machine.\n\nCode: `groma:doctorcommand`, groma:pilot/imu-driver, and groma:doctorcommand.", "pilot"));
        Assert.Equal([((string?)null, "indexcommand")], SpecCode.Elements("Code: groma:indexcommand.", null));
        Assert.Equal([((string?)null, "a"), (null, "b")], SpecCode.Elements("Code: `groma:a`,\n`groma:b`.\n\nNot groma:c.", null));
    }

    [Fact]
    public void Reads_no_element_outside_the_Code_line()
    {
        Assert.Empty(SpecCode.Elements("Replaces groma:old-driver. No Code: groma:x here.", null));
        Assert.Equal([((string?)null, "new-driver")], SpecCode.Elements("Replaces groma:old-driver.\n\nCode: `groma:new-driver`.", null));
    }

    [Fact]
    public void Looks_each_element_up_once_and_reports_only_those_not_found()
    {
        var asked = new System.Collections.Concurrent.ConcurrentBag<string>();
        var found = SpecCode.Check(
            [(new("view", null), [(null, "gone"), (null, "here")]), (new("links", null), [(null, "gone"), ("app", "unmapped"), ("x", "unchecked")])],
            (_, id) => { asked.Add(id); return id switch { "gone" => "not found", "unmapped" => "no map", "unchecked" => "not checked", _ => "" }; });
        Assert.Equal(
            ["spec:links names groma:gone on its Code: line, which is not on the map; run factory map ., or correct the line",
             "spec:view names groma:gone on its Code: line, which is not on the map; run factory map ., or correct the line"], found);
        Assert.Equal(["gone", "here", "unchecked", "unmapped"], asked.Order(StringComparer.Ordinal));
    }

    /// <summary>A workspace whose own store and targets/pilot each have a spec, with stand-in tools; both maps hold only `known`.</summary>
    static FactoryRun Workspace()
    {
        var f = new FactoryRun();
        f.Write("factory.yml", "kind: personal\n");
        f.Write("backlog/config.yml", "statuses: [\"To Do\", \"Done\"]\n");
        f.Write("openspec/config.yaml", "schema: spec-driven\n");
        f.Write("targets/pilot/openspec/config.yaml", "schema: spec-driven\n");
        f.Write("specs.json", """{"specs":[{"id":"links"}]}""");
        f.Write("targets/pilot/specs.json", """{"specs":[{"id":"motor"}]}""");
        f.Write("spec.json", """{"id":"links","overview":"Replaces groma:old-driver.\n\nCode: `groma:known`, `groma:workgraph`."}""");
        f.Write("targets/pilot/spec.json", """{"id":"motor","overview":"Runs it.\n\nCode: `groma:known`, `groma:motor`."}""");
        f.Write("bin/backlog", """
            #!/bin/sh
            case "$1 $2" in
              "task list") echo '{"tasks":[]}' ;;
              "decision list") echo '{"decisions":[]}' ;;
              "config get") [ "$3" = statuses ] && echo "To Do, Done" || echo "" ;;
              *) exit 9 ;;
            esac
            """.Replace("\r\n", "\n"));
        f.Write("bin/openspec", """
            #!/bin/sh
            case "$1 $2" in
              "list --all") echo '{"changes":[]}' ;;
              "list --specs") cat specs.json ;;
              "validate --all") echo '{"items":[]}' ;;
              "show "*) cat spec.json ;;
              *) exit 9 ;;
            esac
            """.Replace("\r\n", "\n"));
        f.Write("bin/groma", """
            #!/bin/sh
            [ "$1 $2 $3" = "view known --plain" ] && exit 0
            echo "unknown target: $2" >&2; exit 1
            """.Replace("\r\n", "\n"));
        if (!OperatingSystem.IsWindows())
            foreach (var tool in new[] { "backlog", "openspec", "groma" })
                File.SetUnixFileMode(Path.Combine(f.Workspace, "bin", tool), (UnixFileMode)0b111_101_101);
        return f;
    }

    static RunResult Index(FactoryRun f, params string[] args) =>
        f.RunWith(f.Workspace, null, [("PATH", ToolFreePath.After(Path.Combine(f.Workspace, "bin")))], ["index", .. args]);

    [Fact]
    public void Index_warns_about_code_not_on_the_map_and_check_still_passes()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        f.Write("groma/project.md", "---\ntype: Groma Project\n---\n");
        f.Write("targets/pilot/groma/project.md", "---\ntype: Groma Project\n---\n");
        Assert.Equal(0, Index(f).ExitCode); // writes the index

        var r = Index(f, "--check");
        Assert.Equal("", r.Stderr);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("warn  map: spec:links names groma:workgraph on its Code: line, which is not on the map; run factory map ., or correct the line\n", r.Stdout);
        Assert.Contains("warn  map: spec:motor (repo pilot) names groma:pilot/motor on its Code: line, which is not on the map; run factory map pilot, or correct the line\n", r.Stdout);
        Assert.DoesNotContain("known", r.Stdout);
        Assert.DoesNotContain("old-driver", r.Stdout);
    }

    [Fact]
    public void Index_says_nothing_about_code_whose_map_is_missing()
    {
        if (OperatingSystem.IsWindows()) return;
        using var f = Workspace();
        f.Write("groma/project.md", "---\ntype: Groma Project\n---\n");
        var r = Index(f);
        Assert.Equal(0, r.ExitCode);
        Assert.Contains("groma:workgraph", r.Stdout);
        Assert.DoesNotContain("spec:motor", r.Stdout);
    }
}
