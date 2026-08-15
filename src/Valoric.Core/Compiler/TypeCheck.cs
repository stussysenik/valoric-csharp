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
    /// <summary>A built-in function overload: a parameter list and its return type.
    /// Built-ins are matched after user functions, so users can shadow them.</summary>
    private sealed record BuiltIn(IReadOnlyList<Param> Params, VType Return);

    /// <summary>
    /// Pre-defined functions that don't need user definitions. Overloads are
    /// matched by argument count AND type. Vector constructors (vec2/3/4)
    /// are here too — the parser produces FnCall nodes for them.
    /// </summary>
    private static readonly Dictionary<string, List<BuiltIn>> BuiltIns = new()
    {
        ["sin"] = new()
        {
            new(new[] { new Param("x", VType.Float) }, VType.Float),
            new(new[] { new Param("x", VType.Vec2) }, VType.Vec2),
            new(new[] { new Param("x", VType.Vec3) }, VType.Vec3),
            new(new[] { new Param("x", VType.Vec4) }, VType.Vec4),
        },
        ["cos"] = new()
        {
            new(new[] { new Param("x", VType.Float) }, VType.Float),
            new(new[] { new Param("x", VType.Vec2) }, VType.Vec2),
            new(new[] { new Param("x", VType.Vec3) }, VType.Vec3),
            new(new[] { new Param("x", VType.Vec4) }, VType.Vec4),
        },
        ["abs"] = new()
        {
            new(new[] { new Param("x", VType.Float) }, VType.Float),
            new(new[] { new Param("x", VType.Vec2) }, VType.Vec2),
            new(new[] { new Param("x", VType.Vec3) }, VType.Vec3),
            new(new[] { new Param("x", VType.Vec4) }, VType.Vec4),
        },
        ["floor"] = new()
        {
            new(new[] { new Param("x", VType.Float) }, VType.Float),
            new(new[] { new Param("x", VType.Vec2) }, VType.Vec2),
            new(new[] { new Param("x", VType.Vec3) }, VType.Vec3),
            new(new[] { new Param("x", VType.Vec4) }, VType.Vec4),
        },
        ["ceil"] = new()
        {
            new(new[] { new Param("x", VType.Float) }, VType.Float),
            new(new[] { new Param("x", VType.Vec2) }, VType.Vec2),
            new(new[] { new Param("x", VType.Vec3) }, VType.Vec3),
            new(new[] { new Param("x", VType.Vec4) }, VType.Vec4),
        },
        ["sqrt"] = new()
        {
            new(new[] { new Param("x", VType.Float) }, VType.Float),
            new(new[] { new Param("x", VType.Vec2) }, VType.Vec2),
            new(new[] { new Param("x", VType.Vec3) }, VType.Vec3),
            new(new[] { new Param("x", VType.Vec4) }, VType.Vec4),
        },
        ["min"] = new()
        {
            new(new[] { new Param("a", VType.Float), new Param("b", VType.Float) }, VType.Float),
            new(new[] { new Param("a", VType.Vec2), new Param("b", VType.Vec2) }, VType.Vec2),
            new(new[] { new Param("a", VType.Vec3), new Param("b", VType.Vec3) }, VType.Vec3),
            new(new[] { new Param("a", VType.Vec4), new Param("b", VType.Vec4) }, VType.Vec4),
        },
        ["max"] = new()
        {
            new(new[] { new Param("a", VType.Float), new Param("b", VType.Float) }, VType.Float),
            new(new[] { new Param("a", VType.Vec2), new Param("b", VType.Vec2) }, VType.Vec2),
            new(new[] { new Param("a", VType.Vec3), new Param("b", VType.Vec3) }, VType.Vec3),
            new(new[] { new Param("a", VType.Vec4), new Param("b", VType.Vec4) }, VType.Vec4),
        },
        ["clamp"] = new()
        {
            new(new[] { new Param("x", VType.Float), new Param("lo", VType.Float), new Param("hi", VType.Float) }, VType.Float),
            new(new[] { new Param("x", VType.Vec2), new Param("lo", VType.Vec2), new Param("hi", VType.Vec2) }, VType.Vec2),
            new(new[] { new Param("x", VType.Vec3), new Param("lo", VType.Vec3), new Param("hi", VType.Vec3) }, VType.Vec3),
            new(new[] { new Param("x", VType.Vec4), new Param("lo", VType.Vec4), new Param("hi", VType.Vec4) }, VType.Vec4),
        },
        ["mix"] = new()
        {
            new(new[] { new Param("a", VType.Float), new Param("b", VType.Float), new Param("t", VType.Float) }, VType.Float),
            new(new[] { new Param("a", VType.Vec2), new Param("b", VType.Vec2), new Param("t", VType.Float) }, VType.Vec2),
            new(new[] { new Param("a", VType.Vec3), new Param("b", VType.Vec3), new Param("t", VType.Float) }, VType.Vec3),
            new(new[] { new Param("a", VType.Vec4), new Param("b", VType.Vec4), new Param("t", VType.Float) }, VType.Vec4),
        },
        ["pow"] = new()
        {
            new(new[] { new Param("x", VType.Float), new Param("y", VType.Float) }, VType.Float),
        },
        ["smoothstep"] = new()
        {
            new(new[] { new Param("edge0", VType.Float), new Param("edge1", VType.Float), new Param("x", VType.Float) }, VType.Float),
            new(new[] { new Param("edge0", VType.Vec2), new Param("edge1", VType.Vec2), new Param("x", VType.Vec2) }, VType.Vec2),
            new(new[] { new Param("edge0", VType.Vec3), new Param("edge1", VType.Vec3), new Param("x", VType.Vec3) }, VType.Vec3),
            new(new[] { new Param("edge0", VType.Vec4), new Param("edge1", VType.Vec4), new Param("x", VType.Vec4) }, VType.Vec4),
        },
        ["length"] = new()
        {
            new(new[] { new Param("v", VType.Vec2) }, VType.Float),
            new(new[] { new Param("v", VType.Vec3) }, VType.Float),
            new(new[] { new Param("v", VType.Vec4) }, VType.Float),
        },
        ["distance"] = new()
        {
            new(new[] { new Param("a", VType.Vec2), new Param("b", VType.Vec2) }, VType.Float),
            new(new[] { new Param("a", VType.Vec3), new Param("b", VType.Vec3) }, VType.Float),
            new(new[] { new Param("a", VType.Vec4), new Param("b", VType.Vec4) }, VType.Float),
        },
        ["vec2"] = new()
        {
            new(new[] { new Param("x", VType.Float), new Param("y", VType.Float) }, VType.Vec2),
            new(new[] { new Param("v", VType.Float) }, VType.Vec2),
        },
        ["vec3"] = new()
        {
            new(new[] { new Param("x", VType.Float), new Param("y", VType.Float), new Param("z", VType.Float) }, VType.Vec3),
            new(new[] { new Param("v", VType.Float) }, VType.Vec3),
        },
        ["vec4"] = new()
        {
            new(new[] { new Param("x", VType.Float), new Param("y", VType.Float), new Param("z", VType.Float), new Param("w", VType.Float) }, VType.Vec4),
            new(new[] { new Param("v", VType.Float) }, VType.Vec4),
        },
    };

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
                return InferFnCall(call, env, funcs, errors);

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

            // ── UI layout nodes ────────────────────────────────────────────
            // They describe a DOM-like tree, not a numeric value. Type is
            // Void. We still recurse into children so that any nested
            // expressions (e.g. a let-binding inside a box) get type-checked.
            case Expr.Box b:
                var (boxChildren, boxErrs) = InferChildren(b.Children, env, funcs);
                return (b with { Children = boxChildren, Type = VType.Void }, boxErrs);

            case Expr.Row row:
                var (rowChildren, rowErrs) = InferChildren(row.Children, env, funcs);
                return (row with { Children = rowChildren, Type = VType.Void }, rowErrs);

            case Expr.Column c:
                var (colChildren, colErrs) = InferChildren(c.Children, env, funcs);
                return (c with { Children = colChildren, Type = VType.Void }, colErrs);

            case Expr.Text t:
                return (t with { Type = VType.Void }, errors);

            default:
                return (expr, errors);
        }
    }

    /// <summary>
    /// Resolves a function call: user functions shadow built-ins. For built-ins
    /// the argument types are inferred first, then the best-matching overload
    /// is selected by (arg-count, arg-types).
    /// </summary>
    private static (Expr, List<string>) InferFnCall(Expr.FnCall call,
        Dictionary<string, VType> env,
        Dictionary<string, (IReadOnlyList<Param> ps, VType ret)> funcs,
        List<string> errors)
    {
        // 1. User-defined functions take priority (so users can shadow built-ins)
        if (funcs.TryGetValue(call.Name, out var sig))
        {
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
        }

        // 2. Built-in functions (matched by arg count + types)
        if (BuiltIns.TryGetValue(call.Name, out var overloads))
        {
            var argExprs = new List<Expr>();
            foreach (var a in call.Args)
            {
                var (at, ae) = Infer(a, env, funcs);
                errors.AddRange(ae);
                argExprs.Add(at);
            }

            var argTypes = argExprs.Select(a => a.Type).ToList();
            var match = overloads.FirstOrDefault(o =>
                o.Params.Count == argTypes.Count &&
                o.Params.Zip(argTypes, (p, t) => p.Type == t).All(x => x));

            if (match is not null)
                return (call with { Args = argExprs, Type = match.Return }, errors);

            errors.Add($"No overload of '{call.Name}' matches ({string.Join(", ", argTypes)})");
            return (call with { Args = argExprs, Type = VType.Unknown }, errors);
        }

        errors.Add($"Unknown function '{call.Name}'");
        return (call, errors);
    }

    private static VType VTypeFromLen(int n) => n switch
    {
        1 => VType.Float,
        2 => VType.Vec2,
        3 => VType.Vec3,
        4 => VType.Vec4,
        _ => VType.Unknown,
    };

    /// <summary>
    /// Infer types for each child in a UI container, threading errors
    /// through. The children list is rebuilt with typed nodes.
    /// </summary>
    private static (IReadOnlyList<Expr>, List<string>) InferChildren(
        IReadOnlyList<Expr> children,
        Dictionary<string, VType> env,
        Dictionary<string, (IReadOnlyList<Param> ps, VType ret)> funcs)
    {
        var errors = new List<string>();
        var typed = new List<Expr>();
        foreach (var c in children)
        {
            var (tc, te) = Infer(c, env, funcs);
            errors.AddRange(te);
            typed.Add(tc);
        }
        return (typed, errors);
    }
}
