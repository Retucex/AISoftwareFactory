using System.Text;

namespace Factory.Cli.Usage;

/// <summary>A doc a command printed, the name the command gave it, and whether it printed all of it.</summary>
public sealed record DocRead(string Path, string Named, bool Whole);

/// <summary>
/// Finds the markdown files a POSIX shell command prints: <c>cat</c> (whole, or a
/// section when piped into a filter), and <c>head</c>, <c>tail</c>, <c>sed -n</c>,
/// <c>awk</c> and <c>grep</c> on named files (a section). Only names written out
/// count: a glob, a variable or a searched folder does not say which docs were read.
/// </summary>
public static class ShellDocReads
{
    static readonly HashSet<string> Filters = ["head", "tail", "sed", "awk", "grep", "egrep", "fgrep", "rg"];
    static readonly HashSet<string> Keywords = ["do", "then", "else", "if", "elif", "while", "until", "{", "!", "time", "command"];

    /// <param name="cwd">The folder the command starts in; paths are resolved against it and any <c>cd</c> before them.</param>
    public static List<DocRead> Find(string command, string cwd)
    {
        var reads = new List<DocRead>();
        var (dir, last) = (cwd, cwd);
        var outer = new Stack<(string, string)>(); // a subshell's cd ends with it
        var stages = Stages(command);
        for (var i = 0; i < stages.Count; i++)
        {
            var words = stages[i].Words.SkipWhile(w => Keywords.Contains(w) || IsAssignment(w)).ToList();
            if (words.Count == 0) continue;
            var args = words.Skip(1).ToList();
            if (words[0] == "(") { outer.Push((dir, last)); continue; }
            if (words[0] == ")") { if (outer.Count > 0) (dir, last) = outer.Pop(); continue; }
            if (words[0] == "cd")
            {
                if (args is ["-"]) (dir, last) = (last, dir);
                else if (args.Count == 1 && Resolve(args[0], dir) is { } to) (dir, last) = (to, dir);
                continue;
            }
            var files = Files(words[0], args);
            if (files.Count == 0) continue;
            var whole = words[0] == "cat";
            for (var j = i; whole && stages[j].Piped && j + 1 < stages.Count; j++)
                if (stages[j + 1].Words.Count > 0 && Filters.Contains(stages[j + 1].Words[0])) whole = false;
            foreach (var f in files)
                if (f.EndsWith(".md", StringComparison.OrdinalIgnoreCase) && Resolve(f, dir) is { } path) reads.Add(new DocRead(path, f, whole));
        }
        return reads;
    }

    /// <summary>The arguments that are files, for a command that prints files; none for any other.</summary>
    static List<string> Files(string command, List<string> args)
    {
        var plain = args.Where(a => !a.StartsWith('-')).ToList();
        switch (command)
        {
            case "cat" or "head" or "tail":
                return plain;
            case "sed":
                // Without -n, sed prints an edited copy or edits in place: neither is reading a section.
                if (!args.Any(a => a is "--quiet" or "--silent" || IsFlag(a, 'n')) || args.Any(a => IsFlag(a, 'i') || a.StartsWith("--in-place", StringComparison.Ordinal))) return [];
                break;
            case "awk" or "grep" or "egrep" or "fgrep" or "rg":
                break;
            default:
                return [];
        }
        // The first argument is the script or pattern, unless an option gave it (then its value is no .md file either).
        return args.Any(a => a is "-e" or "-f" || a.StartsWith("--regexp", StringComparison.Ordinal)) ? plain : plain.Skip(1).ToList();
    }

    static bool IsFlag(string arg, char flag) => arg.Length > 1 && arg[0] == '-' && arg[1] != '-' && arg.Contains(flag);

    static bool IsAssignment(string word)
    {
        var eq = word.IndexOf('=');
        return eq > 0 && word[..eq].All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
    }

