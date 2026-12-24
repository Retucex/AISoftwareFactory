namespace Factory.Cli;

/// <summary>What the factory knows of a registered repo, whatever its footprint.</summary>
/// <param name="Checkout">Its working tree on this machine; needed at specs and full, whose files are in it.</param>
/// <param name="Team">The team's tracker; null means its tasks live in Backlog.md.</param>
public sealed record RegisteredRepo(string Id, string Title, string Workspace, string? Checkout, TeamTracker? Team)
{
    /// <summary>The origin remote; empty when it has none.</summary>
    public string Url { get; init; } = "";

    /// <summary>The repo doc's description; null gives the default, which names the footprint.</summary>
    public string? Description { get; init; }

    /// <summary>Whether it has no map on purpose (`map: none`).</summary>
    public bool NoMap { get; init; }

    /// <summary>The repo as its repo doc in <paramref name="ws"/> has it.</summary>
    public static RegisteredRepo OfDoc(string templates, string ws, string id, string? checkout)
    {
        var doc = Path.Combine(ws, "knowledge", "repos", id + ".md");
        var text = File.ReadAllText(doc);
        return new(id, FlatYaml.GetScalar(text, "title") ?? id, ws, checkout, TeamTracker.OfRepoDoc(templates, doc))
        {
            Url = FlatYaml.GetScalar(text, "resource") ?? "",
            Description = FlatYaml.GetScalar(text, "description"),
            NoMap = FlatYaml.GetScalar(text, "map") == "none",
        };
    }
}

/// <summary>A file the factory writes for a repo: in the product repo or in the workspace (<paramref name="Root"/>).</summary>
/// <param name="Rel">Its path in that root, with forward slashes.</param>
public sealed record FootprintFile(string Root, bool InRepo, string Rel, string Text)
{
    public string FullPath => Path.Combine(Root, Rel);
}

/// <summary>
/// What a footprint holds for a repo, and where (conventions §2.3): the one
/// description that register, refresh and footprint follow. It writes nothing and does not look at what is there,
/// so the layouts of two footprints of one repo can be compared.
/// The specs, map and board are made by their tools, so only their folders are given.
/// </summary>
public sealed class FootprintLayout
{
    readonly string templates;
    readonly bool none;

    public RegisteredRepo Repo { get; }
    public string Footprint { get; }

    public FootprintLayout(string templates, RegisteredRepo repo, string footprint)
    {
        if (footprint is not ("none" or "specs" or "full")) throw new FactoryException($"no footprint {footprint}; there are none, specs and full");
        none = footprint == "none";
        if (!none && repo.Checkout is null) throw new FactoryException($"{repo.Id} has no checkout on this machine, which footprint {footprint} needs");
        if (footprint == "full" && repo.Team is not null)
            throw new FactoryException($"at footprint full the repo's own backlog/ owns status; for {repo.Team.Tool}, use none or specs");
        this.templates = templates;
        Repo = repo;
        Footprint = footprint;
    }

    /// <summary><paramref name="layout"/>'s footprint and templates, for <paramref name="repo"/>.</summary>
    public FootprintLayout(FootprintLayout layout, RegisteredRepo repo) : this(layout.templates, repo, layout.Footprint) { }

    /// <summary>The path, relative to factory.yml, of the OpenSpec store the workspace lists; null when the specs are in the repo.</summary>
    public string? Store => none ? $"targets/{Repo.Id}" : null;

    /// <summary>The folder that holds openspec/ and the glossary.</summary>
    public string SpecsDir => none ? Path.Combine(Repo.Workspace, "targets", Repo.Id) : Repo.Checkout!;

    /// <summary>The folder that holds the repo's own backlog/ (decision-24).</summary>
    public string BoardDir => Footprint == "full" ? Repo.Checkout! : Path.Combine(Repo.Workspace, "targets", Repo.Id);

    /// <summary>The map's folder.</summary>
    public string MapDir => GromaMap.DirFor(Repo.Workspace, Repo.Id, Footprint, Repo.Checkout ?? "");

    /// <summary>The repo doc, relative to the workspace, which holds it at every footprint.</summary>
    public string RepoDocRel => $"knowledge/repos/{Repo.Id}.md";

    /// <summary>The repo doc's description: the one given, or the default.</summary>
    public string Description => Repo.Description ?? DefaultDescription;

    /// <summary>What the description is when nobody gave one. It names the footprint, so it follows a move.</summary>
    public string DefaultDescription => $"{Repo.Title}: product repo, footprint {Footprint}.";

    /// <summary>
    /// Every file the factory writes, as it writes it new. At full, ask when backlog/ is there
    /// (see <see cref="AgentDocs"/>).
    /// </summary>
    public List<FootprintFile> Files() => [Glossary(), .. AgentDocs(), RepoDoc()];

