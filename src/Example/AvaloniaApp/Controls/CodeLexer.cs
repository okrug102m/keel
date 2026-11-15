namespace AvaloniaApp.Controls;

/// <summary>
/// Splits a snippet into tokens of a handful of kinds: enough for the two languages the demo shows, without a
/// parser and without another package.
/// </summary>
/// <remarks>
/// The highlighter is deliberately small and predictable: it walks each line once, keeps the one piece of state
/// that outlives a line — an open block comment — and never guesses beyond what the text says. A real editor
/// parses instead; a sample only needs the colours of a keyword, a string, a comment and a tag.
/// </remarks>
public static class CodeLexer
{
    private static readonly HashSet<string> Keywords = new(StringComparer.Ordinal)
    {
        "abstract", "and", "as", "async", "await", "base", "bool", "break", "byte", "case", "catch", "char",
        "checked", "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
        "enum", "event", "explicit", "extern", "false", "file", "finally", "fixed", "float", "for", "foreach",
        "get", "global", "goto", "if", "implicit", "in", "init", "int", "interface", "internal", "is", "lock",
        "long", "nameof", "namespace", "new", "not", "null", "object", "operator", "or", "out", "override",
        "params", "partial", "private", "protected", "public", "readonly", "record", "ref", "required",
        "return", "scoped", "sealed", "set", "short", "sizeof", "stackalloc", "static", "string", "struct",
        "switch", "this", "throw", "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort",
        "using", "var", "virtual", "void", "volatile", "when", "where", "while", "with", "yield",
    };

    /// <summary>Splits a snippet into lines of tokens.</summary>
    /// <param name="source">Text of the snippet; an empty one gives a single empty line.</param>
    /// <param name="syntax">Language of the snippet.</param>
    /// <returns>One array of tokens per line, spacing included.</returns>
    public static IReadOnlyList<CodeToken[]> Tokenize(string? source, CodeSyntax syntax)
    {
        var lines = Split(source);

        return syntax == CodeSyntax.Xaml ? TokenizeXaml(lines) : TokenizeCSharp(lines);
    }

    private static List<CodeToken[]> TokenizeCSharp(string[] lines)
    {
        var result = new List<CodeToken[]>(lines.Length);
        var inComment = false;

        foreach (var line in lines)
        {
            var tokens = new List<CodeToken>();
            var index = 0;

            while (index < line.Length)
            {
                if (inComment)
                {
                    index = ReadCommentRest(line, index, tokens, ref inComment);
                    continue;
                }

                if (Starts(line, index, "//"))
                {
                    tokens.Add(new(line[index..], CodeTokenKind.Comment));
                    break;
                }

                if (Starts(line, index, "/*"))
                {
                    inComment = true;
                    continue;
                }

                var current = line[index];

                if (current == '@' && index + 1 < line.Length && line[index + 1] == '"')
                {
                    index = ReadVerbatim(line, index, tokens);
                    continue;
                }

                if (current is '"' or '\'')
                {
                    index = ReadQuoted(line, index, tokens);
                    continue;
                }

                if (current == '[')
                {
                    index = ReadAttribute(line, index, tokens);
                    continue;
                }

                if (char.IsDigit(current))
                {
                    index = ReadNumber(line, index, tokens);
                    continue;
                }

                if (char.IsLetter(current) || current is '_' or '@')
                {
                    index = ReadWord(line, index, tokens, CodeTokenKind.Type);
                    continue;
                }

                if (char.IsWhiteSpace(current))
                {
                    index = ReadSpace(line, index, tokens);
                    continue;
                }

                tokens.Add(new(current.ToString(), CodeTokenKind.Text));
                index++;
            }

            result.Add([.. tokens]);
        }

        return result;
    }

    private static List<CodeToken[]> TokenizeXaml(string[] lines)
    {
        var result = new List<CodeToken[]>(lines.Length);
        var inComment = false;

        foreach (var line in lines)
        {
            var tokens = new List<CodeToken>();
            var index = 0;

            while (index < line.Length)
            {
                if (inComment)
                {
                    index = ReadXamlCommentRest(line, index, tokens, ref inComment);
                    continue;
                }

                if (Starts(line, index, "<!--"))
                {
                    inComment = true;
                    continue;
                }

                var current = line[index];

                if (current == '<')
                {
                    index = ReadTag(line, index, tokens);
                    continue;
                }

                if (current is '"' or '\'')
                {
                    index = ReadValue(line, index, tokens);
                    continue;
                }

                if (current == '{')
                {
                    index = ReadMarkup(line, index, tokens);
                    continue;
                }

                if (current == '>')
                {
                    tokens.Add(new(">", CodeTokenKind.Tag));
                    index++;
                    continue;
                }

                if (char.IsLetter(current) || current is '_' or ':')
                {
                    index = ReadWord(line, index, tokens, CodeTokenKind.Attribute, isXaml: true);
                    continue;
                }

                if (char.IsWhiteSpace(current))
                {
                    index = ReadSpace(line, index, tokens);
                    continue;
                }

                tokens.Add(new(current.ToString(), CodeTokenKind.Text));
                index++;
            }

            result.Add([.. tokens]);
        }

        return result;
    }

    private static int ReadCommentRest(string line, int index, List<CodeToken> tokens, ref bool inComment)
    {
        var close = line.IndexOf("*/", index, StringComparison.Ordinal);

        if (close < 0)
        {
            tokens.Add(new(line[index..], CodeTokenKind.Comment));

            return line.Length;
        }

        tokens.Add(new(line[index..(close + 2)], CodeTokenKind.Comment));
        inComment = false;

        return close + 2;
    }

