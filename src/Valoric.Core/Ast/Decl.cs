namespace Valoric.Core.Ast;

/// <summary>
/// Top-level declarations. A program is a list of functions plus a required
/// <c>main(uv: Vec2) -> Vec4</c> entry that the render backends call per pixel.
/// </summary>
public record Param(string Name, VType Type);

/// <summary>
/// A single UI property assignment, e.g. <c>width: 200</c> or
/// <c>background: "#3b82f6"</c>. The value is stored as a raw string and
/// interpreted by the emitter (number, color, enum, …).
/// </summary>
public record UiProp(string Name, string Value);

public abstract record Decl
{
    public record Func(
        string Name,
        IReadOnlyList<Param> Params,
        VType ReturnType,
        Expr Body
    ) : Decl;

    /// <summary>The shader entry point. Exactly one required per program.</summary>
    public record Main(Expr Body) : Decl;
}

public record Program(IReadOnlyList<Decl> Decls)
{
    public Decl.Main? Entry =>
        Decls.OfType<Decl.Main>().FirstOrDefault();
}
