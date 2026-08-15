using Valoric.Core.Ast;
using Valoric.Core.Lexing;
using Valoric.Core.Parsing;

namespace Valoric.Core.Compiler;

/// <summary>
/// Single entry point for the whole pipeline: source → tokens → AST → typed AST
/// → target language. Pure and allocation-light, so it runs identically in the
/// browser (Blazor WASM) and on the desktop (Silk.NET).
///
/// The emitter is pluggable — pass <see cref="WgslEmitter.Instance"/> for
/// shader output or <see cref="ReactHtmlEmitter.Instance"/> for UI output.
/// </summary>
public sealed class ValoricCompiler
{
    public record CompileResult(
        bool Ok,
        Program? Program,
        string? Output,
        string TargetName,
        IReadOnlyList<string> Errors
    );

    private readonly IEmitter _emitter;

    /// <summary>Create a compiler backed by the given emitter.</summary>
    public ValoricCompiler(IEmitter? emitter = null)
    {
        _emitter = emitter ?? WgslEmitter.Instance;
    }

    public CompileResult Compile(string source)
    {
        var errors = new List<string>();

        // 1. lex
        IReadOnlyList<Token> tokens;
        try { tokens = Lexer.Scan(source); }
        catch (LexException ex) { return new CompileResult(false, null, null, _emitter.TargetName, new[] { ex.Message }); }

        // 2. parse
        Program program;
        try { program = Parser.Parse(tokens); }
        catch (ParseException ex) { return new CompileResult(false, null, null, _emitter.TargetName, new[] { ex.Message }); }

        // 3. type-check
        var tc = TypeCheck.Run(program);
        errors.AddRange(tc.Errors);
        if (!tc.Ok)
            return new CompileResult(false, program, null, _emitter.TargetName, errors);

        // 4. emit — pass the *typed* program so the emitter knows
        // the shape of `main`'s return value.
        try
        {
            var typedProgram = new Program(tc.TypedExprs);
            var output = _emitter.Emit(typedProgram);
            return new CompileResult(true, typedProgram, output, _emitter.TargetName, errors);
        }
        catch (Exception ex)
        {
            errors.Add(ex.Message);
            return new CompileResult(false, program, null, _emitter.TargetName, errors);
        }
    }
}