    /// <summary>The empty glossary: the owner's once written.</summary>
    public FootprintFile Glossary() => BesideSpecs("GLOSSARY.md", Rendered.Fill(templates, "repo-glossary.md", Fill));

    /// <summary>
    /// The skills' config. At specs without a team tracker it has no tracker doc. The tracker doc has the
    /// task prefix read from <see cref="BoardDir"/>, Backlog.md's default when there is no board yet.
    /// </summary>
    public List<FootprintFile> AgentDocs()
    {
        var files = new List<FootprintFile>();
        if (Tracker() is { } tracker) files.Add(Agent("issue-tracker.md", tracker));
        foreach (var (file, template) in new[] { ("triage-labels.md", "triage-labels.md"), ("domain.md", $"domain-{Footprint}.md"), ("standards.md", "standards.md") })
            files.Add(Agent(file, Rendered.Fill(templates, Path.Combine("agents", template), Fill)));
        return files;
    }

    /// <summary>The repo doc. Its owner edits it, so a present one is changed by its keys and <see cref="Whereabouts"/>, not replaced.</summary>
    public FootprintFile RepoDoc()
    {
        var lines = Rendered.Fill(templates, "repo.md", new Dictionary<string, string>()).Split('\n').ToList();
        var end = lines.IndexOf("---", 1);
        for (var i = 1; i < end; i++)
        {
            lines[i] = lines[i] switch
            {
                "title:" => $"title: {Repo.Title}",
                "description:" => $"description: {Description}",
                "resource:" => Repo.Url.Length > 0 ? $"resource: {Repo.Url}" : "resource:",
                "footprint: none" => $"footprint: {Footprint}",
                "store:" => none ? $"store: {Repo.Id}" : "",
                "map:" => Repo.NoMap ? "map: none" : "",
                "tracker:" => Repo.Team is null ? "" : $"tracker: {Repo.Team.Tool}",
                "tracker_project:" => Repo.Team is null ? "" : $"tracker_project: {Repo.Team.Project}",
                var l => l,
            };
        }
        var text = string.Join('\n', lines.Where((l, i) => !(i < end && l.Length == 0)));
        return new(Repo.Workspace, false, RepoDocRel, text.Replace("## How to get context\n", $"## How to get context\n\n{Whereabouts}\n"));
    }

    /// <summary>The repo doc's sentence that says where the repo's specs, glossary, tasks and skills' config are.</summary>
    public string Whereabouts
    {
        get
        {
            var tasks = Repo.Team is null
                ? $"tasks {OwnBoard}"
                : $"the team's issue tracker (`{Repo.Team.Tool}`, `{Repo.Team.Project}`) owns the status of its work, and the working copies {OwnBoard}";
            return Footprint switch
            {
                "none" => $"Specs (OpenSpec store `{Repo.Id}`), glossary and the skills' config are in this workspace's `targets/{Repo.Id}/`; {tasks}.",
                "specs" => $"Specs, glossary and the skills' config (`docs/agents/`) are in the repo; {tasks}.",
                _ => "Specs, glossary, tasks and the skills' config (`docs/agents/`) are in the repo.",
            };
        }
    }

    /// <summary>Where <see cref="Whereabouts"/> says the tasks are, in the words after "tasks".</summary>
    public string OwnBoard => $"are on the repo's own board, in this workspace's `targets/{Repo.Id}/backlog/`";

    /// <summary>What a repo doc has there from before each repo had a board of its own (decision-24).</summary>
    public string SharedBoard => $"are in this workspace's `backlog/`, labelled `{Repo.Id}`";

    Dictionary<string, string> Fill => new() { ["repo"] = Repo.Id, ["title"] = Repo.Title, ["workspace"] = Repo.Workspace };

    /// <summary>The tracker doc's text, or null when the footprint has none.</summary>
    string? Tracker() => (Repo.Team, Footprint) switch
    {
        ({ } team, _) => Rendered.Tracker(templates, Repo.Id, team, BoardDir, inRepo: !none),
        (null, "none") => Rendered.Tracker(templates, Repo.Id, BoardDir, inRepo: false),
        (null, "full") => Rendered.Tracker(templates, Repo.Id, BoardDir, inRepo: true),
        _ => null,
    };

    FootprintFile Agent(string file, string text) => BesideSpecs((none ? "agents/" : "docs/agents/") + file, text);

    FootprintFile BesideSpecs(string rel, string text) => none
        ? new(Repo.Workspace, false, $"{Store}/{rel}", text)
        : new(Repo.Checkout!, true, rel, text);
}
