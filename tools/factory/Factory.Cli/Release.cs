using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;

namespace Factory.Cli;

/// <summary>
/// An installed release folder (FACTORY_HOME/&lt;version&gt;): the toolkit copy, npm tools,
/// skills checkouts and bin/ links that `factory install` writes and `factory doctor` checks.
/// </summary>
public sealed record Release(string Dir)
{
    public string Bin => Path.Combine(Dir, "bin");
    public string ToolkitCopy => Path.Combine(Dir, "toolkit");
    public static string BinaryName => OperatingSystem.IsWindows() ? "factory.exe" : "factory";

    /// <summary>The release's copy of the factory binary.</summary>
    public string Binary => Path.Combine(ToolkitCopy, "tools", "factory", ".build", BinaryName);

    /// <summary>Left beside <see cref="Binary"/> when it is a local build, not the lockfile's.</summary>
    public string LocalBuildMarker => Binary + ".local-build";

    /// <summary>The version of npm package <paramref name="npm"/> in this release, or null.</summary>
    public string? InstalledVersion(string npm)
    {
        var pkg = Path.Combine(Dir, "npm", "node_modules", npm, "package.json");
        if (!File.Exists(pkg)) return null;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(pkg));
            return doc.RootElement.TryGetProperty("version", out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>The commit checked out for skills repo <paramref name="name"/>, or null.</summary>
    public string? SkillSha(string name)
    {
        var dir = Path.Combine(Dir, "skills", name);
        if (!Directory.Exists(Path.Combine(dir, ".git"))) return null;
        var (code, sha) = Machine.Run("git", dir, "rev-parse", "HEAD");
        return code == 0 ? sha : null;
    }

    /// <summary>Whether tool <paramref name="bin"/> is linked into bin/ and runnable.</summary>
    public bool HasTool(string bin) =>
        OperatingSystem.IsWindows() ? File.Exists(Path.Combine(Bin, bin + ".cmd")) : Paths.IsExecutable(Path.Combine(Bin, bin));

    /// <summary>
    /// Points bin/<paramref name="name"/> at <paramref name="target"/>: a symbolic link, or a
    /// forwarding .cmd on Windows (npm's own shims there end in .cmd).
    /// </summary>
    public void Link(string name, string target)
    {
        Directory.CreateDirectory(Bin);
        if (OperatingSystem.IsWindows())
        {
            var shim = File.Exists(target + ".cmd") ? target + ".cmd" : target;
            File.WriteAllText(Path.Combine(Bin, name + ".cmd"), $"@\"{shim}\" %*\r\n");
            return;
        }
        var link = Path.Combine(Bin, name);
        if (File.Exists(link) || new FileInfo(link).LinkTarget is not null) File.Delete(link);
        File.CreateSymbolicLink(link, target);
    }

    /// <summary>This machine's platform, spelled as in the lockfile's binaries section.</summary>
    public static string Platform()
    {
        var os = OperatingSystem.IsLinux() ? "linux" : OperatingSystem.IsMacOS() ? "osx" : OperatingSystem.IsWindows() ? "win" : "unknown";
        var arch = RuntimeInformation.OSArchitecture switch
        {
            Architecture.X64 => "x64",
            Architecture.Arm64 => "arm64",
            _ => "unknown",
        };
        return $"{os}-{arch}";
    }

    /// <summary>The command that runs the bootstrap of the toolkit checkout at <paramref name="checkout"/> on this OS.</summary>
    public static string BootstrapCommand(string checkout) => OperatingSystem.IsWindows()
        ? $"powershell -ExecutionPolicy Bypass -File \"{Path.Combine(checkout, "tools", "factory", "bootstrap.ps1")}\""
        : $"sh {checkout}/tools/factory/bootstrap.sh";

    /// <summary>A file's sha256, in lowercase hex.</summary>
    public static string Sha256(string file)
    {
        using var s = File.OpenRead(file);
        return Convert.ToHexStringLower(SHA256.HashData(s));
    }

    /// <summary>Whether dotted version <paramref name="a"/> is at least <paramref name="b"/>, numerically.</summary>
    public static bool VersionAtLeast(string a, string b)
    {
        var x = a.Split('.');
        var y = b.Split('.');
        for (var i = 0; i < Math.Max(x.Length, y.Length); i++)
        {
            var p = i < x.Length ? Leading(x[i]) : 0;
            var q = i < y.Length ? Leading(y[i]) : 0;
            if (p != q) return p > q;
        }
        return true;
    }

    // The leading digits as a number, or 0 when there are none.
    static long Leading(string s)
    {
        var n = 0;
        while (n < s.Length && char.IsAsciiDigit(s[n])) n++;
        return n == 0 ? 0 : long.Parse(s[..n], System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Checks node, npm and git, reporting each; false when one is missing or too old.</summary>
    public static bool CheckPrereqs(string nodeMin, Output output)
    {
        var ok = true;
        if (Paths.Which("node") is { } node)
        {
            var (_, nv) = Machine.Run(node, Directory.GetCurrentDirectory(), "-p", "process.versions.node");
            if (VersionAtLeast(nv, nodeMin)) output.Ok($"node {nv}");
            else { output.Bad($"node {nv} is older than {nodeMin}"); ok = false; }
        }
        else { output.Bad($"node not found (need {nodeMin} or newer)"); ok = false; }
        if (Paths.Which("npm") is { } npm) output.Ok($"npm {Machine.Run(npm, Directory.GetCurrentDirectory(), "-v").Output}");
        else { output.Bad("npm not found"); ok = false; }
        if (Paths.Which("git") is not null) output.Ok("git found");
        else { output.Bad("git not found"); ok = false; }
        return ok;
    }
}
