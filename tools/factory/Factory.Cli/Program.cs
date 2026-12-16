using Factory.Cli.Commands;

namespace Factory.Cli;

// Entry point for the ported factory commands. tools/factory/factory (the shell
// dispatcher) sends a command here only when it is in its `ported` list; every
// other command still runs in shell until it is ported (decision-6).
public static class Program
{
    public static int Main(string[] args)
    {
        var cmd = args.Length > 0 ? args[0] : "help";
        var rest = args.Length > 0 ? args[1..] : [];
        // UTF-8 on every OS, as the shell wrote; Windows would otherwise use the console code page.
        var output = new Output(new StreamWriter(Console.OpenStandardOutput(), Output.Utf8) { AutoFlush = true });
        Console.SetError(new StreamWriter(Console.OpenStandardError(), Output.Utf8) { AutoFlush = true });
        try
        {
            return cmd switch
            {
                "version" or "--version" => Version(output),
                "env" => EnvCommand.Run(rest, output),
                "install" => InstallCommand.Run(rest, output),
                "doctor" => DoctorCommand.Run(rest, Directory.GetCurrentDirectory(), output,
                    new StreamReader(Console.OpenStandardInput(), Output.Utf8)),
                "init" => InitCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "index" => IndexCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "next" => NextCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "links" => LinksCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "map" => MapCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "view" => ViewCommand.Run(rest, Directory.GetCurrentDirectory()),
                "tasks-md" => TasksMdCommand.Run(rest, Directory.GetCurrentDirectory(), output),
                "register" => RegisterCommand.Run(rest, Directory.GetCurrentDirectory(), output,
                    new StreamReader(Console.OpenStandardInput(), Output.Utf8)),
                "refresh" => RefreshCommand.Run(rest, Directory.GetCurrentDirectory(), output,
                    new StreamReader(Console.OpenStandardInput(), Output.Utf8)),
                "adapter" => AdapterCommand.Run(rest, output),
                "hook" => HookCommand.Run(rest, Directory.GetCurrentDirectory(), output,
                    new StreamReader(Console.OpenStandardInput(), Output.Utf8), Console.Error),
                "usage" => UsageCommand.Run(rest, Directory.GetCurrentDirectory(), output,
                    new StreamReader(Console.OpenStandardInput(), Output.Utf8)),
                _ => Fail($"{cmd} is not a ported command; run it through tools/factory/factory", 2),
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

    static int Fail(string message, int code)
    {
        Console.Error.Write($"factory: {message}\n");
        return code;
    }
}

/// <summary>An error to report as `factory: message` with exit code 1.</summary>
public sealed class FactoryException(string message) : Exception(message);
