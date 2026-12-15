using Factory.Cli.Work;

namespace Factory.Tests;

// The work view reads the workspace again when a folder it reads changes (TASK-66).
public class BoardWatchTests
{
    [Fact]
    public void A_burst_of_writes_gives_one_call_and_scratch_files_give_none()
    {
        var ws = Directory.CreateTempSubdirectory("factory-watch-").FullName;
        try
        {
            var tasks = Directory.CreateDirectory(Path.Combine(ws, "backlog", "tasks")).FullName;
            Directory.CreateDirectory(Path.Combine(ws, "knowledge"));
            var calls = 0;
            using var watch = new BoardWatch(BoardWatch.Folders(ws), TimeSpan.FromMilliseconds(200), () => Interlocked.Increment(ref calls));
            Assert.Equal(2, watch.Watching);
            // macOS can deliver the folders' own creation late, as one reload: count from after it settles.
            Thread.Sleep(600);
            var before = Volatile.Read(ref calls);

            File.WriteAllText(Path.Combine(tasks, ".task-1.md.swp"), "x");
            Thread.Sleep(600);
            Assert.Equal(before, Volatile.Read(ref calls));

            for (var i = 0; i < 5; i++) File.WriteAllText(Path.Combine(tasks, "task-1.md"), $"v{i}");
            var until = DateTime.UtcNow.AddSeconds(5);
            while (Volatile.Read(ref calls) == before && DateTime.UtcNow < until) Thread.Sleep(50);
            Thread.Sleep(500);
            Assert.Equal(before + 1, Volatile.Read(ref calls));
        }
        finally { Directory.Delete(ws, true); }
    }

    [Fact]
    public void Watches_only_the_folders_the_view_reads()
    {
        var ws = Directory.CreateTempSubdirectory("factory-watch-").FullName;
        try
        {
            foreach (var d in new[] { "backlog", "openspec", "targets/app/openspec", "targets/app/src", "targets/app/groma" })
                Directory.CreateDirectory(Path.Combine(ws, d));
            var rel = BoardWatch.Folders(ws).Select(f => Path.GetRelativePath(ws, f).Replace('\\', '/')).Order(StringComparer.Ordinal);
            Assert.Equal(["backlog", "openspec", "targets/app/groma", "targets/app/openspec"], rel);
        }
        finally { Directory.Delete(ws, true); }
    }
}