    private static int ReadXamlCommentRest(string line, int index, List<CodeToken> tokens, ref bool inComment)
    {
        var close = line.IndexOf("-->", index, StringComparison.Ordinal);

        if (close < 0)
        {
            tokens.Add(new(line[index..], CodeTokenKind.Comment));

            return line.Length;
        }

        tokens.Add(new(line[index..(close + 3)], CodeTokenKind.Comment));
        inComment = false;

        return close + 3;
    }

    private static int ReadVerbatim(string line, int index, List<CodeToken> tokens)
    {
        var start = index;
        index += 2;

        while (index < line.Length)
        {
            if (line[index] != '"')
            {
                index++;
                continue;
            }

            if (index + 1 < line.Length && line[index + 1] == '"')
            {
                index += 2;
                continue;
            }

            index++;
            break;
        }

        tokens.Add(new(line[start..index], CodeTokenKind.Literal));

        return index;
    }

    private static int ReadQuoted(string line, int index, List<CodeToken> tokens)
    {
        var start = index;
        var quote = line[index];
        index++;

        while (index < line.Length)
        {
            if (line[index] == '\\')
            {
                index += Math.Min(2, line.Length - index);
                continue;
            }

            if (line[index] == quote)
            {
                index++;
                break;
            }

            index++;
        }

        tokens.Add(new(line[start..index], CodeTokenKind.Literal));

        return index;
    }

    private static int ReadValue(string line, int index, List<CodeToken> tokens)
    {
        var start = index;
        var quote = line[index];
        index++;
        var markup = index < line.Length && line[index] == '{';

        while (index < line.Length)
        {
            if (line[index] == quote)
            {
                index++;
                break;
            }

            index++;
        }

        tokens.Add(new(line[start..index], markup ? CodeTokenKind.Markup : CodeTokenKind.Literal));

        return index;
    }

    private static int ReadMarkup(string line, int index, List<CodeToken> tokens)
    {
        var start = index;

        while (index < line.Length && line[index] != '}')
        {
            index++;
        }

        if (index < line.Length)
        {
            index++;
        }

        tokens.Add(new(line[start..index], CodeTokenKind.Markup));

        return index;
    }

    private static int ReadTag(string line, int index, List<CodeToken> tokens)
    {
        tokens.Add(new("<", CodeTokenKind.Tag));
        index++;

        if (index < line.Length && line[index] == '/')
        {
            tokens.Add(new("/", CodeTokenKind.Tag));
            index++;
        }

        var start = index;
        index = ReadNameEnd(line, index);

        if (index > start)
        {
            tokens.Add(new(line[start..index], CodeTokenKind.Tag));
        }

        return index;
    }

    private static int ReadAttribute(string line, int index, List<CodeToken> tokens)
    {
        var close = line.IndexOf(']', index);

        if (close < 0)
        {
            tokens.Add(new(line[index..], CodeTokenKind.Attribute));

            return line.Length;
        }

        tokens.Add(new(line[index..(close + 1)], CodeTokenKind.Attribute));

        return close + 1;
    }

    private static int ReadNumber(string line, int index, List<CodeToken> tokens)
    {
        var start = index;

        while (index < line.Length && (char.IsLetterOrDigit(line[index]) || line[index] is '.' or '_'))
        {
            index++;
        }

        tokens.Add(new(line[start..index], CodeTokenKind.Number));

        return index;
    }

    private static int ReadWord(
      string line,
      int index,
      List<CodeToken> tokens,
      CodeTokenKind defaultKind,
      bool isXaml = false)
    {
        var start = index;
        index = ReadNameEnd(line, index);

        var word = line[start..index];
        var kind = isXaml && IsFollowedByAssignment(line, index) ? CodeTokenKind.Attribute : KindOf(word, defaultKind);

        tokens.Add(new(word, kind));

        return index;
    }

    private static int ReadNameEnd(string line, int index)
    {
        while (index < line.Length)
        {
            var current = line[index];

            if (!char.IsLetterOrDigit(current) && current is not ('_' or ':' or '.' or '-'))
            {
                break;
            }

            index++;
        }

        return index;
    }

    private static int ReadSpace(string line, int index, List<CodeToken> tokens)
    {
        var start = index;

        while (index < line.Length && char.IsWhiteSpace(line[index]))
        {
            index++;
        }

        tokens.Add(new(line[start..index], CodeTokenKind.Text));

        return index;
    }

    private static CodeTokenKind KindOf(string word, CodeTokenKind defaultKind)
    {
        if (Keywords.Contains(word))
        {
            return CodeTokenKind.Keyword;
        }

        return char.IsUpper(word[0]) ? CodeTokenKind.Type : defaultKind;
    }

    private static bool IsFollowedByAssignment(string line, int index)
    {
        while (index < line.Length && char.IsWhiteSpace(line[index]))
        {
            index++;
        }

        return index < line.Length && line[index] == '=';
    }

    private static bool Starts(string line, int index, string value) =>
      index + value.Length <= line.Length
      && string.CompareOrdinal(line, index, value, 0, value.Length) == 0;

    private static string[] Split(string? source)
    {
        var text = (source ?? string.Empty)
          .Replace("\r\n", "\n", StringComparison.Ordinal)
          .Replace('\r', '\n')
          .TrimEnd('\n');

        return text.Split('\n');
    }
}
