using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Factory.Cli.Okf;

namespace Factory.Cli;

/// <summary>
/// A registered repo's groma map (change groma-maps): set it up, keep its
/// scanners at the lockfile's versions, scan it. Register and `factory map`
/// share it. groma always runs in the repo; at footprint none the map lives in
/// the workspace (targets/&lt;id&gt;/groma), reached through the repo's excluded
/// .groma symlink, because groma accepts no folder outside the repo.
/// Everything goes through groma's commands, never its files (conventions §4).
/// </summary>
/// <param name="ownMap">The workspace's own map, in groma/ at its root (decision-16): repo is the workspace.</param>
public sealed class GromaMap(string groma, string repo, string dir, bool zeroFootprint, IReadOnlyList<LockScanner> pins, Output output, bool ownMap = false)
{
    /// <summary>The symlink in the repo that leads to a footprint-none map.</summary>
    public const string Link = ".groma";

    /// <summary>The map folder: targets/&lt;id&gt;/groma in the workspace at footprint none, groma/ in the repo otherwise.</summary>
    public static string DirFor(string ws, string id, string footprint, string repo) =>
        footprint == "none" ? Path.Combine(ws, "targets", id, "groma") : Path.Combine(repo, "groma");

    /// <summary>The agent instructions files groma init adds its block to.</summary>
    internal static readonly string[] InstructionFiles = ["AGENTS.md", "CLAUDE.md"];

    /// <summary>
    /// Runs groma in the repo and returns its exit code and combined output. With no `backlog` on PATH, groma
    /// installs the latest one globally for its Backlog.md work source, so every groma call goes through RunTool.
    /// </summary>
    (int Code, string Output) Run(params string[] args)
    {
        var (code, stdout, stderr) = Machine.RunTool(groma, repo, args);
        return (code, (stdout + stderr).Trim());
    }

    /// <summary>
    /// Has groma add its block to the instructions file of a repo whose groma/ holds a map already: groma init leaves
    /// such a map as it is. groma refuses a repo with two map folders, so a <see cref="Link"/> is set aside for the call.
    /// </summary>
    internal static void AddBlock(string groma, string repo)
    {
        WithoutLink(repo, () =>
        {
            var (code, stdout, stderr) = Machine.RunTool(groma, repo, "init", "--directory", "groma");
            if (code != 0) throw new FactoryException($"groma init failed\n{(stdout + stderr).Trim()}");
        });
    }

    static void WithoutLink(string repo, Action run)
    {
        var link = Path.Combine(repo, Link);
        var target = new FileInfo(link).LinkTarget;
        if (target is not null) File.Delete(link);
        try { run(); }
        finally
        {
            if (target is not null) File.CreateSymbolicLink(link, target);
        }
    }

    /// <summary>Adds the Backlog.md work source to the map in the repo's groma/, whose board is there now, unless the map lists one; a <see cref="Link"/> is set aside as in <see cref="AddBlock"/>.</summary>
    internal static void AddWorkSource(string groma, string repo, Output output) => WithoutLink(repo, () =>
    {
        if (TryListed(groma, repo) is { HasWorkSource: true }) return;
        var (code, stdout, stderr) = Machine.RunTool(groma, repo, "plugin", "add", "backlog");
        if (code == 0) output.Ok("map: work source backlog (the board's tasks show on the map)");
        else output.Warn($"map: {AddBacklog} failed, so the map shows no tasks; once the move is finished, run it again in {repo}\n{(stdout + stderr).Trim()}");
    });

    const string BlockStart = "<!-- groma:start -->", BlockEnd = "<!-- groma:end -->";

    /// <summary>Takes groma's block out of an instructions file, and the file too when it held nothing else; false when it has none.</summary>
    internal static bool RemoveBlock(string file)
    {
        if (!File.Exists(file)) return false; // a link to the other one, deleted just before
        // Latin-1 gives every byte back as it was, whatever the file's encoding.
        var before = Encoding.Latin1.GetString(File.ReadAllBytes(file));
        var after = WithoutBlock(before);
        if (after == before) return false;
        if (string.IsNullOrWhiteSpace(after)) File.Delete(file);
        else File.WriteAllBytes(file, Encoding.Latin1.GetBytes(after));
        return true;
    }

