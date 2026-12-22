using Factory.Cli.Work;

namespace Factory.Tests;

// The work view reads the workspace again when a folder it reads changes (TASK-66).
public class BoardWatchTests
{
    /// <summary>A clock a test moves by hand, for one timer.</summary>
    sealed class HandClock : TimeProvider
    {
        readonly List<OneTimer> timers = [];
        TimeSpan now;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var t = new OneTimer(this, () => callback(state));
            t.Change(dueTime, period);
            timers.Add(t);
            return t;
        }

        public void Pass(int ms)
        {
            now += TimeSpan.FromMilliseconds(ms);
            foreach (var t in timers) t.Fire();
        }

        sealed class OneTimer(HandClock clock, Action call) : ITimer
        {
            TimeSpan? due;

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                due = dueTime == Timeout.InfiniteTimeSpan ? null : clock.now + dueTime;
                return true;
            }

            public void Fire()
            {
                if (due is not { } at || clock.now < at) return;
                due = null;
                call();
            }

            public void Dispose() => due = null;
            public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
        }
    }

    static FileSystemEventArgs Wrote(string name) => new(WatcherChangeTypes.Changed, "tasks", name);

    // On a clock and notifications of the test's own: how late an OS delivers its notifications differs from run to run (TASK-185).
    [Fact]
    public void A_burst_of_writes_gives_one_call_once_it_ends_and_scratch_files_give_none()
    {
        var (clock, calls) = (new HandClock(), 0);
        using var watch = new BoardWatch([], TimeSpan.FromMilliseconds(200), () => calls++, clock);

        watch.Event(Wrote(".task-1.md.swp"));
        watch.Event(new RenamedEventArgs(WatcherChangeTypes.Renamed, "tasks", "task-1.md~", "4913"));
        clock.Pass(1000);
        Assert.Equal(0, calls);

        for (var i = 0; i < 5; i++) { watch.Event(Wrote("task-1.md")); clock.Pass(150); }
        Assert.Equal(0, calls); // 750 ms in, but never quiet for 200
        clock.Pass(50);
        Assert.Equal(1, calls);
        clock.Pass(1000);
        Assert.Equal(1, calls);

        watch.Event(Wrote("task-1.md"));
        clock.Pass(200);
        Assert.Equal(2, calls);
    }

    [Fact]
    public void A_file_written_in_a_watched_folder_gives_a_call()
    {
        var ws = Directory.CreateTempSubdirectory("factory-watch-").FullName;
        try
        {
            var tasks = Directory.CreateDirectory(Path.Combine(ws, "backlog", "tasks")).FullName;
            Directory.CreateDirectory(Path.Combine(ws, "knowledge"));
            using var called = new AutoResetEvent(false);
            using var watch = new BoardWatch(BoardWatch.Folders(ws), TimeSpan.FromMilliseconds(200), () => called.Set());
            Assert.Equal(2, watch.Watching);
            while (called.WaitOne(600)) { } // macOS can deliver the folders' own creation late
            File.WriteAllText(Path.Combine(tasks, "task-1.md"), "x");
            Assert.True(called.WaitOne(TimeSpan.FromSeconds(10)));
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
