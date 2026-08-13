using Valoric.Core.Lexing;

namespace Valoric.Core.Tests;

public class LexerTests
{
    [Fact]
    public void Scans_numbers_identifiers_symbols()
    {
        var toks = Lexer.Scan("let x = 1.5 + uv.x").ToList();
        Assert.Equal(TokenType.Keyword, toks[0].Type);   // let
        Assert.Equal("let", toks[0].Lexeme);
        Assert.Equal(TokenType.Identifier, toks[1].Type); // x
        Assert.Equal(TokenType.Symbol, toks[2].Type);     // =
        Assert.Equal(TokenType.Number, toks[3].Type);     // 1.5
        Assert.Equal("1.5", toks[3].Lexeme);
        Assert.Equal(TokenType.Symbol, toks[4].Type);     // +
        Assert.Equal(TokenType.Identifier, toks[5].Type); // uv
        Assert.Equal(TokenType.Symbol, toks[6].Type);     // .
        Assert.Equal(TokenType.Identifier, toks[7].Type); // x
        Assert.Equal(TokenType.Eof, toks[8].Type);
    }

    [Fact]
    public void Tracks_line_and_column()
    {
        var toks = Lexer.Scan("a\nb").ToList();
        Assert.Equal(1, toks[0].Line);
        Assert.Equal(2, toks[1].Line);
    }

    [Fact]
    public void Skips_line_comments()
    {
        var toks = Lexer.Scan("x // this is a comment\ny").ToList();
        Assert.Equal("x", toks[0].Lexeme);
        Assert.Equal("y", toks[1].Lexeme);
    }

    [Fact]
    public void Throws_on_unknown_char()
    {
        Assert.Throws<LexException>(() => Lexer.Scan("x $").ToList());
    }
}
