namespace Valoric.Core.Compiler;

/// <summary>
/// A code-generation backend. Every emitter takes a fully-typed
/// <see cref="Ast.Program"/> and lowers it to a target language string.
/// Adding a new target (React, SwiftUI, Flutter…) means implementing
/// this interface — the lex/parse/type-check pipeline is shared.
/// </summary>
public interface IEmitter
{
    /// <summary>The human-readable name of this backend ("WGSL", "React + CSS", …).</summary>
    string TargetName { get; }

    /// <summary>
    /// Lower a typed program to the target language. Callers guarantee the
    /// program type-checked cleanly; emitters may throw if they encounter
    /// nodes they don't support (e.g. a UI node in the WGSL backend).
    /// </summary>
    string Emit(Ast.Program program);
}