    /// <summary>The text without groma's block, its line end and the blank line groma puts above it.</summary>
    internal static string WithoutBlock(string text)
    {
        var start = text.IndexOf(BlockStart, StringComparison.Ordinal);
        var end = start < 0 ? -1 : text.IndexOf(BlockEnd, start, StringComparison.Ordinal);
        if (end < 0) return text;
        var (above, below) = (text[..start], text[(end + BlockEnd.Length)..]);
        foreach (var nl in new[] { "\r\n", "\n" })
        {
            if (!below.StartsWith(nl, StringComparison.Ordinal) && !above.EndsWith(nl + nl, StringComparison.Ordinal)) continue;
            if (below.StartsWith(nl, StringComparison.Ordinal)) below = below[nl.Length..];
            if (above.EndsWith(nl + nl, StringComparison.Ordinal)) above = above[..^nl.Length];
            break;
        }
        return above + below;
    }

    /// <summary>Whether <paramref name="dir"/> holds a map (groma init has run there).</summary>
    public static bool Exists(string dir) => File.Exists(Path.Combine(dir, "project.md"));

    static string DocOf(string ws, string id) => Path.Combine(ws, "knowledge", "repos", id + ".md");

    /// <summary>Whether the repo doc says `map: none`: registered with --no-map, so having no map is on purpose.</summary>
    public static bool LeftOut(string ws, string id) =>
        File.Exists(DocOf(ws, id)) && Frontmatter.Parse(File.ReadAllText(DocOf(ws, id))).Get("map") == "none";

    /// <summary>Takes `map: none` out of the repo doc, the rest kept as written; false when it is not there.</summary>
    public static bool DropLeftOut(string ws, string id)
    {
        if (!LeftOut(ws, id)) return false;
        // LeftOut read the key in the frontmatter, so the first such line is the key's, not the body's.
        var lines = File.ReadAllText(DocOf(ws, id)).Split('\n').ToList();
        lines.RemoveAt(lines.FindIndex(l => l.StartsWith("map:", StringComparison.Ordinal)));
        File.WriteAllText(DocOf(ws, id), string.Join('\n', lines), new UTF8Encoding(false));
        return true;
    }

    /// <summary>
    /// Sets up a new map: the .groma link at footprint none, groma init (undoing
    /// what it writes to AGENTS.md at none and in a workspace), the scanners groma
    /// recommends that the lockfile pins, the Backlog.md work source when
    /// <paramref name="boardInRepo"/>, and a first scan. False when a step failed
    /// (said in the output). <paramref name="recommended"/> is discover's answer when
    /// the caller has it already.
    /// </summary>
    /// <param name="boardInRepo">The board is in the map's repo (the workspace's own map, footprint full), where groma can read it.</param>
    public bool SetUp(string title, bool boardInRepo, IReadOnlyList<string>? recommended = null)
    {
        var where = zeroFootprint ? Link : "groma";
        if (zeroFootprint)
        {
            Directory.CreateDirectory(dir);
            var link = Path.Combine(repo, Link);
            if (!Path.Exists(link)) File.CreateSymbolicLink(link, dir);
            else if (new FileInfo(link).LinkTarget is not { } target || Path.GetFullPath(target, repo) != Path.GetFullPath(dir))
            {
                output.Warn($"map: {link} exists and does not lead to {dir}; remove it, then run factory map");
                return false;
            }
        }
        // groma init writes or appends a block to the repo's AGENTS.md or CLAUDE.md; at none the repo
        // must show no change, and a workspace's CLAUDE.md already says how agents use maps (decision-16).
        var undo = zeroFootprint || ownMap
            ? InstructionFiles.Select(f => Path.Combine(repo, f)).ToDictionary(f => f, f => File.Exists(f) ? File.ReadAllBytes(f) : null)
            : [];
        var (code, text) = Run("init", title, "--directory", where);
        foreach (var (file, before) in undo)
        {
            if (before is not null) File.WriteAllBytes(file, before);
            else if (File.Exists(file)) File.Delete(file);
        }
        if (code != 0)
        {
            output.Warn($"map: groma init failed\n{text}");
            return false;
        }
        output.Ok($"map: groma init ({Label})");
        HoldVersions();
        AddScanners(recommended);
        if (boardInRepo) AddWorkSource();
        return Refresh();
    }

