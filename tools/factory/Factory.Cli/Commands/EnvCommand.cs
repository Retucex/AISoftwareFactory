namespace Factory.Cli.Commands;

/// <summary>
/// `factory env [--shell sh|pwsh]`: the shell lines that put this release's tools on PATH,
/// for `eval "$(factory env)"` or, in PowerShell, `factory env --shell pwsh | Invoke-Expression`.
/// </summary>
public static class EnvCommand
{
    public static int Run(string[] args, Output output)
    {
        var shell = "sh";
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--shell" when i + 1 < args.Length: shell = args[++i]; break;
                default: throw new FactoryException($"env: unknown option {args[i]}");
            }
        }
        var toolkit = Toolkit.Locate();
        var rel = toolkit.Release;
        // A folder that is not there on PATH would leave every tool unfound with no word why (TASK-171).
        if (!Directory.Exists(rel.Dir))
            throw new FactoryException($"env: toolkit {toolkit.Version} is not installed ({rel.Dir} is missing); install it with: {Backlog.LinkCheck.InstallCommand(toolkit)}");
        switch (shell)
        {
            case "sh":
                output.Say($"export FACTORY_RELEASE=\"{rel.Dir}\"");
                output.Say($"export PATH=\"{rel.Bin}:$PATH\"");
                break;
            case "pwsh":
                output.Say($"$env:FACTORY_RELEASE = '{rel.Dir.Replace("'", "''")}'");
                output.Say($"$env:PATH = '{rel.Bin.Replace("'", "''")}' + [IO.Path]::PathSeparator + $env:PATH");
                break;
            default:
                throw new FactoryException($"env: --shell must be sh or pwsh (found '{shell}')");
        }
        return 0;
    }
}
