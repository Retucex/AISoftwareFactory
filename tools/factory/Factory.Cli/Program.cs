using Factory.Cli.Commands;

namespace Factory.Cli;

// Entry point for every factory command (decision-6). A release's bin/factory is
// this binary; in a checkout, tools/factory/factory picks the build to run.
public static class Program
{
    public static int Main(string[] args)
    {
        var cmd = args.Length > 0 ? args[0] : "help";
        var rest = args.Length > 0 ? args[1..] : [];
        // UTF-8 on every OS, as the shell wrote; Windows would otherwise use the console code page.
        var output = new Output(new StreamWriter(Console.OpenStandardOutput(), Output.Utf8) { AutoFlush = true });
        Console.SetError(new StreamWriter(Console.OpenStandardError(), Output.Utf8) { AutoFlush = true });
        // The binary's copy at ~/.local/bin is the Windows launcher (decision-22): it only picks a release and runs it.
        if (Launcher.IsThisProcess) return Launcher.Run(args);
        try
        {
            return cmd switch
            {
                "version" or "--version" => Version(output),
                "env" => EnvCommand.Run(rest, output),
                "path" => PathCommand.Run(rest, output),
                "install" => InstallCommand.Run(rest, output),
                "doctor" => DoctorCommand.Run(rest, Directory.GetCurrentDirectory(), output,
                    new StreamReader(Console.OpenStandardInput(), Output.Utf8)),
                "releases" => ReleasesCommand.Run(rest, Directory.GetCurrentDirectory(), output,
                    new StreamReader(Console.OpenStandardInput(), Output.Utf8)),
                "init" => InitCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "index" => IndexCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "next" => NextCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "work" => WorkCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "notices" => NoticesCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "links" => LinksCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "issue" => IssueCommand.Run(rest, output),
                "map" => MapCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "view" => ViewCommand.Run(rest, Directory.GetCurrentDirectory()),
                "tasks-md" => TasksMdCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "relink" => RelinkCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "register" => RegisterCommand.Run(rest, Directory.GetCurrentDirectory(), output,
                    new StreamReader(Console.OpenStandardInput(), Output.Utf8)),
                "footprint" => FootprintCommand.Run(rest, Directory.GetCurrentDirectory(), output,
                    new StreamReader(Console.OpenStandardInput(), Output.Utf8)),
                "refresh" => RefreshCommand.Run(rest, Directory.GetCurrentDirectory(), output,
                    new StreamReader(Console.OpenStandardInput(), Output.Utf8)),
                "adapter" => AdapterCommand.Run(rest, output),
                "hook" => HookCommand.Run(rest, Directory.GetCurrentDirectory(), output,
                    new StreamReader(Console.OpenStandardInput(), Output.Utf8), Console.Error),
                "usage" => UsageCommand.Run(rest, Directory.GetCurrentDirectory(), output,
                    new StreamReader(Console.OpenStandardInput(), Output.Utf8)),
                "help" or "-h" or "--help" => Help(output.Say),
                "upgrade" => Fail($"{cmd} is planned but not built yet (see docs/distribution.md §6)", 1),
                _ => Unknown(cmd),
            };
        }
        catch (FactoryException e)
        {
            return Fail(e.Message, 1);
        }
    }

    static int Version(Output output)
    {
        output.Say(Toolkit.Locate().Version);
        return 0;
    }

