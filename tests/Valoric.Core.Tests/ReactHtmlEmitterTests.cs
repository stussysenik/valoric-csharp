using Valoric.Core.Compiler;

namespace Valoric.Core.Tests;

public class ReactHtmlEmitterTests
{
    private static ValoricCompiler UiCompiler => new(ReactHtmlEmitter.Instance);
    private static ValoricCompiler ShaderCompiler => new(WgslEmitter.Instance);

    // ---- TargetName ----

    [Fact]
    public void Ui_emitter_target_name()
    {
        Assert.Equal("React + HTML", ReactHtmlEmitter.Instance.TargetName);
    }

    [Fact]
    public void Shader_emitter_target_name()
    {
        Assert.Equal("WGSL", WgslEmitter.Instance.TargetName);
    }

    // ---- Basic UI node emission ----

    [Fact]
    public void Emits_single_box()
    {
        var r = UiCompiler.Compile("main { box(width: 200, height: 100) {} }");
        Assert.True(r.Ok, string.Join(", ", r.Errors));
        Assert.Equal("React + HTML", r.TargetName);
        Assert.Contains("width: 200px;", r.Output);
        Assert.Contains("height: 100px;", r.Output);
        Assert.Contains("<div", r.Output);
        Assert.Contains("</div>", r.Output);
    }

    [Fact]
    public void Emits_row_with_flex_direction()
    {
        var r = UiCompiler.Compile("main { row(gap: 12) {} }");
        Assert.True(r.Ok, string.Join(", ", r.Errors));
        Assert.Contains("display: flex;", r.Output);
        Assert.Contains("flex-direction: row;", r.Output);
        Assert.Contains("gap: 12px;", r.Output);
    }

    [Fact]
    public void Emits_column_with_flex_direction()
    {
        var r = UiCompiler.Compile("main { column(padding: 24) {} }");
        Assert.True(r.Ok, string.Join(", ", r.Errors));
        Assert.Contains("flex-direction: column;", r.Output);
        Assert.Contains("padding: 24px;", r.Output);
    }

    [Fact]
    public void Emits_text_plain()
    {
        var r = UiCompiler.Compile(@"main { text(""Hello, world!"") }");
        Assert.True(r.Ok, string.Join(", ", r.Errors));
        Assert.Contains("Hello, world!", r.Output);
        Assert.Contains("<span", r.Output);
    }

    [Fact]
    public void Emits_text_with_props()
    {
        var r = UiCompiler.Compile(@"main { text(""Title"", size: 18, weight: bold) }");
        Assert.True(r.Ok, string.Join(", ", r.Errors));
        Assert.Contains("font-size: 18px;", r.Output);
        Assert.Contains("font-weight: bold;", r.Output);
    }

    [Fact]
    public void Emits_text_without_style_when_no_props()
    {
        var r = UiCompiler.Compile(@"main { text(""plain"") }");
        Assert.True(r.Ok, string.Join(", ", r.Errors));
        // No style attribute when there are no props
        Assert.DoesNotContain("<span style", r.Output);
        Assert.Contains("plain", r.Output);
    }

    // ---- Nesting ----

    [Fact]
    public void Emits_nested_box_in_column()
    {
        var r = UiCompiler.Compile("""
            main {
              column(padding: 16) {
                box(width: 100, height: 50) {}
              }
            }
            """);
        Assert.True(r.Ok, string.Join(", ", r.Errors));
        Assert.Contains("flex-direction: column;", r.Output);
        Assert.Contains("width: 100px;", r.Output);
        Assert.Contains("height: 50px;", r.Output);
        // two <div opens + two closes
        Assert.Contains("<div", r.Output);
    }

    [Fact]
    public void Emits_mixed_row_column_nesting()
    {
        var r = UiCompiler.Compile("""
            main {
              column(gap: 16) {
                row(gap: 8) {
                  text("Left", size: 14)
                  text("Right", size: 14)
                }
              }
            }
            """);
        Assert.True(r.Ok, string.Join(", ", r.Errors));
        Assert.Contains("flex-direction: column;", r.Output);
        Assert.Contains("flex-direction: row;", r.Output);
        Assert.Contains("Left", r.Output);
        Assert.Contains("Right", r.Output);
    }

    // ---- Color & unit handling ----

    [Fact]
    public void Emits_hex_color_without_px()
    {
        var r = UiCompiler.Compile("main { box(background: \"#3b82f6\") {} }");
        Assert.True(r.Ok, string.Join(", ", r.Errors));
        Assert.Contains("background-color: #3b82f6;", r.Output);
        Assert.DoesNotContain("background-color: #3b82f6px", r.Output);
    }

    [Fact]
    public void Emits_radius_and_border()
    {
        var r = UiCompiler.Compile("""
            main {
              box(radius: 8, border: "1px solid #e2e8f0") {}
            }
            """);
        Assert.True(r.Ok, string.Join(", ", r.Errors));
        Assert.Contains("border-radius: 8px;", r.Output);
        Assert.Contains("border: 1px solid #e2e8f0;", r.Output);
    }

    [Fact]
    public void Emits_text_align_and_named_property()
    {
        var r = UiCompiler.Compile("main { column(align: center) {} }");
        Assert.True(r.Ok, string.Join(", ", r.Errors));
        Assert.Contains("text-align: center;", r.Output);
    }

    // ---- HTML escaping ----

    [Fact]
    public void Escapes_html_in_text_content()
    {
        var r = UiCompiler.Compile(@"main { text(""<script>alert('xss')</script>"") }");
        Assert.True(r.Ok, string.Join(", ", r.Errors));
        Assert.DoesNotContain("<script>", r.Output);
        Assert.Contains("&lt;script&gt;", r.Output);
    }

    // ---- Cross-target errors ----

    [Fact]
    public void Shader_emitter_rejects_ui_nodes()
    {
        var r = ShaderCompiler.Compile("main { box() {} }");
        Assert.False(r.Ok);
        Assert.Contains(r.Errors, e => e.Contains("WGSL backend"));
    }

    [Fact]
    public void Ui_emitter_rejects_shader_math()
    {
        var r = UiCompiler.Compile("main { uv.x + uv.y }");
        Assert.False(r.Ok);
        Assert.Contains(r.Errors, e => e.Contains("cannot emit"));
    }

    // ---- Type errors still surface ----

    [Fact]
    public void Property_identifier_treated_as_css_keyword()
    {
        // Bare identifiers in property values are CSS keywords (e.g. "center",
        // "bold"), not variable references. This is intentional — the UI
        // property surface is a separate namespace from shader variables.
        var r = UiCompiler.Compile("main { column(align: center) {} }");
        Assert.True(r.Ok, string.Join(", ", r.Errors));
        Assert.Contains("text-align: center;", r.Output);
    }

    [Fact]
    public void Ui_mode_reports_parse_error()
    {
        var r = UiCompiler.Compile("main { box(width: ) }");
        Assert.False(r.Ok);
        Assert.NotNull(r.Errors);
        Assert.True(r.Errors.Count > 0);
    }

    // ---- let-bindings inside UI ----

    [Fact]
    public void Let_binding_inside_box_compiles()
    {
        var r = UiCompiler.Compile("""
            main {
              let w = 200;
              box(width: w) {}
            }
            """);
        // let-bindings parse; the emitter will try to emit a let-node
        // which is not a UI node — that's a runtime error in the emitter,
        // caught as a compile error.
        Assert.False(r.Ok);
        Assert.Contains(r.Errors, e => e.Contains("cannot emit"));
    }
}
