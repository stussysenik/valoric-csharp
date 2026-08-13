namespace Valoric.Core.Ast;

/// <summary>
/// Top-level declarations. A program is a list of functions plus a required
/// <c>main(uv: Vec2) -> Vec4</c> entry that the render backends call per pixel.
/// </summary>
public record Param(string Name, VType Type);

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
