using Valoric.Core.Ast;
using Valoric.Core.Lexing;
using Valoric.Core.Parsing;

namespace Valoric.Core.Compiler;

/// <summary>
/// Single entry point for the whole pipeline: source → tokens → AST → typed AST
/// → WGSL. Pure and allocation-light, so it runs identically in the browser
/// (Blazor WASM) and on the desktop (Silk.NET).
/// </summary>
public sealed class ValoricCompiler
{
    public record CompileResult(
        bool Ok,
        Program? Program,
        string? Wgsl,
        IReadOnlyList<string> Errors
    );

    public CompileResult Compile(string source)
    {
        var errors = new List<string>();

        // 1. lex
        IReadOnlyList<Token> tokens;
        try { tokens = Lexer.Scan(source); }
        catch (LexException ex) { return new CompileResult(false, null, null, new[] { ex.Message }); }

        // 2. parse
        Program program;
        try { program = Parser.Parse(tokens); }
        catch (ParseException ex) { return new CompileResult(false, null, null, new[] { ex.Message }); }

        // 3. type-check
        var tc = TypeCheck.Run(program);
        errors.AddRange(tc.Errors);
        if (!tc.Ok)
            return new CompileResult(false, program, null, errors);

        // 4. emit WGSL
        try
        {
            var wgsl = WgslEmitter.Emit(program);
            return new CompileResult(true, program, wgsl, errors);
        }
        catch (Exception ex)
        {
            errors.Add(ex.Message);
            return new CompileResult(false, program, null, errors);
        }
    }
}
