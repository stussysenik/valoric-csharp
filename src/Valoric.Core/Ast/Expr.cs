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
