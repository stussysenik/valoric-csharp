using Valoric.Core.Compiler;
using Valoric.Core.Ast;

namespace Valoric.Core.Tests;

public class EmitterTests
{
    private static ValoricCompiler Compile => new();

    [Fact]
    public void Smoothstep_builtin()
    {
        var r = Compile.Compile("main { smoothstep(0.0, 1.0, uv.x) }");
        Assert.True(r.Ok);
        Assert.Contains("smoothstep(0.0f, 1.0f, uv.x)", r.Output);
    }

    // ---- Template compilation tests ----
    // These verify that the template sources used in Valoric.Web.Models.Project.Templates
    // all compile successfully. If a template breaks, new users get a bad first impression.

    [Theory]
    [InlineData("main { uv.x + uv.y }")]
    [InlineData("main { length(uv - vec2(0.5, 0.5)) }")]
    [InlineData(@"main {
  let cx = floor(uv.x * 8.0);
  let cy = floor(uv.y * 8.0);
  let i = cx + cy;
  let m = i - floor(i * 0.5) * 2.0;
  m
}")]
    [InlineData("main { sin(uv.x * 12.0) * cos(uv.y * 12.0) * 0.5 + 0.5 }")]
    [InlineData(@"main {
  let d = length(uv - vec2(0.5, 0.5));
  sin(d * 40.0) * 0.5 + 0.5
}")]
    [InlineData(@"main {
  let v1 = sin(uv.x * 10.0);
  let v2 = sin(uv.y * 10.0);
  let v3 = sin((uv.x + uv.y) * 10.0);
  let v4 = sin(length(uv - vec2(0.5, 0.5)) * 20.0);
  (v1 + v2 + v3 + v4) * 0.25 + 0.5
}")]
    [InlineData(@"fn grid(p: vec2) -> float {
  let c = p - floor(p);
  let d = length(c - vec2(0.5, 0.5));
  1.0 - smoothstep(0.3, 0.35, d)
}
main { grid(uv * 6.0) }")]
    [InlineData(@"main {
  let t = clamp(uv.x, 0.0, 1.0);
  mix(vec3(0.1, 0.3, 0.8), vec3(0.9, 0.4, 0.2), t).xy
}")]
    [InlineData(@"main {
  let a = distance(uv, vec2(0.3, 0.3));
  let b = distance(uv, vec2(0.7, 0.7));
  min(a, b)
}")]
    public void Template_compiles(string src)
    {
        var r = Compile.Compile(src);
        Assert.True(r.Ok, $"Template failed to compile: {src}\nErrors: {string.Join(", ", r.Errors)}");
        Assert.NotNull(r.Output);
        Assert.Contains("@fragment", r.Output);
    }

    [Fact]
    public void Emits_simple_fragment()
    {
        var r = Compile.Compile("main { uv.xy }");
        Assert.True(r.Ok);
        Assert.NotNull(r.Output);
        Assert.Contains("@fragment", r.Output);
        Assert.Contains("fn main(position: vec4f)", r.Output);
        Assert.Contains("return vec4f(uv.xy, 0.0, 1.0);", r.Output);
    }

    [Fact]
    public void Emits_binary_op()
    {
        var r = Compile.Compile("main { 1.0 + 2.0 }");
        Assert.True(r.Ok);
        Assert.Contains("(1.0f + 2.0f)", r.Output);
    }

    [Fact]
    public void Emits_user_function()
    {
        var r = Compile.Compile("fn sq(x: float) -> float { x * x } main { sq(uv.x) }");
        Assert.True(r.Ok);
        Assert.Contains("fn sq(x: f32) -> f32", r.Output);
        Assert.Contains("sq(uv.x)", r.Output);
    }

    [Fact]
    public void Reports_type_error()
    {
        var r = Compile.Compile("main { uv + 1.0 }");
        Assert.False(r.Ok);
        Assert.Null(r.Output);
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
        Assert.Contains("clamp01", r.Output);
    }

    // ---- Built-in functions ----

    [Fact]
    public void Emits_sin_builtin()
    {
        var r = Compile.Compile("main { sin(uv.x) }");
        Assert.True(r.Ok);
        Assert.Contains("sin(uv.x)", r.Output);
    }

    [Fact]
    public void Emits_cos_builtin()
    {
        var r = Compile.Compile("main { cos(uv.x) }");
        Assert.True(r.Ok);
        Assert.Contains("cos(uv.x)", r.Output);
    }

    [Fact]
    public void Emits_clamp_builtin()
    {
        var r = Compile.Compile("main { clamp(uv.x, 0.0, 1.0) }");
        Assert.True(r.Ok);
        Assert.Contains("clamp(uv.x, 0.0f, 1.0f)", r.Output);
    }

    [Fact]
    public void Emits_length_builtin()
    {
        var r = Compile.Compile("main { length(uv) }");
        Assert.True(r.Ok);
        Assert.Contains("length(uv)", r.Output);
    }

    [Fact]
    public void Emits_mix_builtin()
    {
        var r = Compile.Compile("main { mix(0.0, 1.0, uv.x) }");
        Assert.True(r.Ok);
        Assert.Contains("mix(0.0f, 1.0f, uv.x)", r.Output);
    }

    [Fact]
    public void Emits_min_max_builtin()
    {
        var r = Compile.Compile("main { min(uv.x, 1.0) + max(uv.x, 0.0) }");
        Assert.True(r.Ok);
        Assert.Contains("min(uv.x, 1.0f)", r.Output);
        Assert.Contains("max(uv.x, 0.0f)", r.Output);
    }

    [Fact]
    public void Emits_pow_builtin()
    {
        var r = Compile.Compile("main { pow(uv.x, 2.0) }");
        Assert.True(r.Ok);
        Assert.Contains("pow(uv.x, 2.0f)", r.Output);
    }

    [Fact]
    public void Emits_distance_builtin()
    {
        var r = Compile.Compile("main { distance(uv, vec2(0.5, 0.5)) }");
        Assert.True(r.Ok);
        Assert.Contains("distance(uv, vec2f(0.5f, 0.5f))", r.Output);
    }

    [Fact]
    public void BuiltIn_overload_vec_works()
    {
        var r = Compile.Compile("main { sin(uv) + uv }");
        Assert.True(r.Ok);
        Assert.Contains("sin(uv)", r.Output);
    }

    // ---- Vector constructors ----

    [Fact]
    public void Emits_vec2_constructor()
    {
        var r = Compile.Compile("main { vec2(uv.x, uv.y) + uv }");
        Assert.True(r.Ok);
        Assert.Contains("vec2f(uv.x, uv.y)", r.Output);
    }

    [Fact]
    public void Emits_vec3_constructor()
    {
        var r = Compile.Compile("main { vec3(uv.x, uv.y, 0.5) }");
        Assert.True(r.Ok);
        Assert.Contains("vec3f(uv.x, uv.y, 0.5f)", r.Output);
    }

    [Fact]
    public void Emits_vec4_constructor()
    {
        var r = Compile.Compile("main { vec4(uv.x, uv.y, 0.0, 1.0) }");
        Assert.True(r.Ok);
        Assert.Contains("vec4f(uv.x, uv.y, 0.0f, 1.0f)", r.Output);
    }

    [Fact]
    public void Emits_vec_splat_constructor()
    {
        var r = Compile.Compile("main { vec2(uv.x) + uv }");
        Assert.True(r.Ok);
        Assert.Contains("vec2f(uv.x)", r.Output);
    }

    [Fact]
    public void Vec_constructor_composed_with_builtin()
    {
        var r = Compile.Compile("main { length(vec2(uv.x, uv.y)) }");
        Assert.True(r.Ok);
        Assert.Contains("length(vec2f(uv.x, uv.y))", r.Output);
    }

    [Fact]
    public void User_function_shadows_builtin_emission()
    {
        var r = Compile.Compile("fn sin(x: float) -> float { x * 2.0 } main { sin(uv.x) }");
        Assert.True(r.Ok);
        // User function should be emitted with its body, not WGSL built-in
        Assert.Contains("fn sin(x: f32) -> f32", r.Output);
        Assert.Contains("sin(uv.x)", r.Output);
    }
}
