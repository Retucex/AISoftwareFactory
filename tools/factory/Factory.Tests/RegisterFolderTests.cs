using Factory.Cli.Commands;

namespace Factory.Tests;

/// <summary>
/// `factory register --all` end to end on a folder of real git repos: three to offer (alpha, deep/er/beta and
/// gamma, which has no origin), and beside them a workspace, a worktree, a nested repo, and one repo registered
/// by its origin and one by its checkout only.
/// </summary>
public sealed class RegisterFolderTests : RepoTestBase
{
    readonly string folder;

    public RegisterFolderTests()
    {
        folder = Path.Combine(run.Root, "src");
        if (Skip) return;
        ListWorkspaces(run.Workspace, ws2);
        NewRepo("alpha", "https://person:secret@example.com/acme/alpha.git");
        NewRepo("deep/er/beta", "https://example.com/acme/beta.git");
        NewRepo("gamma", null);
        NewRepo("alpha/vendor/nested", "https://example.com/other/nested.git");
        Git(At("alpha"), "worktree", "add", "-q", At("alpha-worktree"));
        MakeWorkspace(At("a-workspace"));
        // Registered over ssh in another workspace than the default one; cloned here over https.
        NewRepo("known", "https://example.com/acme/known.git");
        File.WriteAllText(Path.Combine(ws2, "knowledge/repos/known.md"), "---\ntype: repo\ntitle: known\ndescription: Known.\nstatus: active\nresource: git@example.com:acme/known.git\nfootprint: none\n---\n");
        NewRepo("known-local", null);
        File.WriteAllText(Path.Combine(ws2, "knowledge/repos/known-local.md"), "---\ntype: repo\ntitle: known-local\ndescription: Known here.\nstatus: active\nresource:\nfootprint: none\n---\n");
        File.WriteAllText(Path.Combine(run.Home, ".config/factory/checkouts"), $"{ws2}\tknown-local\t{At("known-local")}\n");
        Directory.CreateSymbolicLink(At("deep/loop"), folder);
        StubGroma();
    }

    string At(string rel) => Path.Combine(folder, rel);

    void NewRepo(string rel, string? origin)
    {
        var dir = At(rel);
        Directory.CreateDirectory(dir);
        Git(dir, "init", "-q");
        if (origin is not null) Git(dir, "remote", "add", "origin", origin);
        File.WriteAllText(Path.Combine(dir, "main.c"), "int main() {}\n");
        Git(dir, "add", "main.c");
        Commit(dir);
    }

    RunResult InTerminal(string typed, params string[] args) =>
        run.RunInTerminal(typed, [("FACTORY_HOME", factoryHome), ("CALLS", calls)], ["register", .. args]);

