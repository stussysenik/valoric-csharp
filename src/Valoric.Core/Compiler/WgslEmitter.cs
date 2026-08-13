using System.Text;
using Valoric.Core.Ast;

namespace Valoric.Core.Compiler;

/// <summary>
/// Lowers a typed AST to WGSL (WebGPU Shading Language). The output runs
/// unmodified on both the browser WebGPU backend (navigator.gpu) and the
/// Silk.NET wgpu-native desktop backend (Metal). This single emitter is the
/// reason the compiler core is host-agnostic.
/// </summary>
public static class WgslEmitter
{
    public static string Emit(Program program)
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
        sb.AppendLine($"  return {EmitExpr(main.Body, 1)};");
        sb.AppendLine("}");

        return sb.ToString();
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
        Expr.FnCall call =>
            $"{call.Name}({string.Join(", ", call.Args.Select(a => EmitExpr(a, indent)))})",
        Expr.Let let =>
            $"let {let.Name} = {EmitExpr(let.Value, indent)}; {EmitExpr(let.Body, indent)}",
        Expr.FieldAccess fa =>
            $"{EmitExpr(fa.Target, indent)}.{fa.Fields}",
        _ => throw new InvalidOperationException($"Unknown expr: {expr.GetType().Name}"),
    };

    private static string FormatNumber(double v) =>
        v % 1 == 0 ? $"{v:0.0}f" : $"{v:0.#####}f";
}
