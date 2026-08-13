using Valoric.Core.Compiler;
using Valoric.Core.Ast;

namespace Valoric.Core.Tests;

public class EmitterTests
{
    private static ValoricCompiler Compile => new();

    [Fact]
    public void Emits_simple_fragment()
    {
        var r = Compile.Compile("main { uv.xy }");
        Assert.True(r.Ok);
        Assert.NotNull(r.Wgsl);
        Assert.Contains("@fragment", r.Wgsl);
        Assert.Contains("fn main(position: vec4f)", r.Wgsl);
        Assert.Contains("return uv.xy;", r.Wgsl);
    }

    [Fact]
    public void Emits_binary_op()
    {
        var r = Compile.Compile("main { 1.0 + 2.0 }");
        Assert.True(r.Ok);
        Assert.Contains("(1.0f + 2.0f)", r.Wgsl);
    }

    [Fact]
    public void Emits_user_function()
    {
        var r = Compile.Compile("fn sq(x: float) -> float { x * x } main { sq(uv.x) }");
        Assert.True(r.Ok);
        Assert.Contains("fn sq(x: f32) -> f32", r.Wgsl);
        Assert.Contains("sq(uv.x)", r.Wgsl);
    }

    [Fact]
    public void Reports_type_error()
    {
        var r = Compile.Compile("main { uv + 1.0 }");
        Assert.False(r.Ok);
        Assert.Null(r.Wgsl);
    }

    [Fact]
    public void End_to_end_gradient()
    {
        var src = """
            fn clamp01(x: float) -> float { x }
            main { clamp01(uv.x) + clamp01(uv.y) }
            """;
        var r = Compile.Compile(src);
        Assert.True(r.Ok);
        Assert.Contains("clamp01", r.Wgsl);
    }
}
