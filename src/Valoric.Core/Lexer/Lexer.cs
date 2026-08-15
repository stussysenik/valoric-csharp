using Valoric.Core.Ast;

namespace Valoric.Core.Lexing;

/// <summary>
/// Hand-written scanner. Produces a Token stream for the parser. No regex,
/// no allocations beyond the token structs themselves.
/// </summary>
public static class Lexer
{
    private static readonly HashSet<string> Keywords = new()
    {
        // NOTE: "uv" is intentionally NOT a keyword — it is a built-in variable
        // (the shader's UV coordinate), bound in TypeCheck's mainEnv.
        "let", "fn", "main",
        "vec2", "vec3", "vec4", "float",
        // UI layout keywords
        "box", "row", "column", "text",
    };

    public static IReadOnlyList<Token> Scan(ReadOnlySpan<char> source)
    {
        var tokens = new List<Token>();
        int pos = 0, line = 1, col = 1;

        void Add(TokenType type, string lex) =>
            tokens.Add(new Token(type, lex, line, col));

        while (pos < source.Length)
        {
            char c = source[pos];

            // whitespace
            if (c == '\n') { line++; col = 1; pos++; continue; }
            if (char.IsWhiteSpace(c)) { pos++; col++; continue; }

            // line comments
            if (c == '/' && pos + 1 < source.Length && source[pos + 1] == '/')
            {
                while (pos < source.Length && source[pos] != '\n') pos++;
                continue;
            }

            // numbers
            if (char.IsDigit(c) || (c == '.' && pos + 1 < source.Length && char.IsDigit(source[pos + 1])))
            {
                int start = pos;
                while (pos < source.Length && (char.IsDigit(source[pos]) || source[pos] == '.')) pos++;
                string lex = source[start..pos].ToString();
                Add(TokenType.Number, lex);
                col += pos - start;
                continue;
            }

            // identifiers / keywords
            if (char.IsLetter(c) || c == '_')
            {
                int start = pos;
                while (pos < source.Length && (char.IsLetterOrDigit(source[pos]) || source[pos] == '_')) pos++;
                string lex = source[start..pos].ToString();
                Add(Keywords.Contains(lex) ? TokenType.Keyword : TokenType.Identifier, lex);
                col += pos - start;
                continue;
            }

            // string literals: "…" (no escape handling yet — keep it tiny)
            if (c == '"')
            {
                int start = pos + 1;
                pos++;
                while (pos < source.Length && source[pos] != '"') pos++;
                if (pos >= source.Length)
                    throw new LexException("Unterminated string literal", line, col);
                string lex = source[start..pos].ToString();
                pos++; // consume closing quote
                Add(TokenType.String, lex);
                col += pos - start;
                continue;
            }

            // two-char arrow (return type): ->
            if (c == '-' && pos + 1 < source.Length && source[pos + 1] == '>')
            {
                Add(TokenType.Symbol, "->");
                pos += 2; col += 2;
                continue;
            }

            // single-char symbols
            if ("+-*/(){}=>:.;,".Contains(c))
            {
                Add(TokenType.Symbol, c.ToString());
                pos++; col++;
                continue;
            }

            throw new LexException($"Unexpected '{c}'", line, col);
        }

        Add(TokenType.Eof, "");
        return tokens;
    }
}

public class LexException : Exception
{
    public int Line { get; }
    public int Column { get; }
    public LexException(string message, int line, int column)
        : base($"{message} (line {line}, col {column})")
    {
        Line = line; Column = column;
    }
}