    /// <summary>Sets the scanners to the lockfile's versions, scans, and sets back any the scan moved. False when the scan failed.</summary>
    public bool Refresh()
    {
        HoldVersions();
        Pin();
        if (!Scan()) return false;
        Pin(afterScan: true);
        return true;
    }

    /// <summary>
    /// Turns off groma's automatic scanner updates, which move a scanner off the
    /// lockfile's version after each scan (decision-15). No groma command sets
    /// it, so this writes the one key in config.json: the one listed write
    /// exception to conventions rule 4 (§5.2).
    /// </summary>
    void HoldVersions()
    {
        var path = Path.Combine(dir, "config.json");
        if (!File.Exists(path)) return;
        if (SetAutomaticUpdatesOff(File.ReadAllText(path)) is not { } text) return;
        File.WriteAllText(path, text, new UTF8Encoding(false));
        output.Ok("map: groma's automatic scanner updates turned off (automaticUpdates: false), so scanners stay at the lockfile's versions");
    }

    /// <summary>config.json with automaticUpdates false, the rest kept; null when it is false already or the file is not a JSON object.</summary>
    internal static string? SetAutomaticUpdatesOff(string json)
    {
        JsonNode? node;
        try { node = JsonNode.Parse(json); }
        catch (JsonException) { return null; }
        if (node is not JsonObject config) return null;
        if (config["automaticUpdates"] is JsonValue v && v.TryGetValue<bool>(out var on) && !on) return null;
        config["automaticUpdates"] = false;
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true })) config.WriteTo(writer);
        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    string Label => zeroFootprint ? $"{dir}, through the repo's excluded {Link}" : ownMap ? "groma/ in the workspace" : "groma/ in the repo";

    /// <summary>The npm packages `groma scanner discover` recommends for <paramref name="cwd"/>; null when it failed (said in the output).</summary>
    public static IReadOnlyList<string>? Discover(string groma, string cwd, Output output)
    {
        var (code, stdout, stderr) = Machine.RunTool(groma, cwd, "scanner", "discover", "--json");
        if (code == 0) return Recommended(stdout);
        output.Warn($"map: groma scanner discover failed\n{(stdout + stderr).Trim()}");
        return null;
    }

    /// <summary>Adds each scanner `groma scanner discover` recommends, at the lockfile's version; names the ones the lockfile does not pin.</summary>
    void AddScanners(IReadOnlyList<string>? recommended)
    {
        if ((recommended ?? Discover(groma, repo, output)) is not { } packages) return;
        var listed = Listed();
        var any = false;
        foreach (var package in packages)
        {
            any = true;
            if (pins.FirstOrDefault(p => p.Npm == package) is not { } pin)
            {
                output.Warn($"map: groma recommends {package}, which the lockfile does not pin: not added");
                continue;
            }
            if (listed.ContainsKey(pin.Id)) continue;
            var (c, t) = Run("plugin", "add", pin.Source);
            if (c == 0) output.Ok($"map: scanner {pin.Source}");
            else output.Warn($"map: groma plugin add {pin.Source} failed\n{t}");
        }
        if (!any) output.Warn("map: groma recommends no scanner for this repo, so the scan finds nothing");
    }

    /// <summary>
    /// Adds groma's bundled Backlog.md work source, so the map shows the board's tasks.
    /// Only at setup: a refresh leaves work sources alone, since a team may have removed it on purpose.
    /// </summary>
    void AddWorkSource()
    {
        var (c, t) = Run("plugin", "add", "backlog");
        if (c == 0) output.Ok("map: work source backlog (the board's tasks show on the map)");
        else output.Warn($"map: {AddBacklog} failed, so the map shows no tasks; run it again in {repo}\n{t}");
    }

    /// <summary>Takes the Backlog.md work source off the map groma finds in <paramref name="repo"/>, whose board has gone. A map without it is left alone.</summary>
    public static void DropWorkSource(Toolkit toolkit, string repo, Output output)
    {
        if (Machine.Tool(toolkit, "groma") is not { } groma)
        {
            output.Warn($"map: groma is not installed, so its Backlog.md work source stays; once it is (factory install), run in {repo}: groma plugin remove backlog");
            return;
        }
        if (TryListed(groma, repo) is not { HasWorkSource: true }) return;
        var (code, stdout, stderr) = Machine.RunTool(groma, repo, "plugin", "remove", "backlog");
        if (code == 0) output.Ok("map: work source backlog removed, as the repo has no board now");
        else output.Warn($"map: groma plugin remove backlog failed; run it again in {repo}\n{(stdout + stderr).Trim()}");
    }

    /// <summary>The command that adds the Backlog.md work source to the map groma finds in its folder.</summary>
    public const string AddBacklog = "groma plugin add backlog";

    /// <summary>The npm packages of discover's recommendations.</summary>
    internal static IReadOnlyList<string> Recommended(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("recommendations", out var recs) || recs.ValueKind != JsonValueKind.Array) return [];
            return recs.EnumerateArray()
                .Select(r => r.TryGetProperty("package", out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null)
                .OfType<string>().Where(p => p.Length > 0).Distinct().ToList();
        }
        catch (JsonException) { throw new FactoryException("map: groma scanner discover --json gave no JSON"); }
    }

    /// <summary>The scanners the map lists, id to source (<c>&lt;npm&gt;@&lt;version&gt;</c>), from `groma plugin list`.</summary>
    Dictionary<string, string> Listed() => TryListed(groma, repo)?.Scanners ?? [];

    /// <summary>What a map's config.json lists: its scanners, id to source, and whether it has a work source.</summary>
    public sealed record Plugins(Dictionary<string, string> Scanners, bool HasWorkSource);

    /// <summary>The plugins of the map groma finds in <paramref name="cwd"/> (its groma/ or .groma/); null when groma cannot read it.</summary>
    public static Plugins? TryListed(string groma, string cwd)
    {
        var (code, stdout, _) = Machine.RunTool(groma, cwd, "plugin", "list", "--max-count", "1000");
        return code == 0 ? ParseList(stdout) : null;
    }

    /// <summary>`groma plugin list` lines: kind, id, state, source, tab separated. Themes are left out.</summary>
    internal static Plugins ParseList(string text)
    {
        var scanners = new Dictionary<string, string>();
        var workSource = false;
        foreach (var line in text.Split('\n'))
        {
            var f = line.TrimEnd('\r').Split('\t');
            if (f.Length >= 4 && f[0] == "scanner") scanners[f[1]] = f[3];
            else if (f[0] == "workSource") workSource = true;
        }
        return new Plugins(scanners, workSource);
    }

    /// <summary>Sets each listed scanner the lockfile pins to the lockfile's version.</summary>
    void Pin(bool afterScan = false)
    {
        foreach (var (id, source) in Listed())
        {
            if (pins.FirstOrDefault(p => p.Id == id) is not { } pin || source == pin.Source) continue;
            var (c, t) = Run("plugin", "update", id, pin.Source);
            if (c != 0) output.Warn($"map: scanner {id} is at {source}, and groma plugin update {id} {pin.Source} failed\n{t}");
            else if (afterScan) output.Warn($"map: the scan moved scanner {id} to {source}; set back to {pin.Source}, the lockfile's version");
            else output.Ok($"map: scanner {id} set from {source} to {pin.Source}, the lockfile's version");
        }
    }

    /// <summary>Runs groma scan and passes on its counts, scanner errors and warnings. False when groma failed.</summary>
    bool Scan()
    {
        var (code, stdout, stderr) = Machine.RunTool(groma, repo, "scan");
        if (code != 0)
        {
            output.Warn($"map: groma scan failed\n{(stdout + stderr).Trim()}");
            return false;
        }
        var failed = new List<string>();
        foreach (var raw in (stdout + "\n" + stderr).Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.StartsWith("created ", StringComparison.Ordinal)) output.Ok($"map: scanned ({line})");
            else if (line.Contains(" · warning · ", StringComparison.Ordinal)) output.Warn($"map: {line}");
            else if (ScannerError(line) is { } id)
            {
                output.Warn($"map: {line}");
                if (!failed.Contains(id)) failed.Add(id);
            }
        }
        foreach (var id in failed)
            output.Warn($"map: scanner {id} failed, so it added nothing; to skip a file it cannot read, add it to that scanner's exclude list in {Path.Combine(dir, "config.json")}, then run factory map");
        return true;
    }

    /// <summary>The scanner id of a scan error line (<c>&lt;id&gt;: ...</c>), or null.</summary>
    internal static string? ScannerError(string line)
    {
        var colon = line.IndexOf(": ", StringComparison.Ordinal);
        if (colon <= 0) return null;
        var id = line[..colon];
        return id.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-') ? id : null;
    }
}
