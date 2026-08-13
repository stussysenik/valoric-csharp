using Valoric.Core.Ast;

namespace Valoric.Core.Compiler;

/// <summary>
/// Walks the immutable AST and annotates every node with its VType via
/// pattern matching. Returns a structurally-new tree (no mutation). When the
/// program is ill-typed it returns a list of errors instead of throwing — the
/// host surfaces these in the editor.
/// </summary>
public static class TypeCheck
{
    public record Result(bool Ok, IReadOnlyList<Decl> TypedExprs, IReadOnlyList<string> Errors);

    public static Result Run(Program program)
    {
        var errors = new List<string>();
        var env = new Dictionary<string, VType>();
        var typed = new List<Decl>();

        // first pass: collect function signatures
        var funcs = new Dictionary<string, (IReadOnlyList<Param> ps, VType ret)>();
        foreach (var f in program.Decls.OfType<Decl.Func>())
            funcs[f.Name] = (f.Params, f.ReturnType);

        foreach (var decl in program.Decls)
        {
            switch (decl)
            {
                case Decl.Func f:
                    var fnEnv = new Dictionary<string, VType>(env);
                    foreach (var p in f.Params) fnEnv[p.Name] = p.Type;
                    var (fbody, ferr) = Infer(f.Body, fnEnv, funcs);
                    errors.AddRange(ferr);
                    typed.Add(f with { Body = fbody });
                    break;

                case Decl.Main m:
                    var mainEnv = new Dictionary<string, VType>(env) { ["uv"] = VType.Vec2 };
                    var (mbody, merr) = Infer(m.Body, mainEnv, funcs);
                    errors.AddRange(merr);
                    typed.Add(m with { Body = mbody });
                    break;
            }
        }

        return new Result(errors.Count == 0, typed, errors);
    }

    private static (Expr, List<string>) Infer(Expr expr, Dictionary<string, VType> env,
        Dictionary<string, (IReadOnlyList<Param> ps, VType ret)> funcs)
    {
        var errors = new List<string>();

        switch (expr)
        {
            case Expr.Number:
                return (expr with { Type = VType.Float }, errors);

            case Expr.Variable v:
                if (env.TryGetValue(v.Name, out var vt))
                    return (v with { Type = vt }, errors);
                errors.Add($"Undefined variable '{v.Name}'");
                return (expr, errors);

            case Expr.Binary bin:
                var (l, le) = Infer(bin.Left, env, funcs);
                var (r, re) = Infer(bin.Right, env, funcs);
                errors.AddRange(le); errors.AddRange(re);
                var lt = l.Type; var rt = r.Type;
                var resultType = (bin.Op, lt, rt) switch
                {
                    (_, VType.Float, VType.Float) => VType.Float,
                    (_, VType.Vec2, VType.Vec2) when bin.Op is BinOp.Add or BinOp.Sub => VType.Vec2,
                    (_, VType.Vec3, VType.Vec3) when bin.Op is BinOp.Add or BinOp.Sub => VType.Vec3,
                    (_, VType.Vec4, VType.Vec4) when bin.Op is BinOp.Add or BinOp.Sub => VType.Vec4,
                    // scalar * vec, vec * scalar
                    (BinOp.Mul, VType.Float, VType.Vec2) => VType.Vec2,
                    (BinOp.Mul, VType.Vec2, VType.Float) => VType.Vec2,
                    (BinOp.Mul, VType.Float, VType.Vec3) => VType.Vec3,
                    (BinOp.Mul, VType.Vec3, VType.Float) => VType.Vec3,
                    (BinOp.Mul, VType.Float, VType.Vec4) => VType.Vec4,
                    (BinOp.Mul, VType.Vec4, VType.Float) => VType.Vec4,
                    (BinOp.Div, VType.Vec4, VType.Float) => VType.Vec4,
                    (BinOp.Div, VType.Vec3, VType.Float) => VType.Vec3,
                    (BinOp.Div, VType.Vec2, VType.Float) => VType.Vec2,
                    _ => VType.Unknown,
                };
                if (resultType == VType.Unknown)
                    errors.Add($"Cannot apply '{bin.Op.ToSymbol()}' to {lt} and {rt}");
                return (bin with { Left = l, Right = r, Type = resultType }, errors);

            case Expr.FnCall call:
                if (!funcs.TryGetValue(call.Name, out var sig))
                {
                    errors.Add($"Unknown function '{call.Name}'");
                    return (expr, errors);
                }
                var argExprs = new List<Expr>();
                foreach (var a in call.Args)
                {
                    var (at, ae) = Infer(a, env, funcs);
                    errors.AddRange(ae);
                    argExprs.Add(at);
                }
                if (argExprs.Count != sig.ps.Count)
                    errors.Add($"'{call.Name}' expects {sig.ps.Count} args, got {argExprs.Count}");
                return (call with { Args = argExprs, Type = sig.ret }, errors);

            case Expr.Let let:
                var (val, ve) = Infer(let.Value, env, funcs);
                errors.AddRange(ve);
                var bodyEnv = new Dictionary<string, VType>(env) { [let.Name] = val.Type };
                var (body, be) = Infer(let.Body, bodyEnv, funcs);
                errors.AddRange(be);
                return (let with { Value = val, Body = body, Type = body.Type }, errors);

            case Expr.FieldAccess fa:
                var (target, te) = Infer(fa.Target, env, funcs);
                errors.AddRange(te);
                var swizzleType = target.Type switch
                {
                    VType.Vec2 when fa.Fields.Length <= 2 => VTypeFromLen(fa.Fields.Length),
                    VType.Vec3 when fa.Fields.Length <= 3 => VTypeFromLen(fa.Fields.Length),
                    VType.Vec4 => VTypeFromLen(fa.Fields.Length),
                    _ => VType.Unknown,
                };
                if (swizzleType == VType.Unknown)
                    errors.Add($"Cannot swizzle {target.Type} with '.{fa.Fields}'");
                return (fa with { Target = target, Type = swizzleType }, errors);

            default:
                return (expr, errors);
        }
    }

    private static VType VTypeFromLen(int n) => n switch
    {
        1 => VType.Float,
        2 => VType.Vec2,
        3 => VType.Vec3,
        4 => VType.Vec4,
        _ => VType.Unknown,
    };
}
