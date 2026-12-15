namespace Factory.Cli.Commands;

/// <summary>
/// `factory install [--skip-optional]`: installs this release's pinned tools into the per-user
/// release folder: a copy of the toolkit with its binary, the npm packages, the skills repos,
/// and bin/ links. Nothing global. Runs again as a no-op.
/// </summary>
public static class InstallCommand
{
    public static int Run(string[] args, Output output)
    {
        var skipOptional = false;
        foreach (var a in args)
        {
            if (a == "--skip-optional") skipOptional = true;
            else throw new FactoryException($"install: unknown option {a}");
        }
        return Install(Toolkit.Locate(), skipOptional, output) ? 0 : 1;
    }

    /// <summary>Installs everything; false when a required tool failed (each failure is reported).</summary>
    public static bool Install(Toolkit toolkit, bool skipOptional, Output output)
    {
        var lk = toolkit.Lock();
        var rel = toolkit.Release;
        output.Say($"Installing toolkit {toolkit.Version} into {rel.Dir}");
        if (!Release.CheckPrereqs(lk.NodeMin, output)) throw new FactoryException("install: missing prerequisites");
        try
        {
            foreach (var d in new[] { "npm", "skills", "bin" }) Directory.CreateDirectory(Path.Combine(rel.Dir, d));
        }
        catch (IOException) { throw new FactoryException($"cannot create {rel.Dir}"); }

        if (Paths.Real(toolkit.Dir) != (Directory.Exists(rel.ToolkitCopy) ? Paths.Real(rel.ToolkitCopy) : rel.ToolkitCopy))
            CopyToolkit(toolkit, lk, rel, output);

        var npmPackage = Path.Combine(rel.Dir, "npm", "package.json");
        if (!File.Exists(npmPackage))
            File.WriteAllText(npmPackage, $"{{ \"private\": true, \"description\": \"factory {toolkit.Version} pinned tools\" }}\n");

        var ok = true;
        var npm = Paths.Which("npm") ?? "npm";
        foreach (var p in lk.Packages)
        {
            if (!p.Required && skipOptional) { output.Say($"  skip  {p.Name} (optional)"); continue; }
            if (rel.InstalledVersion(p.Npm) == p.Version) output.Ok($"{p.Name} {p.Version} already installed");
            else if (Machine.Run(npm, rel.Dir, "install", "--prefix", Path.Combine(rel.Dir, "npm"), "--no-fund", "--no-audit",
                         "--save-exact", "--loglevel=error", $"{p.Npm}@{p.Version}").Code == 0)
                output.Ok($"{p.Name} {p.Version}");
            else if (p.Required) { output.Bad($"{p.Name} {p.Version}: npm install failed"); ok = false; continue; }
            else { output.Warn($"{p.Name} {p.Version} (optional): npm install failed"); continue; }
            rel.Link(p.Bin, Path.Combine(rel.Dir, "npm", "node_modules", ".bin", p.Bin));
        }

        foreach (var s in lk.Skills)
        {
            if (rel.SkillSha(s.Name) == s.Sha) { output.Ok($"{s.Name} {s.Short} already checked out"); continue; }
            var tmp = Path.Combine(rel.Dir, "skills", $".{s.Name}.tmp");
            Delete(tmp);
            Directory.CreateDirectory(tmp);
            if (Machine.Run("git", tmp, "init", "-q").Code == 0 &&
                Machine.Run("git", tmp, "fetch", "-q", "--depth", "1", s.Git, s.Sha).Code == 0 &&
                Machine.Run("git", tmp, "-c", "advice.detachedHead=false", "checkout", "-q", "FETCH_HEAD").Code == 0 &&
                Machine.Run("git", tmp, "rev-parse", "HEAD").Output == s.Sha)
            {
                var dest = Path.Combine(rel.Dir, "skills", s.Name);
                Delete(dest);
                Directory.Move(tmp, dest);
                output.Ok($"{s.Name} {s.Short}");
            }
            else
            {
                Delete(tmp);
                if (s.Required) { output.Bad($"{s.Name}: cannot fetch {s.Sha} from {s.Git}"); ok = false; }
                else output.Warn($"{s.Name} (optional): cannot fetch {s.Sha} from {s.Git}");
            }
        }

        // bin/factory is the dispatcher where there is a shell, else the binary itself.
        if (OperatingSystem.IsWindows()) rel.Link("factory", rel.Binary);
        else rel.Link("factory", Path.Combine(rel.ToolkitCopy, "tools", "factory", "factory"));

        if (ok)
        {
            var factory = Path.Combine(rel.Bin, "factory");
            output.Say("");
            output.Say("Done. Put the tools on PATH in this shell with:");
            output.Say(OperatingSystem.IsWindows()
                ? $"  & '{factory}' env --shell pwsh | Invoke-Expression"
                : $"  eval \"$({factory} env)\"");
            output.Say("Then run: factory doctor");
        }
        return ok;
    }

