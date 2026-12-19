namespace Factory.Cli.Commands;

/// <summary>
/// `factory path [FILE]`: where a file of the running toolkit is (a doc, a template), or the
/// toolkit's folder. Instructions name toolkit files this way, so they hold no release's path.
/// </summary>
public static class PathCommand
{
    public static int Run(string[] args, Output output)
    {
        if (args.Length > 1 || args is [['-', ..]]) throw new FactoryException("path: usage: factory path [<file in the toolkit, such as docs/workflow.md>]");
        var toolkit = Toolkit.Locate().Dir;
        var path = args is [var file] ? Path.GetFullPath(file, toolkit) : toolkit;
        if (!File.Exists(path) && !Directory.Exists(path)) throw new FactoryException($"path: the toolkit has no {args[0]} ({path})");
        output.Say(path);
        return 0;
    }
}
