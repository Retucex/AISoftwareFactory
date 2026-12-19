using System.Collections.Concurrent;

namespace Factory.Cli;

/// <summary>
/// What one command, or one load of the work view, reads from the owning tools.
/// Each call starts a process (a tenth of a second or more), so reads that do not
/// wait on each other are started together with <see cref="Start"/>, and the same
/// call is made once and its answer kept. Only for calls that change nothing. Make
/// a new one to read again. Safe to use from several threads.
/// </summary>
public sealed class ToolReads
{
    // As many tools at once as the machine has processors: more only take turns.
    static readonly SemaphoreSlim Slots = new(Math.Max(2, Environment.ProcessorCount));

    readonly ConcurrentDictionary<string, Lazy<Task<(int Code, string Stdout, string Stderr)>>> runs = new(StringComparer.Ordinal);

    /// <summary>Starts a call without waiting for it; <see cref="Run"/> with the same arguments gives its answer.</summary>
    public Task<(int Code, string Stdout, string Stderr)> Start(string tool, string cwd, params string[] args) =>
        runs.GetOrAdd(string.Join('\0', [tool, Path.GetFullPath(cwd), .. args]), _ => new(() =>
            // A thread of its own: these block, and the pool adds threads too slowly for a few dozen.
            Task.Factory.StartNew(() =>
            {
                Slots.Wait();
                try { return Machine.RunSplit(tool, cwd, args); }
                finally { Slots.Release(); }
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default))).Value;

    /// <summary>A call's exit code and output, started now unless it was before.</summary>
    public (int Code, string Stdout, string Stderr) Run(string tool, string cwd, params string[] args) =>
        Start(tool, cwd, args).GetAwaiter().GetResult();

    /// <summary>A call's standard output; a call that fails is an error.</summary>
    public string Call(string tool, string cwd, params string[] args) => Output(Run(tool, cwd, args), tool, cwd, args);

    /// <summary>The standard output of a call that worked, or the error that says which one did not.</summary>
    internal static string Output((int Code, string Stdout, string Stderr) run, string tool, string cwd, string[] args) =>
        run.Code == 0 ? run.Stdout
            : throw new FactoryException($"links: {Path.GetFileName(tool)} {string.Join(' ', args)} failed in {cwd}: {(run.Stdout + run.Stderr).Trim()}");
}
