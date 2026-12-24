using System.Text.Json;

namespace Factory.Tests;

/// <summary><see cref="FootprintTestBase"/> with a backlog that keeps boards (<see cref="BacklogStub"/>), and items of the workspace's own on its board.</summary>
public abstract class FootprintBoardTestBase : FootprintTestBase
{
    protected string Target => Path.Combine(ws, "targets", Id);

    protected FootprintBoardTestBase()
    {
        if (Skip) return;
        Stub(Path.Combine(bin, "backlog"), BacklogStub.Script);
        // A board of the workspace's own, whose decisions use the numbers the repo's will.
        Directory.Delete(Path.Combine(ws, "backlog"), true);
        Backlog(ws, "init", "ws", "--defaults", "--integration-mode", "none", "--auto-open-browser", "false", "--include-remote", "false");
        var config = Path.Combine(ws, "backlog", "config.yml");
        File.WriteAllText(config, File.ReadAllText(config).Replace("task_prefix: \"task\"", "task_prefix: \"ws\""));
        Backlog(ws, "task", "create", "-l", "global", "--ac", "Done", "--", "The workspace's own");
        Backlog(ws, "task", "create", "-l", "global", "--ac", "Done", "--", "Its second");
        Backlog(ws, "decision", "create", "-s", "accepted", "--", "One workspace");
    }

    protected override void Slice(string board) { }

    protected string Backlog(string dir, params string[] args)
    {
        var r = run.RunProgram(Path.Combine(bin, "backlog"), dir, null, Env, args);
        Assert.True(r.ExitCode == 0, string.Join(' ', args) + "\n" + r.Stdout + r.Stderr);
        return r.Stdout;
    }

    protected JsonElement View(string dir, string kind, string id) => JsonDocument.Parse(Backlog(dir, kind, "view", id, "--json")).RootElement.GetProperty(kind);

    protected string[] Ids(string dir, string kind) => JsonDocument.Parse(Backlog(dir, kind, "list", "--json")).RootElement.GetProperty(kind + "s").EnumerateArray()
        .Select(t => t.GetProperty("id").GetString()!).Order(StringComparer.Ordinal).ToArray();

    protected static string Escaped(string name) => Uri.EscapeDataString(name);

    protected RunResult To(string footprint, params string[] args) => In(ws, ["footprint", Id, footprint, .. args]);

    protected static string[] Strings(JsonElement e, string key) => e.GetProperty(key).EnumerateArray().Select(x => x.GetString()!).ToArray();
}
