namespace Factory.Cli;

/// <summary>
/// A repo's short: the task prefix of its own board, so that an ID names its repo (decision-24). At most five letters,
/// different from every other board of the workspace. A board that exists keeps the prefix it has.
/// </summary>
public static class Shorts
{
    const int Longest = 5;

    /// <summary>`task` is the workspace's own board, for work of no repo or of several; Backlog.md reserves the others.</summary>
    static readonly string[] Reserved = ["task", "draft", "doc", "decision"];

    /// <summary>
    /// The short of a repo that was given none: the initials of a name with several words, else its first letters.
    /// A word starts after a character that is no letter, or at a capital after a small letter. Empty when the name has no letter.
    /// </summary>
    public static string Default(string name)
    {
        var initials = "";
        var letters = "";
        var before = ' ';
        foreach (var c in name)
        {
            if (char.IsAsciiLetter(c))
            {
                if (!char.IsAsciiLetter(before) || (char.IsAsciiLetterUpper(c) && char.IsAsciiLetterLower(before))) initials += c;
                letters += c;
            }
            before = c;
        }
        var all = initials.Length > 1 ? initials : letters;
        return all[..Math.Min(all.Length, Longest)].ToUpperInvariant();
    }

    /// <summary>
    /// The short for repo <paramref name="id"/>: <paramref name="given"/>, or the default for <paramref name="name"/>.
    /// Throws, naming --prefix, or <paramref name="how"/> where the command has no such option, when it is not allowed or
    /// another board of <paramref name="ws"/> has it.
    /// </summary>
    public static string For(string command, string ws, string id, string name, string? given, string? how = null)
    {
        var s = (given ?? Default(name)).ToUpperInvariant();
        var problem = s.Length == 0 && given is null ? $"{name} has no letters to make a short from"
            : s.Length > Longest ? $"{s} has {s.Length} characters, and a short has at most {Longest} letters"
            : s.Length == 0 || !s.All(char.IsAsciiLetter) ? $"'{s}' cannot be a short"
            : Reserved.Contains(s.ToLowerInvariant()) ? $"{s} is reserved, so it cannot be a repo's short"
            : OwnerOf(ws, id, s) is { } owner ? $"{owner} has the short {s}" : null;
        return problem is null ? s : throw new FactoryException(how is not null ? $"{command}: {problem}; {how}, 1 to {Longest} letters" : $"{command}: {problem}; give {id} {(given is null ? "one" : "another")} with --prefix, 1 to {Longest} letters");
    }

    /// <summary>Whose board of <paramref name="ws"/> has the prefix, other than that of <paramref name="id"/>; a checkout this machine lacks is not read.</summary>
    public static string? OwnerOf(string ws, string id, string prefix)
    {
        bool Has(string? dir) => dir is not null && Exists(dir) && Of(dir).Equals(prefix, StringComparison.OrdinalIgnoreCase);
        if (Has(ws)) return "the workspace's board";
        return Repos.Registered(ws).Where(r => r.Id != id)
            .FirstOrDefault(r => Has(r.Footprint == "full" ? Repos.Checkout(ws, r) : Repos.TargetBoard(ws, r)))?.Id;
    }

    /// <summary>Whether <paramref name="dir"/> holds a board.</summary>
    public static bool Exists(string dir) => File.Exists(Config(dir));

    /// <summary>The task prefix of the board in <paramref name="dir"/>, as its config has it; Backlog.md's default is task.</summary>
    public static string Of(string dir)
    {
        var prefix = Exists(dir) ? FlatYaml.GetScalar(File.ReadAllText(Config(dir)), "task_prefix") : null;
        return string.IsNullOrWhiteSpace(prefix) ? "task" : prefix.Trim();
    }

    static string Config(string dir) => Path.Combine(dir, "backlog", "config.yml");
}
