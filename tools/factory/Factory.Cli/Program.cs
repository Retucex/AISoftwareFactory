namespace Factory.Cli;

// Entry point for the ported factory commands. tools/factory/factory (the shell
// dispatcher) sends a command here only when it is in its `ported` list; every
// other command still runs in shell until it is ported (decision-6).
public static class Program
{
    public static int Main(string[] args)
    {
        var cmd = args.Length > 0 ? args[0] : "help";
        try
        {
            return cmd switch
            {
                "version" or "--version" => Version(),
                _ => Fail($"{cmd} is not a ported command; run it through tools/factory/factory", 2),
            };
        }
        catch (FactoryException e)
        {
            return Fail(e.Message, 1);
        }
    }

    static int Version()
    {
        Console.Out.WriteLine(Toolkit.Locate().Version);
        return 0;
    }

    static int Fail(string message, int code)
    {
        Console.Error.WriteLine($"factory: {message}");
        return code;
    }
}

/// <summary>An error to report as `factory: message` with exit code 1.</summary>
public sealed class FactoryException(string message) : Exception(message);
