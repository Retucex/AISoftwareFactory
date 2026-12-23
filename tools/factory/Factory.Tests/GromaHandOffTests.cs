using Factory.Cli.Tui;
using Factory.Cli.Work;

namespace Factory.Tests;

/// <summary>Where `g` in the view runs groma's map (change groma-maps, view spec).</summary>
public sealed class GromaHandOffTests : IDisposable
{
    readonly FactoryRun run = new();

    public void Dispose() => run.Dispose();

    static readonly WorkItem Task = new(ItemKind.Task, "T-1", "A task", "To Do");
    static readonly WorkItem Change = new(ItemKind.Change, "add-imu", "Add IMU", "in-progress", Repo: "teensypilot");
    static readonly WorkItem Element = new(ItemKind.Element, "imu-driver", "IMU driver", "", Repo: "teensypilot");
    static readonly WorkItem OwnElement = new(ItemKind.Element, "factory-cli", "factory CLI", "");

    /// <summary>Maps exist for teensypilot and the workspace; a repo's folder is its name, the workspace's is "ws".</summary>
    static string? Maps(string? repo) => repo switch { "teensypilot" => "targets/teensypilot", null => "ws", _ => null };

    [Fact]
    public void A_selected_element_link_opens_its_repo_map()
    {
        var r = GromaHandOff.For(Task, Element, hasGroma: true, Maps);

        Assert.Equal(new GromaHandOff.Result("targets/teensypilot", null), r);
    }

    [Fact]
    public void A_selected_element_item_opens_its_repo_map() =>
        Assert.Equal("targets/teensypilot", GromaHandOff.For(Element, null, true, Maps).Cwd);

    [Fact]
    public void Another_item_opens_its_repo_map() =>
        Assert.Equal("targets/teensypilot", GromaHandOff.For(Change, null, true, Maps).Cwd);

    [Fact]
    public void A_link_that_is_not_an_element_falls_back_to_the_selected_item() =>
        Assert.Equal("targets/teensypilot", GromaHandOff.For(Change, Task, true, Maps).Cwd);

    [Fact]
    public void An_item_of_the_workspace_opens_the_workspace_map()
    {
        Assert.Equal("ws", GromaHandOff.For(Task, null, true, Maps).Cwd);
        Assert.Equal("ws", GromaHandOff.For(Task, OwnElement, true, Maps).Cwd);
    }

    [Fact]
    public void An_item_of_no_repo_opens_the_chosen_repos_map_but_an_element_its_own()
    {
        Assert.Equal("targets/teensypilot", GromaHandOff.For(Task, null, true, Maps, "teensypilot").Cwd);
        Assert.Equal("targets/teensypilot", GromaHandOff.For(Change, null, true, Maps, "shop").Cwd);
        Assert.Equal("ws", GromaHandOff.For(Task, OwnElement, true, Maps, "teensypilot").Cwd);
        Assert.Equal("shop has no groma map; run: factory map shop", GromaHandOff.For(Task, null, true, Maps, "shop").Message);
    }

    [Fact]
    public void No_map_says_so_and_names_factory_map()
    {
        var r = GromaHandOff.For(Change, null, true, _ => null);

        Assert.Null(r.Cwd);
        Assert.Equal("teensypilot has no groma map; run: factory map teensypilot", r.Message);
        Assert.Equal("The workspace has no groma map of its own.", GromaHandOff.For(Task, null, true, _ => null).Message);
    }

    [Fact]
    public void No_groma_says_so()
    {
        var r = GromaHandOff.For(Element, null, hasGroma: false, Maps);

        Assert.Null(r.Cwd);
        Assert.Equal("groma is not installed; run: factory install", r.Message);
    }

    [Fact]
    public void MapFolder_finds_a_footprint_none_map_in_targets()
    {
        run.Write("targets/teensypilot/groma/project.md", "---\n");

        Assert.Equal(Path.Combine(run.Workspace, "targets", "teensypilot"), GromaHandOff.MapFolder(run.Workspace, "teensypilot"));
        Assert.Null(GromaHandOff.MapFolder(run.Workspace, "other"));
        Assert.Null(GromaHandOff.MapFolder(run.Workspace, null));
        run.Write("groma/project.md", "---\n");
        Assert.Equal(run.Workspace, GromaHandOff.MapFolder(run.Workspace, null));
    }
}
