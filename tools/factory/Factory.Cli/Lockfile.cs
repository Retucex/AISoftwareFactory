namespace Factory.Cli;

/// <summary>An npm package the release installs.</summary>
public sealed record LockPackage(string Name, string Npm, string Version, string Bin, bool Required);

/// <summary>
/// A skills repo the release checks out at an exact commit. <paramref name="Forks"/> are its
/// skills the factory has forked into factory skills; adapters leave them out (decision-17).
/// </summary>
public sealed record LockSkills(string Name, string Git, string Sha, bool Required, IReadOnlyList<string> Forks)
{
    public string Short => Sha.Length > 7 ? Sha[..7] : Sha;
}

/// <summary>A groma scanner plugin a map may use, at exactly this version (docs/distribution.md §1).</summary>
public sealed record LockScanner(string Id, string Npm, string Version)
{
    /// <summary>The source groma records for it: <c>&lt;npm&gt;@&lt;version&gt;</c>.</summary>
    public string Source => $"{Npm}@{Version}";
}

/// <summary>The factory binary for one platform.</summary>
public sealed record LockBinary(string Platform, string Url, string Sha256);

/// <summary>factory.lock.yml: every pinned dependency of a toolkit release (docs/distribution.md §1).</summary>
public sealed record Lockfile(
    string Toolkit,
    string NodeMin,
    IReadOnlyList<LockPackage> Packages,
    IReadOnlyList<LockSkills> Skills,
    IReadOnlyList<LockBinary> Binaries,
    IReadOnlyList<LockScanner> Scanners)
{
    public static Lockfile Load(string path)
    {
        var y = Yaml.Load(path);
        string F(IReadOnlyDictionary<string, string> i, string k) => i.TryGetValue(k, out var v) ? v : "";
        bool Req(IReadOnlyDictionary<string, string> i) => F(i, "required") == "true";
        return new Lockfile(
            y.Scalar("toolkit") ?? throw new FactoryException($"lockfile has no toolkit version: {path}"),
            y.Scalar("node") ?? "",
            y.Items("packages").Select(i => new LockPackage(F(i, "name"), F(i, "npm"), F(i, "version"), F(i, "bin"), Req(i)))
                .Where(p => p.Name.Length > 0).ToList(),
            y.Items("skills").Zip(y.ItemLists("skills", "forks"), (i, forks) => new LockSkills(F(i, "name"), F(i, "git"), F(i, "sha"), Req(i), forks))
                .Where(s => s.Name.Length > 0).ToList(),
            y.Items("binaries").Select(i => new LockBinary(F(i, "platform"), F(i, "url"), F(i, "sha256")))
                .Where(b => b.Platform.Length > 0).ToList(),
            y.Items("scanners").Select(i => new LockScanner(F(i, "id"), F(i, "npm"), F(i, "version")))
                .Where(s => s.Npm.Length > 0 && s.Version.Length > 0).ToList());
    }

    /// <summary>The lockfile's sha256 for <paramref name="platform"/>'s binary, or null.</summary>
    public string? BinarySha(string platform) => Binaries.FirstOrDefault(b => b.Platform == platform)?.Sha256 is { Length: > 0 } s ? s : null;
}