    static string[] Docs(string ws) =>
        Directory.GetFiles(Path.Combine(ws, "knowledge", "repos")).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal).ToArray();

    [Fact]
    public void A_person_picks_two_of_three()
    {
        if (Skip || !FactoryRun.HasTerminal) return;
        var third = Snapshot(At("deep/er/beta"));

        // Ticks all three, unticks the second, confirms, and takes the second workspace.
        var r = InTerminal("1-3\n2\n\n2\n", "--all", folder);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("  [ ] 1  alpha  (example.com/acme/alpha)\n  [ ] 2  deep/er/beta  (example.com/acme/beta)\n  [ ] 3  gamma  (no origin)\nTick", r.Stdout);
        Assert.Contains("  [x] 1  alpha  (example.com/acme/alpha)\n  [ ] 2  deep/er/beta  (example.com/acme/beta)\n  [x] 3  gamma  (no origin)\nTick", r.Stdout);
        Assert.Contains($"2 of 2 repos registered in {ws2}", r.Stdout);
        Assert.Equal(["alpha.md", "gamma.md", "known-local.md", "known.md"], Docs(ws2));
        Assert.Contains("\nfootprint: none\n", Read(ws2, "knowledge/repos/alpha.md"));
        Assert.Contains("\nfootprint: none\n", Read(ws2, "knowledge/repos/gamma.md"));
        Assert.Empty(Docs(run.Workspace));
        Assert.Equal(third, Snapshot(At("deep/er/beta")));
        Assert.False(Directory.Exists(Path.Combine(ws2, "targets", "beta")));
        Assert.DoesNotContain("beta", File.ReadAllText(Path.Combine(run.Home, ".config/factory/checkouts")));
    }

    [Fact]
    public void Confirming_with_nothing_ticked_registers_nothing()
    {
        if (Skip || !FactoryRun.HasTerminal) return;

        var r = InTerminal("9\n\n", "--all", folder);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Contains("Not understood, nothing changed: answer numbers from 1 to 3", r.Stdout);
        Assert.Contains("Nothing ticked, so nothing was registered.", r.Stdout);
        Assert.Empty(Docs(run.Workspace));
    }

    [Fact]
    public void Without_a_terminal_it_only_lists()
    {
        if (Skip) return;
        var before = Snapshot(run.Root);

        var r = Register("all\n\n\n", "--all", "src");

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Equal($"""
            Git repos below {folder} that no workspace on this machine registers:
              alpha  (example.com/acme/alpha)
              deep/er/beta  (example.com/acme/beta)
              gamma  (no origin)

            Nothing was registered. In a terminal this command asks which ones; --yes registers them all; factory register <repo> registers one.

            """, r.Stdout);
        Assert.Equal(before, Snapshot(run.Root));
    }

    [Fact]
    public void One_that_fails_is_named_and_the_rest_are_registered()
    {
        if (Skip) return;
        NewRepo("deep/Alpha", "https://example.com/someone/alpha.git"); // the name alpha is taken by then

        var r = Register(null, "--all", "--yes", folder);

        Assert.Equal(1, r.ExitCode);
        Assert.Contains($"3 of 4 repos registered in {run.Workspace}\n  FAIL  deep/Alpha: alpha is already registered in {run.Workspace} (knowledge/repos/alpha.md); "
            + $"if it is another repo, give it a name of its own: factory register --workspace {run.Workspace} --name <name> {At("deep/Alpha")}\n", r.Stdout);
        Assert.Equal(["alpha.md", "beta.md", "gamma.md"], Docs(run.Workspace));
        Assert.Contains("resource: https://person:secret@example.com/acme/alpha.git", Read(run.Workspace, "knowledge/repos/alpha.md"));
    }

    [Fact]
    public void A_repo_whose_index_check_fails_counts_as_registered()
    {
        if (Skip) return;
        run.Write("knowledge/repos/broken.md", "---\ntype: repo\ntitle: broken\n---\n"); // a problem the workspace had before

        var r = Register(null, "--all", "--yes", "--no-map", folder);

        Assert.Equal(1, r.ExitCode);
        Assert.Contains($"3 of 3 repos registered in {run.Workspace}\n  FAIL  alpha: registered, but factory index failed\n", r.Stdout);
        Assert.Equal(["alpha.md", "beta.md", "broken.md", "gamma.md"], Docs(run.Workspace));
    }

    [Fact]
    public void Yes_and_no_map_leave_every_file_in_the_folder_as_it_was()
    {
        if (Skip) return;
        var before = Snapshot(folder);

        var r = Register(null, "--all", "--yes", "--no-map", folder);

        Assert.True(r.ExitCode == 0, r.Stdout + r.Stderr);
        Assert.Equal(before, Snapshot(folder));
        Assert.Equal(["alpha.md", "beta.md", "gamma.md"], Docs(run.Workspace));
        Assert.All(Docs(run.Workspace), d => Assert.Contains("\nmap: none\n", Read(run.Workspace, "knowledge/repos/" + d)));
        Assert.Empty(GromaCalls());

        var again = Register(null, "--all", "--yes", folder);
        Assert.Equal((0, $"No unregistered git repos below {folder}\n"), (again.ExitCode, again.Stdout));
    }

    [Theory]
    [InlineData("alpha", "is in the git repository")]
    [InlineData("alpha/vendor", "is in the git repository")]
    [InlineData("a-workspace", "is a workspace")]
    [InlineData("missing", "no such folder")]
    public void A_folder_it_cannot_take_is_refused(string rel, string message)
    {
        if (Skip) return;

        var r = Register(null, "--all", "--yes", At(rel));

        Assert.Equal(1, r.ExitCode);
        Assert.Contains(message, r.Stderr);
        Assert.Empty(Docs(run.Workspace));
    }

    [Theory]
    [InlineData("--footprint", "full")]
    [InlineData("--name", "x")]
    [InlineData("--tracker", "github")]
    public void Options_for_one_repo_are_refused(string option, string value)
    {
        if (Skip) return;

        var r = Register(null, "--all", "--yes", option, value, folder);

        Assert.Equal(1, r.ExitCode);
        Assert.Contains("--all registers at none and takes only --workspace, --yes and --no-map", r.Stderr);
        Assert.Empty(Docs(run.Workspace));
    }

    [Theory]
    [InlineData("1 3-4", true, "x.xx")]
    [InlineData("1,1", true, "....")]
    [InlineData("all 2", true, "x.xx")]
    [InlineData("1 5", false, "....")]
    [InlineData("3-1", false, "....")]
    [InlineData("-1", false, "....")]
    [InlineData("1-", false, "....")]
    [InlineData("y", false, "....")]
    public void An_answer_ticks_all_it_names_or_nothing(string answer, bool understood, string ticks)
    {
        var ticked = new bool[4];
        Assert.Equal(understood, RegisterFolder.Toggle(ticked, answer));
        Assert.Equal(ticks, string.Concat(ticked.Select(t => t ? 'x' : '.')));
    }
}
