using Valoric.Core.Ast;
using Valoric.Core.Lexing;
using Valoric.Core.Parsing;

namespace Valoric.Core.Tests;

public class ParserTests
{
    private static Program Parse(string src) =>
        Parser.Parse(Lexer.Scan(src));

    [Fact]
    public void Parses_main_with_number()
    {
        var p = Parse("main { 1.0 }");
        var main = p.Entry!;
        Assert.IsType<Expr.Number>(main.Body);
    }

    [Fact]
    public void Parses_binary_precedence()
    {
        // 1 + 2 * 3  =>  1 + (2*3)
        var p = Parse("main { 1 + 2 * 3 }");
        var body = p.Entry!.Body;
        var bin = Assert.IsType<Expr.Binary>(body);
        Assert.Equal(BinOp.Add, bin.Op);
        Assert.Equal(1.0, Assert.IsType<Expr.Number>(bin.Left).Value);
        var right = Assert.IsType<Expr.Binary>(bin.Right);
        Assert.Equal(BinOp.Mul, right.Op);
    }

    [Fact]
    public void Parses_field_access()
    {
        var p = Parse("main { uv.x }");
        var fa = Assert.IsType<Expr.FieldAccess>(p.Entry!.Body);
        Assert.Equal("x", fa.Fields);
        Assert.IsType<Expr.Variable>(fa.Target);
    }

    [Fact]
    public void Parses_function_and_call()
    {
        var p = Parse("fn dup(x: float) -> float { x + x } main { dup(2.0) }");
        var funcs = p.Decls.OfType<Decl.Func>().ToList();
        Assert.Single(funcs);
        Assert.Equal("dup", funcs[0].Name);
        var call = Assert.IsType<Expr.FnCall>(p.Entry!.Body);
        Assert.Equal("dup", call.Name);
        Assert.Single(call.Args);
    }

    [Fact]
    public void Parses_let_binding()
    {
        var p = Parse("main { let a = 5.0; a + 1.0 }");
        var let = Assert.IsType<Expr.Let>(p.Entry!.Body);
        Assert.Equal("a", let.Name);
        Assert.IsType<Expr.Binary>(let.Body);
    }

    [Fact]
    public void Throws_on_missing_closing_brace()
    {
        Assert.Throws<ParseException>(() => Parse("main { 1.0"));
    }
}
