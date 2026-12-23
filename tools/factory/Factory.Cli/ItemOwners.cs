namespace Factory.Cli;

/// <summary>
/// What an item of a workspace belongs to: <see cref="Repos"/>, else nothing (<see cref="Global"/>), unless
/// it is a task that says neither (<see cref="Unassigned"/>).
/// </summary>
public sealed record ItemOwner(IReadOnlyList<string> Repos, bool Unassigned = false)
{
    /// <summary>It belongs to the workspace but to none of its repos.</summary>
    public bool Global => Repos.Count == 0 && !Unassigned;
}

/// <summary>
/// The one rule for which registered repos a task, doc, decision, change or spec belongs to (spec item-ownership),
/// in a workspace that registers <paramref name="registered"/>. Names match in any case, and come back as registered.
/// Reads nothing: the caller has the item, and gives the repo whose own board or store holds it, or null for the workspace's.
/// </summary>
public sealed class ItemOwners(IEnumerable<string> registered)
{
    /// <summary>The label of a task that belongs to no repo on purpose; no repo can be registered under it.</summary>
    public const string GlobalLabel = "global";

    static readonly StringComparer Cmp = StringComparer.OrdinalIgnoreCase;
    static readonly ItemOwner NoRepo = new([]);

    readonly List<string> names = [.. registered];

    /// <summary>A task's labels say it, but on a repo's own board, where every task is that repo's.</summary>
    public ItemOwner OfTask(IReadOnlyList<string> labels, string? board = null)
    {
        if (board is not null) return new([board]);
        var repos = names.Where(n => labels.Contains(n, Cmp)).ToList();
        return new(repos, Unassigned: repos.Count == 0 && !labels.Contains(GlobalLabel, Cmp));
    }

    /// <summary>
    /// A knowledge doc, by its OKF ID (`research/paging`) and its `repos`. A repo doc is its own repo's. A name in
    /// `repos` that no repo has is kept as written, so a mistyped one does not make the doc look global.
    /// </summary>
    public ItemOwner OfDoc(string id, IReadOnlyList<string> repos) =>
        id.StartsWith("repos/", StringComparison.Ordinal) ? new([id["repos/".Length..]])
            : new(repos.Select(r => names.Find(n => Cmp.Equals(n, r)) ?? r).Distinct(Cmp).ToList());

    /// <summary>A decision's title starts with its repo's name and a colon, but on a repo's own board, where every decision is that repo's.</summary>
    public ItemOwner OfDecision(string title, string? board = null) =>
        (board ?? names.Find(n => title.StartsWith(n + ":", StringComparison.OrdinalIgnoreCase))) is { } repo ? new([repo]) : NoRepo;

    /// <summary>A change or spec is of the repo whose store or checkout holds it; null for the workspace's own openspec/.</summary>
    public static ItemOwner OfStore(string? repo) => repo is null ? NoRepo : new([repo]);
}