    static string? Resolve(string path, string dir)
    {
        if (path.AsSpan().IndexOfAny("$*?`{") >= 0) return null;
        if (path == "~" || path.StartsWith("~/", StringComparison.Ordinal))
            path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) + path[1..];
        return Path.GetFullPath(path, dir);
    }

    sealed record Stage(List<string> Words, bool Piped);

    /// <summary>Splits a command into simple commands, without redirections, comments and heredoc bodies.</summary>
    static List<Stage> Stages(string s)
    {
        var stages = new List<Stage>();
        var words = new List<string>();
        var word = new StringBuilder();
        var inWord = false;
        var dropNext = false;                  // the next word is a redirection's target
        var heredocNext = false;               // ...or a heredoc's delimiter
        var heredocs = new Queue<string>();

        void EndWord()
        {
            if (!inWord) return;
            if (heredocNext) heredocs.Enqueue(word.ToString());
            else if (!dropNext) words.Add(word.ToString());
            (inWord, dropNext, heredocNext) = (false, false, false);
            word.Clear();
        }
        void EndStage(bool piped)
        {
            EndWord();
            dropNext = heredocNext = false;
            if (words.Count > 0) stages.Add(new Stage(words, piped));
            words = [];
        }

        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            switch (c)
            {
                case '\\' when i + 1 < s.Length:
                    i++;
                    if (s[i] != '\n') { word.Append(s[i]); inWord = true; }
                    break;
                case '\'':
                {
                    var end = s.IndexOf('\'', i + 1);
                    if (end < 0) end = s.Length;
                    word.Append(s, i + 1, end - i - 1);
                    inWord = true;
                    i = end;
                    break;
                }
                case '"':
                    inWord = true;
                    for (i++; i < s.Length && s[i] != '"'; i++)
                    {
                        if (s[i] == '\\' && i + 1 < s.Length) i++;
                        // A substitution's own quotes do not end the string.
                        if (s[i] == '$' && i + 1 < s.Length && s[i + 1] == '(') { var end = Substitution(s, i); word.Append(s, i, end - i); i = end - 1; continue; }
                        word.Append(s[i]);
                    }
                    break;
                case '$' when i + 1 < s.Length && s[i + 1] == '(':
                {
                    var end = Substitution(s, i);
                    word.Append(s, i, end - i);
                    inWord = true;
                    i = end - 1;
                    break;
                }
                case '#' when !inWord:
                    while (i + 1 < s.Length && s[i + 1] != '\n') i++;
                    break;
                case '<' or '>':
                    if (inWord && word.ToString().All(char.IsAsciiDigit)) { word.Clear(); inWord = false; } // 2>file
                    else EndWord();
                    if (c == '<' && i + 1 < s.Length && s[i + 1] == '<')
                    {
                        i++;
                        if (i + 1 < s.Length && s[i + 1] == '<') { i++; dropNext = true; break; }
                        if (i + 1 < s.Length && s[i + 1] == '-') i++;
                        heredocNext = true;
                        break;
                    }
                    while (i + 1 < s.Length && s[i + 1] is '>' or '&' or '|') i++;
                    dropNext = true;
                    break;
                case '|':
                    if (i + 1 < s.Length && s[i + 1] == '|') { i++; EndStage(false); break; }
                    EndStage(true);
                    break;
                case '(' or ')':
                    EndStage(false);
                    stages.Add(new Stage([c.ToString()], false));
                    break;
                case ';' or '&':
                    EndStage(false);
                    break;
                case '\n':
                    EndWord();
                    if (words.Count > 0) EndStage(false); // a newline after a pipe goes on with the pipeline
                    while (heredocs.Count > 0) i = AfterHeredoc(s, i, heredocs.Dequeue());
                    break;
                case ' ' or '\t' or '\r':
                    EndWord();
                    break;
                default:
                    word.Append(c);
                    inWord = true;
                    break;
            }
        }
        EndStage(false);
        return stages;
    }

    /// <summary>The index after the <c>$(…)</c> that starts at <paramref name="i"/>.</summary>
    static int Substitution(string s, int i)
    {
        var depth = 0;
        for (i++; i < s.Length; i++)
        {
            if (s[i] == '(') depth++;
            else if (s[i] == ')' && --depth == 0) return i + 1;
        }
        return s.Length;
    }

    /// <summary>The index of the newline that ends a heredoc whose body starts after the newline at <paramref name="i"/>.</summary>
    static int AfterHeredoc(string s, int i, string delimiter)
    {
        while (i < s.Length)
        {
            var start = i + 1;
            if (start >= s.Length) return s.Length;
            var end = s.IndexOf('\n', start);
            if (end < 0) end = s.Length;
            if (s[start..end].TrimEnd('\r').TrimStart('\t') == delimiter) return end;
            i = end;
        }
        return s.Length;
    }
}
