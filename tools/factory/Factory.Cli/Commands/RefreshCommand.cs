using System.Text;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory refresh [--workspace DIR] [--check | --yes]`: brings a workspace's rendered files
/// (<see cref="Rendered"/>) up to the current templates. For each file that differs it shows a
/// diff, then asks. Local edits are merged three ways against the recorded last render; a file
/// with uncommitted changes is never touched, so anything replaced stays in git.
///
/// Before that it makes the board of each repo that has none, in a workspace older than those (<see cref="Boards"/>).
///
/// --check only lists (for CI); --yes applies what is safe (new files, files with no local
/// edits, clean merges) and leaves conflicts and files with no recorded render for the person.
/// It exits non-zero while a file stays behind.
/// </summary>
public static class RefreshCommand
{
    const string Usage = "refresh: usage: factory refresh [--workspace DIR] [--check | --yes]";

    enum Kind { Missing, Behind, Merged, Conflict, NoBase }

    public static int Run(string[] args, string cwd, Output output, TextReader input)
    {
        string? workspace = null;
        bool check = false, yes = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--workspace":
                    workspace = i + 1 < args.Length ? args[++i] : throw new FactoryException("refresh: --workspace needs a value");
                    break;
                case "--check": check = true; break;
                case "--yes": yes = true; break;
                default: throw new FactoryException(Usage);
            }
        }
        if (check && yes) throw new FactoryException("refresh: --check and --yes do not go together");

        var ws = Workspace.Resolve("refresh", workspace, cwd);
        var toolkit = Toolkit.Locate();
        var wants = Yaml.Load(Path.Combine(ws, Workspace.ConfigFile)).Scalar("toolkit");
        if (wants != toolkit.Version)
            throw new FactoryException($"refresh: {ws} uses toolkit {wants}, this factory is {toolkit.Version}; "
                + "bump toolkit: in its factory.yml and run factory doctor first, or run that release's factory");
        if (!Rendered.InGit(ws)) throw new FactoryException($"refresh: {ws} is not a git repository");

        output.Say($"Refreshing {ws} from toolkit {toolkit.Version} templates");
        var manifest = Rendered.ReadManifest(ws);
        var record = new List<(string Rel, string Text)>();
        var behind = 0;
        // First: a tracker doc has its board's prefix.
        var noBoard = Boards(toolkit, ws, check, output);
        foreach (var (rel, text) in Rendered.All(toolkit, ws, output))
        {
            var path = Path.Combine(ws, rel);
            var mine = File.Exists(path) ? File.ReadAllText(path) : null;
            var baseBlob = manifest.GetValueOrDefault(rel);
            var baseText = baseBlob is null ? null : Rendered.ReadBlob(ws, baseBlob);
            if (mine == text)
            {
                output.Ok($"{rel} is current");
                if (baseText != text) record.Add((rel, text));
                continue;
            }
            if (mine is not null && baseText == text)
            {
                // Rendered from this template already; what differs is the owner's.
                output.Ok($"{rel} is current, with local edits");
                continue;
            }
            behind++;
            if (mine is not null && Uncommitted(ws, rel))
            {
                output.Warn($"{rel} has uncommitted changes: commit them, then run factory refresh again");
                continue;
            }

            var (kind, proposed) = Propose(mine, baseText, text);
            output.Say("");
            output.Say($"{rel}: {Describe(kind)}");
            if (check) continue;
            output.Writer.Write(Diff(rel, mine ?? "", proposed));

            var safe = kind is Kind.Missing or Kind.Behind or Kind.Merged;
            bool apply;
            if (yes)
            {
                apply = safe;
                if (!safe) output.Warn($"{rel} left as it is: run factory refresh without --yes to decide");
            }
            else
            {
                output.Writer.Write(safe ? $"Apply to {rel}? [Y/n] " : $"Apply to {rel}? [y/N] ");
                var answer = input.ReadLine()?.Trim().ToLowerInvariant();
                output.Say("");
                apply = answer is "y" or "yes" || (answer == "" && safe);
            }
            if (!apply) continue;

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, proposed, new UTF8Encoding(false));
            record.Add((rel, text));
            behind--;
            output.Ok($"{rel} refreshed");
            if (kind == Kind.Conflict) output.Warn($"{rel} has conflict markers (<<<<<<< yours): resolve them by hand");
        }

        if (!check) Rendered.Record(ws, record);
        output.Say("");
        if (noBoard > 0) output.Say($"{noBoard} repo(s) without a board of their own{(check ? ": run factory refresh" : ", named above")}");
        if (behind == 0 && noBoard > 0) return 1;
        if (behind == 0)
        {
            output.Say(check ? "Every rendered file is current." : $"Done. Review and commit:  git -C {ws} add -A && git -C {ws} commit -m 'Refresh from toolkit {toolkit.Version}'");
            return 0;
        }
        output.Say(check
            ? $"{behind} file(s) behind the templates: run factory refresh"
            : $"{behind} file(s) still behind the templates. Commit what changed, then run factory refresh again for the rest.");
        return 1;
    }

    /// <summary>
    /// Makes the board of each repo at none or specs that has none, with its default short, and has its repo doc say where
    /// the board is. The workspace's own board, with what it holds of the repo, stays as it is. Returns how many still have none.
    /// </summary>
    static int Boards(Toolkit toolkit, string ws, bool check, Output output)
    {
        var templates = Path.Combine(toolkit.Dir, "templates");
        var left = 0;
        foreach (var r in Repos.Registered(ws).Where(r => r.Footprint != "full"))
        {
            // At none with no folder the store is missing too, which Rendered.All says.
            if (r.Footprint == "none" && !Directory.Exists(Path.Combine(ws, "targets", r.Id))) continue;
            // The checkout may be on another machine; a layout at specs wants one, and the board is not in it.
            var checkout = Repos.Checkout(ws, r);
            var layout = new FootprintLayout(templates, RegisteredRepo.OfDoc(templates, ws, r.Id, checkout ?? ws), r.Footprint);
            if (!Directory.Exists(Path.Combine(layout.BoardDir, "backlog")))
            {
                string shortId;
                try { shortId = Shorts.For("refresh", ws, r.Id, layout.Repo.Title, null, $"choose one: factory register {checkout ?? "<path>"} --prefix <short>"); }
                catch (FactoryException e)
                {
                    output.Warn($"{r.Id} has no board of its own: {e.Message["refresh: ".Length..]}");
                    left++;
                    continue;
                }
                if (check)
                {
                    output.Say($"{r.Id} has no board of its own; refresh makes targets/{r.Id}/backlog/ (task IDs {shortId}-1, -2, ...)");
                    left++;
                    continue;
                }
                RegisterCommand.MakeBoard("refresh", Machine.Tool(toolkit, "backlog") ?? throw new FactoryException("refresh: backlog is not installed; run: factory install"), layout, shortId, output);
            }
            if (check) continue;
            var doc = Path.Combine(ws, layout.RepoDocRel);
            var text = File.ReadAllText(doc);
            if (text.Replace(layout.SharedBoard, layout.OwnBoard, StringComparison.Ordinal) is var now && now != text)
            {
                File.WriteAllText(doc, now, new UTF8Encoding(false));
                output.Ok($"{layout.RepoDocRel} says where the board is");
            }
        }
        return left;
    }

    /// <summary>What refresh would write, and why: the template, or a three-way merge with the local edits.</summary>
    static (Kind, string) Propose(string? mine, string? baseText, string text)
    {
        if (mine is null) return (Kind.Missing, text);
        if (baseText is null) return (Kind.NoBase, text);
        if (mine == baseText) return (Kind.Behind, text);
        var (clean, merged) = Merge(mine, baseText, text);
        return (clean ? Kind.Merged : Kind.Conflict, merged);
    }

    static string Describe(Kind kind) => kind switch
    {
        Kind.Missing => "missing; refresh creates it",
        Kind.Behind => "behind the template, with no local edits",
        Kind.Merged => "behind the template; your edits merge cleanly and are kept",
        Kind.Conflict => "behind the template; your edits conflict with it (applying writes conflict markers)",
        _ => "differs from the template and has no recorded render, so edits cannot be told apart: "
            + "applying replaces it, and the lines marked - are lost unless you add them back",
    };

    /// <summary>Whether the file has changes git does not hold yet (modified, staged or untracked).</summary>
    static bool Uncommitted(string ws, string rel)
    {
        var (code, outText) = Machine.Run("git", ws, "status", "--porcelain", "--", rel);
        return code != 0 || outText.Length > 0;
    }

    /// <summary>`git merge-file` of yours, the last render and the template: clean or with conflict markers.</summary>
    static (bool Clean, string Text) Merge(string mine, string baseText, string text)
    {
        var dir = Directory.CreateTempSubdirectory("factory-refresh-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(dir, "yours"), mine, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(dir, "base"), baseText, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(dir, "template"), text, new UTF8Encoding(false));
            var (code, stdout, stderr) = Machine.RunSplit("git", dir, "merge-file", "-p",
                "-L", "yours", "-L", "last render", "-L", "template", "yours", "base", "template");
            if (code < 0 || code > 127) throw new FactoryException($"refresh: git merge-file failed: {stderr.Trim()}");
            return (code == 0, stdout);
        }
        finally { Directory.Delete(dir, true); }
    }

    /// <summary>A unified diff from the file as it is to what refresh would write.</summary>
    internal static string Diff(string rel, string before, string after)
    {
        var dir = Directory.CreateTempSubdirectory("factory-refresh-").FullName;
        try
        {
            var now = Path.Combine(dir, "now", rel);
            var then = Path.Combine(dir, "after", rel);
            foreach (var (p, t) in new[] { (now, before), (then, after) })
            {
                Directory.CreateDirectory(Path.GetDirectoryName(p)!);
                File.WriteAllText(p, t, new UTF8Encoding(false));
            }
            var (_, stdout, _) = Machine.RunSplit("git", dir, "diff", "--no-index", "--no-color", "--no-prefix", "--",
                "now/" + rel, "after/" + rel);
            return stdout;
        }
        finally { Directory.Delete(dir, true); }
    }
}
