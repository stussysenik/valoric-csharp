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

    // ---- Built-in functions ----

    [Fact]
    public void BuiltIn_sin_float_returns_float()
    {
        var r = Check("main { sin(uv.x) }");
        Assert.True(r.Ok);
    }

    [Fact]
    public void BuiltIn_sin_vec2_returns_vec2()
    {
        var r = Check("main { sin(uv) + uv }");
        Assert.True(r.Ok);
    }

    [Fact]
    public void BuiltIn_cos_abs_floor_ceil_sqrt()
    {
        var r = Check("main { cos(uv.x) + abs(uv.x) + floor(uv.x) + ceil(uv.x) + sqrt(uv.x) }");
        Assert.True(r.Ok);
    }

    [Fact]
    public void BuiltIn_min_max_clamp_mix_pow()
    {
        var r = Check("main { min(uv.x, 1.0) + max(uv.x, 0.0) + clamp(uv.x, 0.0, 1.0) + mix(0.0, 1.0, uv.x) + pow(uv.x, 2.0) }");
        Assert.True(r.Ok);
    }

    [Fact]
    public void BuiltIn_length_distance()
    {
        var r = Check("main { length(uv) + distance(uv, vec2(0.5, 0.5)) }");
        Assert.True(r.Ok);
    }

    [Fact]
    public void BuiltIn_clamp_vec_returns_vec()
    {
        var r = Check("main { clamp(uv, vec2(0.0, 0.0), vec2(1.0, 1.0)) + uv }");
        Assert.True(r.Ok);
    }

    [Fact]
    public void BuiltIn_mix_vec_returns_vec()
    {
        var r = Check("main { mix(vec2(0.0, 0.0), vec2(1.0, 1.0), uv.x) + uv }");
        Assert.True(r.Ok);
    }

    [Fact]
    public void BuiltIn_wrong_arg_count_errors()
    {
        var r = Check("main { sin(uv.x, uv.x) }");
        Assert.False(r.Ok);
        Assert.Contains(r.Errors, e => e.Contains("No overload"));
    }

    [Fact]
    public void BuiltIn_wrong_arg_type_errors()
    {
        var r = Check("main { length(1.0) }"); // length expects vec, not float
        Assert.False(r.Ok);
    }

    [Fact]
    public void User_function_shadows_builtin()
    {
        var r = Check("fn sin(x: float) -> float { x * 2.0 } main { sin(uv.x) }");
        Assert.True(r.Ok);
    }

    // ---- Vector constructors ----

    [Fact]
    public void Vec2_constructor_types_as_vec2()
    {
        var r = Check("main { vec2(uv.x, uv.y) + uv }");
        Assert.True(r.Ok);
    }

    [Fact]
    public void Vec3_constructor_types_as_vec3()
    {
        var r = Check("main { vec3(uv.x, uv.y, 0.5) + vec3(0.0, 0.0, 0.0) }");
        Assert.True(r.Ok);
    }

    [Fact]
    public void Vec4_constructor_types_as_vec4()
    {
        var r = Check("main { vec4(uv.x, uv.y, 0.0, 1.0) + vec4(0.0, 0.0, 0.0, 0.0) }");
        Assert.True(r.Ok);
    }

    [Fact]
    public void Vec_splat_constructor()
    {
        var r = Check("main { vec2(uv.x) + uv }");
        Assert.True(r.Ok);
    }

    [Fact]
    public void Vec_constructor_composed_with_builtin()
    {
        var r = Check("main { length(vec2(uv.x, uv.y)) + sin(uv.x) }");
        Assert.True(r.Ok);
    }
}
