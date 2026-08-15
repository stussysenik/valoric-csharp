using System.Text;
using Valoric.Core.Ast;

namespace Valoric.Core.Compiler;

/// <summary>
/// Lowers a typed AST to WGSL (WebGPU Shading Language). The output runs
/// unmodified on both the browser WebGPU backend (navigator.gpu) and the
/// wgpu-native desktop backend (Metal/Vulkan/DX12). This single emitter is
/// the reason the compiler core is host-agnostic.
/// </summary>
public sealed class WgslEmitter : IEmitter
{
    /// <summary>Singleton instance — the emitter is stateless.</summary>
    public static WgslEmitter Instance { get; } = new();

    public string TargetName => "WGSL";

    /// <summary>Built-in functions that map directly to WGSL built-ins (same name, same args).</summary>
    private static readonly HashSet<string> WgslBuiltIns = new()
    {
        "sin", "cos", "abs", "floor", "ceil", "sqrt",
        "min", "max", "clamp", "mix", "pow", "smoothstep",
        "length", "distance",
    };

    /// <summary>Vector constructor names.</summary>
    private static readonly HashSet<string> VecConstructors = new()
    {
        "vec2", "vec3", "vec4",
    };

    public string Emit(Program program)
    {
        var sb = new StringBuilder();
        var funcs = program.Decls.OfType<Decl.Func>().ToList();
        var main = program.Entry
            ?? throw new InvalidOperationException("Program has no 'main' entry point.");

        // user functions
        foreach (var f in funcs)
            EmitFunc(sb, f);

        // shader entry: @fragment fn main(position: vec4f) -> @location(0) vec4f
        sb.AppendLine("@fragment");
        sb.AppendLine("fn main(position: vec4f) -> @location(0) vec4f {");
        sb.AppendLine("  let uv = position.xy;");
        sb.AppendLine($"  return {WrapReturn(main.Body)};");
        sb.AppendLine("}");

        return sb.ToString();
    }

    /// <summary>
    /// The Valoric language returns scalars/vecs from main, but WGSL
    /// fragment shaders must return vec4f. Splat or pad the value so
    /// the generated shader is always valid WGSL.
    /// </summary>
    private static string WrapReturn(Expr expr)
    {
        var inner = EmitExpr(expr, 1);
        return expr.Type switch
        {
            VType.Float => $"vec4f({inner}, {inner}, {inner}, 1.0)",
            VType.Vec2 => $"vec4f({inner}, 0.0, 1.0)",
            VType.Vec3 => $"vec4f({inner}, 1.0)",
            VType.Vec4 => inner,
            _ => $"vec4f({inner}, {inner}, {inner}, 1.0)",
        };
    }

    private static void EmitFunc(StringBuilder sb, Decl.Func f)
    {
        var ps = string.Join(", ", f.Params.Select(p => $"{p.Name}: {p.Type.ToWgsl()}"));
        sb.AppendLine($"fn {f.Name}({ps}) -> {f.ReturnType.ToWgsl()} {{");
        sb.AppendLine($"  return {EmitExpr(f.Body, 1)};");
        sb.AppendLine("}");
    }

    private static string EmitExpr(Expr expr, int indent) => expr switch
    {
        Expr.Number n => FormatNumber(n.Value),
        Expr.Variable v => v.Name,
        Expr.Binary bin =>
            $"({EmitExpr(bin.Left, indent)} {bin.Op.ToSymbol()} {EmitExpr(bin.Right, indent)})",
        Expr.FnCall call => EmitCall(call, indent),
        Expr.Let let =>
            $"let {let.Name} = {EmitExpr(let.Value, indent)}; {EmitExpr(let.Body, indent)}",
        Expr.FieldAccess fa =>
            $"{EmitExpr(fa.Target, indent)}.{fa.Fields}",
        _ => throw new InvalidOperationException(
            $"WGSL emitter: unsupported node '{expr.GetType().Name}'. " +
            $"UI layout nodes (box/row/column/text) are not valid in the WGSL backend."),
    };

    private static string EmitCall(Expr.FnCall call, int indent)
    {
        var args = string.Join(", ", call.Args.Select(a => EmitExpr(a, indent)));

        // Vector constructors: vec2(x, y) → vec2f(x, y)
        if (VecConstructors.Contains(call.Name))
            return $"vec{call.Name[^1]}f({args})";

        // WGSL built-ins use the same name
        return $"{call.Name}({args})";
    }

    private static string FormatNumber(double v) =>
        v % 1 == 0 ? $"{v:0.0}f" : $"{v:0.#####}f";
}
