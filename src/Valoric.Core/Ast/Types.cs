namespace Valoric.Core.Ast;

/// <summary>
/// Value types in Valoric Lang. The compiler is a pure function over these
/// immutable records — no mutation anywhere in the pipeline, so the same Core
/// runs identically under Blazor WASM and Silk.NET native.
/// </summary>
public enum VType
{
    Unknown,
    Float,
    Vec2,
    Vec3,
    Vec4,
    Void,
}

public static class VTypeExtensions
{
    public static string ToWgsl(this VType t) => t switch
    {
        VType.Float => "f32",
        VType.Vec2 => "vec2f",
        VType.Vec3 => "vec3f",
        VType.Vec4 => "vec4f",
        VType.Void => "void",
        _ => throw new ArgumentOutOfRangeException(nameof(t), t, null),
    };
}
