using System.Globalization;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory releases [--remove]`: lists the installed toolkit releases, their size and what uses
/// each; --remove asks, in a terminal, before deleting each unused one (decision-18). There is no
/// --yes: deleting a release is always a person's answer about that release.
/// </summary>
public static class ReleasesCommand
{
    public static int Run(string[] args, string cwd, Output output, TextReader input)
    {
        var remove = args switch
        {
            [] => false,
            ["--remove"] => true,
            _ => throw new FactoryException("releases: usage: factory releases [--remove]"),
        };
        if (OperatingSystem.IsWindows()) throw new FactoryException("releases: works on Linux and macOS only for now (TASK-184)");

        var toolkit = Toolkit.Locate();
        Releases all;
        try { all = Releases.Survey(toolkit, cwd); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException($"releases: cannot read {Machine.DataDir}: {e.Message}");
        }
        var sizes = all.Installed.ToDictionary(r => r.Version, r => Releases.Size(r.Dir));
        output.Say(all.Installed.Count == 0 ? $"No toolkit release in {all.Dir}" : $"Toolkit releases in {all.Dir}");
        foreach (var r in all.Installed)
        {
            var state = r.Users.Count > 0 ? "in use" : all.Doubts.Count > 0 ? "no known use" : "unused";
            output.Say($"  {r.Version,-10} {Mb(sizes[r.Version]),8}  {state}");
            foreach (var user in r.Users) output.Say($"             {user}");
        }
        foreach (var left in all.LeftAlone) output.Info(left);
        foreach (var doubt in all.Doubts) output.Warn(doubt);

        output.Say("");
        if (all.Doubts.Count > 0)
        {
            output.Say("Any release may be in use until the warnings above are fixed, so none can be removed.");
            return remove ? 1 : 0;
        }
        var unused = all.Unused;
        if (unused.Count == 0)
        {
            output.Say("Nothing to remove.");
            return 0;
        }
        if (!remove)
        {
            output.Say($"{unused.Count} unused, {Mb(unused.Sum(r => sizes[r.Version]))}. To be asked about each: factory releases --remove");
            return 0;
        }
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            throw new FactoryException("releases: --remove asks before each removal, so it needs a terminal; nothing was removed");

        var ok = true;
        foreach (var r in unused)
        {
            output.Writer.Write($"Remove {r.Version} ({Mb(sizes[r.Version])})? [y/N] ");
            if (input.ReadLine()?.Trim() is not ("y" or "Y" or "yes"))
            {
                output.Say($"        kept {r.Version}");
                continue;
            }
            try
            {
                // The question may have waited a while: a workspace may name it by now.
                if (Releases.Survey(toolkit, cwd).Unused.All(u => u.Version != r.Version))
                {
                    output.Warn($"{r.Version} changed or came into use meanwhile; kept. Run factory releases to see why");
                    ok = false;
                    continue;
                }
                Releases.Remove(r);
                output.Ok($"removed {r.Version}");
            }
            catch (Exception e) when (e is FactoryException or IOException or UnauthorizedAccessException)
            {
                output.Bad(e.Message);
                ok = false;
            }
        }
        return ok ? 0 : 1;
    }

    static string Mb(long bytes) =>
        bytes is > 0 and < 1_000_000 ? "<1 MB" : $"{(bytes / 1e6).ToString("0", CultureInfo.InvariantCulture)} MB";
}