    /// <summary>
    /// A self-contained copy of the toolkit's own files, so the release keeps working when the
    /// checkout moves to another version. A binary that is not the lockfile's is marked.
    /// </summary>
    static void CopyToolkit(Toolkit toolkit, Lockfile lk, Release rel, Output output)
    {
        var here = Path.Combine(toolkit.Dir, "tools", "factory");
        var srcBin = Environment.GetEnvironmentVariable("FACTORY_BIN") is { Length: > 0 } b ? b : Path.Combine(here, ".build", Release.BinaryName);
        if (!Paths.IsExecutable(srcBin))
            throw new FactoryException($"install: no factory binary; run: sh {here}/bootstrap.sh (or, with the .NET SDK: dotnet publish {here}/Factory.Cli)");
        var next = rel.ToolkitCopy + ".new";
        try
        {
            Delete(next);
            var tools = Path.Combine(next, "tools", "factory");
            Directory.CreateDirectory(Path.Combine(tools, ".build"));
            File.Copy(toolkit.LockPath, Path.Combine(next, Toolkit.LockFile));
            var dispatcher = Path.Combine(here, "factory");
            if (File.Exists(dispatcher)) File.Copy(dispatcher, Path.Combine(tools, "factory"));
            File.Copy(srcBin, Path.Combine(tools, ".build", Release.BinaryName));
            CopyDir(Path.Combine(toolkit.Dir, "docs"), Path.Combine(next, "docs"));
            CopyDir(Path.Combine(toolkit.Dir, "templates"), Path.Combine(next, "templates"));
            File.Copy(Path.Combine(toolkit.Dir, "GLOSSARY.md"), Path.Combine(next, "GLOSSARY.md"));
            Delete(rel.ToolkitCopy);
            Directory.Move(next, rel.ToolkitCopy);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new FactoryException("cannot copy toolkit files");
        }
        var platform = Release.Platform();
        if (Release.Sha256(srcBin) == lk.BinarySha(platform))
            output.Ok($"factory binary {platform}, sha256 matches the lockfile");
        else
        {
            File.WriteAllText(rel.LocalBuildMarker, "");
            output.Warn("factory binary is a local build (its sha256 is not the lockfile's)");
        }
    }

    static void CopyDir(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var f in Directory.EnumerateFiles(from)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)));
        foreach (var d in Directory.EnumerateDirectories(from)) CopyDir(d, Path.Combine(to, Path.GetFileName(d)));
    }

    /// <summary>Deletes a file or folder tree if there; read-only files (git objects) included.</summary>
    internal static void Delete(string path)
    {
        if (File.Exists(path) || new FileInfo(path).LinkTarget is not null) { File.Delete(path); return; }
        if (!Directory.Exists(path)) return;
        // Windows refuses to delete read-only files; Unix needs only the folder's permission.
        if (OperatingSystem.IsWindows())
            foreach (var f in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                File.SetAttributes(f, FileAttributes.Normal);
        Directory.Delete(path, recursive: true);
    }
}
