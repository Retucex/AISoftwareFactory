namespace Factory.Tests;

// End to end: tasks-md run from a registered product repo, where the board and
// the change live depends on the repo's footprint (conventions §2.3).
public class TasksMdRepoTests : RepoTestBase
{
    const string Config = "default_status: \"To Do\"\nstatuses: [\"To Do\", \"In Progress\", \"Done\"]\n";

    static string Task(string id, string status, string labels) =>
        $"---\nid: {id}\ntitle: Slice {id}\nstatus: {status}\nlabels: {labels}\ndependencies: []\n---\n";

    void Register(string footprint)
    {
        ListWorkspaces(run.Workspace);
        File.WriteAllText(Path.Combine(run.Workspace, "knowledge", "repos", "teensypilot.md"),
            FactoryRun.Doc("type: repo", "title: TeensyPilot", "resource: https://example.com/acme/TeensyPilot.git", $"footprint: {footprint}"));
        Directory.CreateDirectory(Path.Combine(repo, "openspec", "changes", "add-imu"));
    }

    static void Board(string dir, string id)
    {
        Directory.CreateDirectory(Path.Combine(dir, "backlog", "tasks"));
        File.WriteAllText(Path.Combine(dir, "backlog", "config.yml"), Config);
        File.WriteAllText(Path.Combine(dir, "backlog", "tasks", $"{id.ToLowerInvariant()} - a.md"), Task(id, "Done", "[add-imu]"));
    }

    [Fact]
    public void At_footprint_full_reads_the_repos_own_board()
    {
        Register("full");
        Board(repo, "TASK-1");
        Board(run.Workspace, "PF-9"); // the workspace's board is not the repo's

        var r = run.RunIn(repo, "tasks-md", "add-imu");

        Assert.Equal(0, r.ExitCode);
        var text = File.ReadAllText(Path.Combine(repo, "openspec", "changes", "add-imu", "tasks.md"));
        Assert.Contains("- [x] TASK-1 Slice TASK-1", text);
        Assert.DoesNotContain("PF-9", text);
    }

    [Fact]
    public void At_footprint_specs_reads_the_workspaces_board()
    {
        Register("specs");
        Board(run.Workspace, "PF-9");

        var r = run.RunIn(repo, "tasks-md", "add-imu");

        Assert.Equal(0, r.ExitCode);
        var text = File.ReadAllText(Path.Combine(repo, "openspec", "changes", "add-imu", "tasks.md"));
        Assert.Contains("- [x] PF-9 Slice PF-9", text);
    }

    [Theory]
    [InlineData("none")]
    [InlineData("specs")]
    public void The_repos_board_in_targets_and_older_slices_on_the_workspaces_are_read(string footprint)
    {
        Register(footprint);
        var target = Path.Combine(run.Workspace, "targets", "teensypilot");
        var store = footprint == "none" ? target : repo;
        Directory.CreateDirectory(Path.Combine(store, "openspec", "changes", "add-imu"));
        if (footprint == "none") Directory.Delete(Path.Combine(repo, "openspec"), true);
        Board(run.Workspace, "PF-9");
        Board(target, "TP-1");
        File.WriteAllText(Path.Combine(target, "backlog", "config.yml"), Config.Replace("Done", "Shipped"));
        File.WriteAllText(Path.Combine(target, "backlog", "tasks", "tp-1 - a.md"), Task("TP-1", "Shipped", "[add-imu]"));

        var r = run.RunIn(repo, "tasks-md", "add-imu");

        Assert.Equal((0, ""), (r.ExitCode, r.Stderr));
        Assert.Contains("- [x] PF-9 Slice PF-9\n- [x] TP-1 Slice TP-1\n", File.ReadAllText(Path.Combine(store, "openspec", "changes", "add-imu", "tasks.md")));
    }
}
