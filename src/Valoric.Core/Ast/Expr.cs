namespace Valoric.Core.Ast;

/// <summary>
/// Immutable expression tree. Every node is a record (structural equality,
/// with-copy semantics). The compiler pipeline threads a VType annotation
/// through via pattern matching — see TypeCheck.cs.
/// </summary>
public abstract record Expr
{
    public VType Type { get; init; } = VType.Unknown;

    public record Number(double Value) : Expr;
    public record Variable(string Name) : Expr;

    public record Binary(Expr Left, BinOp Op, Expr Right) : Expr;

    public record FnCall(string Name, IReadOnlyList<Expr> Args) : Expr;

    public record Let(string Name, Expr Value, Expr Body) : Expr;

    /// <summary>Swizzle / field access: uv.x, color.rgb -> .r .g .b .a .x .y .z .w</summary>
    public record FieldAccess(Expr Target, string Fields) : Expr;

    // ── UI layout nodes ──────────────────────────────────────────────────
    // These describe a tree of styled boxes. The WGSL emitter rejects them;
    // the ReactHtmlEmitter lowers them to JSX-like HTML + CSS.

    /// <summary>
    /// A styled container with zero or more children. Properties are an
    /// ordered list of key/value pairs (the parser preserves source order
    /// so the emitter can emit them deterministically).
    /// </summary>
    public record Box(IReadOnlyList<UiProp> Props, IReadOnlyList<Expr> Children) : Expr;

    /// <summary>A horizontal flex row: <c>row(padding: 8) { … }</c>.</summary>
    public record Row(IReadOnlyList<UiProp> Props, IReadOnlyList<Expr> Children) : Expr;

    /// <summary>A vertical flex column: <c>column(gap: 12) { … }</c>.</summary>
    public record Column(IReadOnlyList<UiProp> Props, IReadOnlyList<Expr> Children) : Expr;

    /// <summary>A leaf text node: <c>("hello", size: 16)</c>.</summary>
    public record Text(string Content, IReadOnlyList<UiProp> Props) : Expr;
}

public enum BinOp
{
    Add, Sub, Mul, Div,
}

public static class BinOpExtensions
{
    public static string ToSymbol(this BinOp op) => op switch
    {
        BinOp.Add => "+",
        BinOp.Sub => "-",
        BinOp.Mul => "*",
        BinOp.Div => "/",
        _ => throw new ArgumentOutOfRangeException(nameof(op), op, null),
    };
}
