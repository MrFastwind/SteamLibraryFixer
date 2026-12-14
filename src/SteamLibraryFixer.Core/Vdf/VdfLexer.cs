using System.Text;

namespace SteamLibraryFixer.Core.Vdf;

/// <summary>Line-based tokenizer for Valve Data Format text. Mirrors the original Java lexer.</summary>
public static class VdfLexer
{
    private const string Whitespaces = " \t";

    public static List<Token> Tokenize(string data) => Tokenize(new StringReader(data));

    public static List<Token> TokenizeFile(string path)
    {
        using var reader = new StreamReader(path);
        return Tokenize(reader);
    }

    public static List<Token> Tokenize(TextReader reader)
    {
        var tokens = new List<Token>();
        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            using var lineReader = new StringReader(line);
            int r;
            while ((r = lineReader.Read()) != -1)
            {
                char c = (char)r;
                if (Whitespaces.Contains(c))
                {
                    tokens.Add(new Token(TokenType.Spacer, c.ToString()));
                    continue;
                }
                if (c == '{')
                {
                    tokens.Add(new Token(TokenType.ContainerOpen, "{"));
                    continue;
                }
                if (c == '}')
                {
                    tokens.Add(new Token(TokenType.ContainerClose, "}"));
                    continue;
                }
                if (c == '"')
                {
                    var field = ReadField(lineReader, out bool terminated);
                    if (!terminated)
                        throw new InvalidOperationException($"Unterminated quoted field near: {field.Value}");
                    tokens.Add(field);
                }
            }
            tokens.Add(new Token(TokenType.Newline, "\n"));
        }

        while (tokens.Count > 0 && tokens[^1].Type == TokenType.Newline)
            tokens.RemoveAt(tokens.Count - 1);

        return tokens;
    }

    private static Token ReadField(TextReader reader, out bool terminated)
    {
        bool numeric = true;
        int dividers = 0;
        var field = new StringBuilder();
        terminated = false;
        int ch;
        while ((ch = reader.Read()) != -1)
        {
            char c = (char)ch;
            if (c == '"')
            {
                terminated = true;
                break;
            }
            if (c == '.') dividers++;
            else if (!char.IsDigit(c)) numeric = false;
            field.Append(c);
        }

        string value = field.ToString();
        if (numeric && dividers == 1) return new Token(TokenType.Float, value);
        if (numeric) return new Token(TokenType.Integer, value);
        return new Token(TokenType.String, value);
    }
}
