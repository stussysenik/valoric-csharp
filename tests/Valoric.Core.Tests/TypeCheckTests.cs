using Valoric.Core.Ast;
using Valoric.Core.Compiler;
using Valoric.Core.Lexing;
using Valoric.Core.Parsing;

namespace Valoric.Core.Tests;

public class TypeCheckTests
{
    private static TypeCheck.Result Check(string src) =>
        TypeCheck.Run(Parser.Parse(Lexer.Scan(src)));

    [Fact]
    public void Number_is_float()
    {
        var r = Check("main { 1.0 }");
        Assert.True(r.Ok);
    }

    [Fact]
    public void Vec_add_is_vec()
    {
        var r = Check("main { uv + uv }");
        Assert.True(r.Ok);
    }

    [Fact]
    public void Undefined_variable_errors()
    {
        var r = Check("main { unknown + 1.0 }");
        Assert.False(r.Ok);
        Assert.Contains(r.Errors, e => e.Contains("Undefined"));
    }

    [Fact]
    public void Type_mismatch_errors()
    {
        var r = Check("main { uv + 1.0 }"); // vec2 + float
        Assert.False(r.Ok);
    }

    [Fact]
    public void Function_call_types_return_type()
    {
        var r = Check("fn id(x: vec2) -> vec2 { x } main { id(uv) }");
        Assert.True(r.Ok);
    }
}
