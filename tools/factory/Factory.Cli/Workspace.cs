namespace Factory.Cli;

/// <summary>Finding a workspace: the folder that holds factory.yml.</summary>
public static class Workspace
{
    public const string ConfigFile = "factory.yml";

    /// <summary>
    /// The workspace for a command: <paramref name="given"/> (from --workspace)
    /// when set, else the nearest folder at or above <paramref name="cwd"/>.
    /// </summary>
    public static string Resolve(string command, string? given, string cwd)
    {
        if (!string.IsNullOrEmpty(given))
        {
            var dir = Path.GetFullPath(given, cwd);
            if (!File.Exists(Path.Combine(dir, ConfigFile))) throw new FactoryException($"{command}: no {ConfigFile} in {given}");
            return dir;
        }
        return Toolkit.FindUp(cwd, ConfigFile) ?? throw new FactoryException($"{command}: no {ConfigFile} here or above");
    }
}
