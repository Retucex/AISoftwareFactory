namespace Factory.Cli;

/// <summary>The toolkit this binary belongs to: its folder and its lockfile.</summary>
public sealed record Toolkit(string Dir, string LockPath, string Version)
{
    public const string LockFile = "factory.lock.yml";

    /// <summary>
    /// Finds the toolkit: FACTORY_TOOLKIT_DIR when the checkout shim sets it, else
    /// the nearest folder at or above the binary that holds the lockfile.
    /// </summary>
    public static Toolkit Locate()
    {
        var fromEnv = Environment.GetEnvironmentVariable("FACTORY_TOOLKIT_DIR");
        var dir = !string.IsNullOrEmpty(fromEnv) ? fromEnv : FindUp(AppContext.BaseDirectory, LockFile)
            ?? throw new FactoryException($"lockfile not found above {AppContext.BaseDirectory}");
        return Load(dir);
    }

    public static Toolkit Load(string dir)
    {
        var lockPath = Path.Combine(dir, LockFile);
        if (!File.Exists(lockPath)) throw new FactoryException($"lockfile not found: {lockPath}");
        var version = Yaml.Load(lockPath).Scalar("toolkit");
        if (string.IsNullOrEmpty(version)) throw new FactoryException($"lockfile has no toolkit version: {lockPath}");
        return new Toolkit(dir, lockPath, version);
    }

    /// <summary>The whole lockfile.</summary>
    public Lockfile Lock() => Lockfile.Load(LockPath);

    /// <summary>The release folder this toolkit installs into (FACTORY_HOME/&lt;version&gt;).</summary>
    public Release Release => new(Machine.ReleaseDir(Version));

    /// <summary>Nearest folder at or above <paramref name="start"/> that holds <paramref name="file"/>.</summary>
    public static string? FindUp(string start, string file)
    {
        for (var d = new DirectoryInfo(Path.GetFullPath(start)); d is not null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, file))) return d.FullName;
        return null;
    }
}
