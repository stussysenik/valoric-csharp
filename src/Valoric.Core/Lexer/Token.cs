namespace Valoric.Core.Lexing;

public enum TokenType
{
    Number, Identifier, Keyword, Symbol, Eof,
}

public readonly record struct Token(
    TokenType Type,
    string Lexeme,
    int Line,
    int Column
);
