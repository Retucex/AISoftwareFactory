using Factory.Cli.Footprints;

namespace Factory.Cli.Commands;

/// <summary>
/// `factory footprint [--workspace DIR] [--no-map] [--yes] &lt;repo&gt; &lt;none|specs|full&gt;`: move a registered
/// repo's factory files to where another footprint keeps them (conventions §2.3, change move-footprint).
/// The product repo gets a new branch with the edits uncommitted, and so does the workspace's working tree;
/// nothing is committed, pushed or rewritten. Every check that can refuse (<see cref="MoveChecks"/>,
/// <see cref="ProductRepo.Latest"/>, <see cref="SkillsConfig"/>) comes before the first write.
///
/// Built so far: specs to none (<see cref="MoveOut"/>), and none to specs, which a second run finishes
/// after the merge (<see cref="MoveIn"/>). Giving the present footprint drops a move that waits for it.
/// </summary>
public static class FootprintCommand
{
    const string Usage = "footprint: usage: factory footprint [--workspace DIR] [--no-map] [--yes] <repo> <none|specs|full>";

    public static int Run(string[] args, string cwd, Output output, TextReader input)
    {
        string? workspace = null;
        var noMap = false;
        var yes = false;
        var names = new List<string>();
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--workspace": workspace = i + 1 < args.Length ? args[++i] : throw new FactoryException("footprint: --workspace needs a value"); break;
                case "--no-map": noMap = true; break;
                case "--yes": yes = true; break;
                case var a when a.StartsWith('-'): throw new FactoryException($"footprint: unknown option {a}");
                default: names.Add(args[i]); break;
            }
        }
        if (names is not [var id, var to]) throw new FactoryException(Usage);
        if (to is not ("none" or "specs" or "full")) throw new FactoryException($"footprint: a footprint is none, specs or full, not {to}");
        if (noMap && to != "none") throw new FactoryException("footprint: --no-map goes with a move to none only");

        var ws = Locate(workspace, cwd, output);
        var repos = Repos.Registered(ws);
        var doc = repos.FirstOrDefault(r => r.Id == id) ?? throw new FactoryException($"footprint: no repo {id} is registered in {ws}; "
            + (repos.Count == 0 ? "it has none" : $"registered: {string.Join(", ", repos.Select(r => r.Id))}"));
        var prepared = PreparedMove.Load(ws, id);
        if (yes && prepared?.To != to) throw new FactoryException("footprint: --yes goes with the run that finishes a prepared move into the repo, and there is none. Nothing changed");
        if (doc.Footprint == to)
        {
            if (prepared is not null) return MoveIn.Drop(ws, doc, prepared, output);
            output.Say($"{id} is at footprint {to} already, so there is nothing to move.");
            return 0;
        }
        if (prepared is not null && prepared.To != to)
            throw new FactoryException($"footprint: a move of {id} to {prepared.To} is prepared; finish it, or give it up with factory footprint {id} {doc.Footprint}, first. Nothing changed");
        if ((doc.Footprint, to) == ("none", "specs"))
        {
            var into = MoveChecks.Check(ws, doc, to, noMap);
            return prepared is null ? MoveIn.Prepare(into, output, input) : MoveIn.Finish(into, prepared, yes, output, input);
        }
        if ((doc.Footprint, to) != ("specs", "none"))
            throw new FactoryException($"footprint: moving a repo from {doc.Footprint} to {to} is planned but not built yet; so far only specs to none and none to specs are. Nothing changed");

        var move = MoveChecks.Check(ws, doc, to, noMap);
        var latest = move.Product.Latest();
        MoveOut.CheckFiles(move, latest);
        // Last, as it may ask the person.
        if (!SkillsConfig.MayDrop(move, latest, output, input)) throw new FactoryException("footprint: stopped; nothing changed");
        return MoveOut.Run(move, latest, output);
    }

    /// <summary>--workspace or a factory.yml here or above; else the workspace that registers the repo here; outside any repo, the one the folder resolves to.</summary>
    static string Locate(string? given, string cwd, Output output)
    {
        if (string.IsNullOrEmpty(given) && Toolkit.FindUp(cwd, Workspace.ConfigFile) is null
            && Repos.Here(cwd) is { } here && Repos.Find(here) is { } reg) return Workspace.Resolve("footprint", reg.Workspace, cwd);
        var found = Workspace.Locate("footprint", given, cwd);
        if (found.Message is { } message) output.Say(message);
        return found.Root;
    }
}
