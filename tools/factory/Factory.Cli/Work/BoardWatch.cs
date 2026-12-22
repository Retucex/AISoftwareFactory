using Factory.Cli.Backlog;

namespace Factory.Cli.Work;

/// <summary>
/// Tells the work view when something it reads has changed on disk, so it can
/// read the workspace again (TASK-66). It uses the OS's file notifications
/// (inotify, FSEvents, ReadDirectoryChangesW), not polling: idle, it costs
/// nothing. A burst of writes (a `backlog task edit`, a `git checkout`) gives one
/// call to <c>changed</c>, once the folders have been quiet for <c>quiet</c>.
/// </summary>
public sealed class BoardWatch : IDisposable
{
    readonly List<FileSystemWatcher> watchers = [];
    readonly ITimer timer;
    readonly TimeSpan quiet;

    /// <param name="clock">What times the quiet; a test gives its own.</param>
    public BoardWatch(IEnumerable<string> folders, TimeSpan quiet, Action changed, TimeProvider? clock = null)
    {
        this.quiet = quiet;
        timer = (clock ?? TimeProvider.System).CreateTimer(_ => changed(), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        foreach (var folder in folders.Distinct())
        {
            if (!Directory.Exists(folder)) continue;
            try
            {
                var w = new FileSystemWatcher(folder) { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite };
                w.Changed += OnChange;
                w.Created += OnChange;
                w.Deleted += OnChange;
                w.Renamed += OnChange;
                // A lost event (the OS buffer overflowed) may have been a change: read again.
                w.Error += (_, _) => Poke();
                w.EnableRaisingEvents = true;
                watchers.Add(w);
            }
            // Out of watches (inotify's per-user limit) or a folder gone: the view still reloads on r.
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { }
        }
    }

    /// <summary>How many folders are watched; 0 means only `r` reloads.</summary>
    public int Watching => watchers.Count;

    /// <summary>
    /// The folders the view reads from: the board (backlog/), the knowledge
    /// docs, and each OpenSpec store's openspec/ and groma map. Not a target
    /// repo's whole tree: only the parts the view shows.
    /// </summary>
    public static List<string> Folders(string ws)
    {
        var folders = new List<string> { Path.Combine(ws, "backlog"), Path.Combine(ws, "knowledge") };
        foreach (var store in LinkCheck.Stores(ws).Append(ws))
        {
            folders.Add(Path.Combine(store, "openspec"));
            folders.Add(Path.Combine(store, "groma"));
            folders.Add(Path.Combine(store, ".groma"));
        }
        return folders.Where(Directory.Exists).Distinct().ToList();
    }

    void OnChange(object sender, FileSystemEventArgs e) => Event(e);

    /// <summary>One notification from the OS.</summary>
    internal void Event(FileSystemEventArgs e)
    {
        if (Scratch(e.Name) || (e is RenamedEventArgs r && Scratch(r.Name) && Scratch(r.OldName))) return;
        Poke();
    }

    /// <summary>Editor swap and backup files change on every keystroke and mean nothing to the view.</summary>
    static bool Scratch(string? name)
    {
        var file = Path.GetFileName(name ?? "");
        return file.EndsWith(".swp", StringComparison.Ordinal) || file.EndsWith(".swx", StringComparison.Ordinal)
            || file.EndsWith('~') || file.StartsWith(".#", StringComparison.Ordinal) || file == "4913";
    }

    // Each event pushes the deadline back, so the call comes once the burst ends.
    void Poke() => timer.Change(quiet, Timeout.InfiniteTimeSpan);

    public void Dispose()
    {
        foreach (var w in watchers) w.Dispose();
        timer.Dispose();
    }
}