    /// <summary>Every command with its options, one line each (the first line of help).</summary>
    const string Usage = """
        factory: machine operations for the AI Software Factory.

          factory install [--skip-optional]   install this release's pinned tools
          factory doctor [--yes|--check] [--workspace DIR]
                                              check this machine against a workspace
          factory releases [--remove]         installed toolkit releases, their size and what uses each;
                                              --remove asks before deleting each unused one
          factory index [--check | --review [--json]] [--workspace DIR]
                                              check knowledge docs and links, rebuild knowledge/index.md; --review lists candidates
          factory init [--kind K] [--name N] <folder>
                                              create a workspace, or list an existing one
          factory register [--workspace DIR | --yes] [--footprint none|specs|full] [--name ID]
                           [--prefix SHORT] [--tracker TOOL [--tracker-project HOST/PATH]] [--no-map] <repo>
                                              add a product repo to a workspace, with a board of its own whose task IDs
                                              start with its short (--prefix, at most 5 letters);
                                              --tracker: the team's issue tracker;
                                              --no-map: no groma map, so at none the repo is left untouched;
                                              with only the --name of a registered repo: record its new or moved checkout
          factory register --all <folder> [--workspace DIR] [--yes] [--no-map]
                                              pick from the unregistered git repos below a folder, to add at none;
                                              without a terminal it only lists them; --yes adds them all
          factory footprint [--workspace DIR] [--no-map] [--yes] <repo> <none|specs|full>
                                              move a repo's factory files to another footprint, on a branch you review
                                              (into the repo, the same command finishes the move after the merge);
                                              --no-map: give up its map; --yes: later changes in the workspace are
                                              carried over
          factory map [--workspace DIR] [<repo>]
                                              set up, pin and rescan a registered repo's groma map (name or checkout path)
          factory refresh [--yes|--check] [--workspace DIR]
                                              bring a workspace's CLAUDE.md and agents/ docs up to the templates
          factory adapter claude-code|copilot [--remove]
                                              set up Claude Code or Copilot CLI: skills, session hooks, guard
          factory hook session-start|repos|notices|guard [--json]
                                              the hooks the AI tool runs (adapter installs them)
          factory links [--json] [--repo NAME] [--workspace DIR] <id>
                                              an item (task, decision, change, spec, doc) and what links to it
          factory issue <url>                 an issue or pull request of a team's tracker as JSON, read live (docs/bridges.md)
          factory next [--all] [--label L] [--limit N] [--workspace DIR]
                                              what to work on, here or in this repo (--all: in its whole workspace): tasks in progress, ready tasks, changes to archive or slice
          factory work [--repo NAME] [--workspace DIR] <task>
                                              a task's context, from any folder: its repo, checkout, where its files are, its notices
          factory notices [list [--all]] [--workspace DIR]
                                              the temporary instructions a session here loads; list shows what ends each
          factory notices add [options] <title> <body>
                                              add a notice; add --help says how to write one
          factory notices activate|deactivate|rm [--workspace DIR] <id>
                                              switch a notice on or off, or delete it
          factory tasks-md [--repo NAME] [--workspace DIR] <change>
                                              rewrite a change's tasks.md from its Backlog.md tasks
          factory relink [--repo NAME] [--workspace DIR] <change>
                                              point tasks' documentation at an archived change's new folder
          factory usage [SESSION] [--rows] [--from-rows FILE]
                                              token usage of an agent session (docs/usage-report.md)
          factory usage --starts [--sessions N] [--since DATE] [--rows] [--from-rows FILE]
                                              how this folder's sessions started: start context, first calls, docs read
          factory view [--list] [--repo NAME] [--workspace DIR]
                                              browse items and their links in the terminal, of the repo you are in (or --repo),
                                              else of all; --list starts with the list alone
          factory env [--shell sh|pwsh]       print shell lines that put the tools on PATH
          factory path [<file>]               print where a toolkit file is (docs/workflow.md, templates/task.md)
          factory version                     print the toolkit version
          factory help                        print this list
        """;

    static int Help(Action<string> say)
    {
        foreach (var line in Usage.Split('\n')) say(line);
        return 0;
    }

    static int Unknown(string cmd)
    {
        Console.Error.Write($"factory: unknown command: {cmd}\n\n");
        return Help(line => Console.Error.Write(line + "\n")) + 2;
    }

    static int Fail(string message, int code)
    {
        Console.Error.Write($"factory: {message}\n");
        return code;
    }
}

/// <summary>An error to report as `factory: message` with exit code 1.</summary>
public sealed class FactoryException(string message) : Exception(message);
