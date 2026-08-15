using Valoric.Core.Ast;
using Valoric.Core.Lexing;

namespace Valoric.Core.Parsing;

/// <summary>
/// Recursive-descent parser for Valoric Lang. Grammar (whitespace-insensitive):
///
///   program   := decl*
///   decl      := funcDecl | mainDecl
///   funcDecl  := 'fn' IDENT '(' params? ')' ('->' type)? '{' expr '}'
///   mainDecl  := 'main' '{' expr '}'
///   params    := param (',' param)*
///   param     := IDENT ':' type
///   type      := 'float' | 'vec2' | 'vec3' | 'vec4'
///   expr      := let | add
///   let       := 'let' IDENT '=' expr ';' expr
///   add       := mul (('+' | '-') mul)*
///   mul       := unary (('*' | '/') unary)*
///   unary     := '-'? call
///   call      := atom ('(' args? ')')* ('.' IDENT)?
///   atom      := NUMBER | IDENT | '(' expr ')'
/// </summary>
public static class Parser
{
    public static Program Parse(IReadOnlyList<Token> tokens)
    {
        var p = new ParserState(tokens);
        var decls = new List<Decl>();
        while (!p.IsEof)
            decls.Add(p.ParseDecl());
        return new Program(decls);
    }

    private sealed class ParserState
    {
        private readonly IReadOnlyList<Token> _t;
        private int _i;
        public ParserState(IReadOnlyList<Token> t) => _t = t;
        public Token Peek => _t[_i];
        public Token Prev => _t[Math.Max(0, _i - 1)];
        public bool IsEof => Peek.Type == TokenType.Eof;
        public Token Advance() { var t = Peek; if (!IsEof) _i++; return t; }

        public bool Check(TokenType type, string? lexeme = null) =>
            Peek.Type == type && (lexeme == null || Peek.Lexeme == lexeme);

        public Token Expect(TokenType type, string? lexeme = null)
        {
            if (!Check(type, lexeme))
                throw new ParseException(
                    $"Expected {(lexeme ?? type.ToString().ToLower())} but got '{Peek.Lexeme}'",
                    Peek);
            return Advance();
        }

        public bool Match(string lexeme)
        {
            if (Check(TokenType.Symbol, lexeme) || Check(TokenType.Keyword, lexeme))
            { Advance(); return true; }
            return false;
        }
    }

    private static Decl ParseDecl(this ParserState p)
    {
        if (p.Check(TokenType.Keyword, "fn"))
        {
            p.Advance();
            var name = p.Expect(TokenType.Identifier).Lexeme;
            p.Expect(TokenType.Symbol, "(");
            var ps = p.ParseParams();
            p.Expect(TokenType.Symbol, ")");
            VType ret = VType.Void;
            if (p.Match("->")) ret = p.ParseType();
            p.Expect(TokenType.Symbol, "{");
            var body = p.ParseExpr();
            p.Expect(TokenType.Symbol, "}");
            return new Decl.Func(name, ps, ret, body);
        }

        if (p.Check(TokenType.Keyword, "main"))
        {
            p.Advance();
            p.Expect(TokenType.Symbol, "{");
            var body = p.ParseExpr();
            p.Expect(TokenType.Symbol, "}");
            return new Decl.Main(body);
        }

        throw new ParseException($"Expected 'fn' or 'main', got '{p.Peek.Lexeme}'", p.Peek);
    }

    private static IReadOnlyList<Param> ParseParams(this ParserState p)
    {
        var ps = new List<Param>();
        if (p.Check(TokenType.Symbol, ")")) return ps;
        ps.Add(p.ParseParam());
        while (p.Match(",")) ps.Add(p.ParseParam());
        return ps;
    }

    private static Param ParseParam(this ParserState p)
    {
        var name = p.Expect(TokenType.Identifier).Lexeme;
        p.Expect(TokenType.Symbol, ":");
        var type = p.ParseType();
        return new Param(name, type);
    }

    private static VType ParseType(this ParserState p) =>
        p.Expect(TokenType.Keyword).Lexeme switch
        {
            "float" => VType.Float,
            "vec2" => VType.Vec2,
            "vec3" => VType.Vec3,
            "vec4" => VType.Vec4,
            var t => throw new ParseException($"Unknown type '{t}'", p.Prev),
        };

    // ---- expressions ----

    private static Expr ParseExpr(this ParserState p) => p.ParseLet();

    private static Expr ParseLet(this ParserState p)
    {
        if (p.Check(TokenType.Keyword, "let"))
        {
            p.Advance();
            var name = p.Expect(TokenType.Identifier).Lexeme;
            p.Expect(TokenType.Symbol, "=");
            var value = p.ParseAdd();
            p.Expect(TokenType.Symbol, ";");
            var body = p.ParseExpr();
            return new Expr.Let(name, value, body);
        }
        return p.ParseAdd();
    }

    private static Expr ParseAdd(this ParserState p)
    {
        var left = p.ParseMul();
        while (p.Match("+") || p.Match("-"))
        {
            var op = p.Prev.Lexeme == "+" ? BinOp.Add : BinOp.Sub;
            var right = p.ParseMul();
            left = new Expr.Binary(left, op, right);
        }
        return left;
    }

    private static Expr ParseMul(this ParserState p)
    {
        var left = p.ParseUnary();
        while (p.Match("*") || p.Match("/"))
        {
            var op = p.Prev.Lexeme == "*" ? BinOp.Mul : BinOp.Div;
            var right = p.ParseUnary();
            left = new Expr.Binary(left, op, right);
        }
        return left;
    }

    private static Expr ParseUnary(this ParserState p)
    {
        if (p.Match("-"))
            return new Expr.Binary(new Expr.Number(0), BinOp.Sub, p.ParseCall());
        return p.ParseCall();
    }

    private static Expr ParseCall(this ParserState p)
    {
        var expr = p.ParseAtom();

        while (true)
        {
            if (p.Match("("))
            {
                var args = new List<Expr>();
                if (!p.Check(TokenType.Symbol, ")"))
                {
                    args.Add(p.ParseAdd());
                    while (p.Match(",")) args.Add(p.ParseAdd());
                }
                p.Expect(TokenType.Symbol, ")");
                var fn = expr as Expr.Variable
                    ?? throw new ParseException("Can only call named functions", p.Prev);
                expr = new Expr.FnCall(fn.Name, args);
            }
            else if (p.Match("."))
            {
                var fields = p.Expect(TokenType.Identifier).Lexeme;
                // allow chained swizzles like .xy by re-reading while next is ident-ish
                expr = new Expr.FieldAccess(expr, fields);
            }
            else break;
        }
        return expr;
    }

    private static Expr ParseAtom(this ParserState p)
    {
        if (p.Match("("))
        {
            var e = p.ParseAdd();
            p.Expect(TokenType.Symbol, ")");
            return e;
        }

        // ── UI layout nodes ──────────────────────────────────────────────
        // box/row/column become <div> trees; text becomes a leaf. These are
        // valid atoms so they nest inside let-bindings and function bodies.
        if (p.Check(TokenType.Keyword, "box"))
            return p.ParseUiContainer("box");
        if (p.Check(TokenType.Keyword, "row"))
            return p.ParseUiContainer("row");
        if (p.Check(TokenType.Keyword, "column"))
            return p.ParseUiContainer("column");
        if (p.Check(TokenType.Keyword, "text"))
            return p.ParseText();

        // Vector constructors: vec2(x, y), vec3(x, y, z), vec4(x, y, z, w)
        if (p.Peek.Type == TokenType.Keyword && p.Peek.Lexeme is "vec2" or "vec3" or "vec4")
        {
            var name = p.Advance().Lexeme;
            p.Expect(TokenType.Symbol, "(");
            var args = new List<Expr>();
            if (!p.Check(TokenType.Symbol, ")"))
            {
                args.Add(p.ParseAdd());
                while (p.Match(",")) args.Add(p.ParseAdd());
            }
            p.Expect(TokenType.Symbol, ")");
            return new Expr.FnCall(name, args);
        }
        if (p.Check(TokenType.Number))
            return new Expr.Number(double.Parse(p.Advance().Lexeme));
        if (p.Check(TokenType.Identifier))
            return new Expr.Variable(p.Advance().Lexeme);
        throw new ParseException($"Unexpected token '{p.Peek.Lexeme}'", p.Peek);
    }

    // ---- UI layout parsing ----

    /// <summary>
    /// Parses <c>box(props) { children }</c>, <c>row(props) { children }</c>,
    /// or <c>column(props) { children }</c>. Children are full expressions
    /// so UI nodes nest arbitrarily deep.
    /// </summary>
    private static Expr ParseUiContainer(this ParserState p, string kind)
    {
        p.Advance(); // consume the keyword
        p.Expect(TokenType.Symbol, "(");
        var props = p.Check(TokenType.Symbol, ")")
            ? new List<UiProp>()
            : p.ParseUiProps();
        p.Expect(TokenType.Symbol, ")");
        p.Expect(TokenType.Symbol, "{");
        var children = new List<Expr>();
        while (!p.Check(TokenType.Symbol, "}") && !p.IsEof)
            children.Add(p.ParseExpr());
        p.Expect(TokenType.Symbol, "}");
        return kind switch
        {
            "box" => new Expr.Box(props, children),
            "row" => new Expr.Row(props, children),
            "column" => new Expr.Column(props, children),
            _ => throw new ParseException($"Unknown UI container '{kind}'", p.Prev),
        };
    }

    /// <summary>Parses <c>text("content", prop: value, …)</c>.</summary>
    private static Expr ParseText(this ParserState p)
    {
        p.Advance(); // consume 'text'
        p.Expect(TokenType.Symbol, "(");
        var content = p.Expect(TokenType.String).Lexeme;
        var props = new List<UiProp>();
        if (p.Match(","))
            props = p.ParseUiProps();
        p.Expect(TokenType.Symbol, ")");
        return new Expr.Text(content, props);
    }

    /// <summary>Parses an optional comma-separated list of <c>name: value</c> properties.</summary>
    private static List<UiProp> ParseUiProps(this ParserState p)
    {
        var props = new List<UiProp> { p.ParseProp() };
        while (p.Match(","))
            props.Add(p.ParseProp());
        return props;
    }

    private static UiProp ParseProp(this ParserState p)
    {
        var name = p.Expect(TokenType.Identifier).Lexeme;
        p.Expect(TokenType.Symbol, ":");
        var value = p.ParsePropValue();
        return new UiProp(name, value);
    }

    /// <summary>
    /// A property value is a number, a string literal, or a bare identifier
    /// (e.g. <c>width: 200</c>, <c>color: "#3b82f6"</c>, <c>align: center</c>).
    /// </summary>
    private static string ParsePropValue(this ParserState p)
    {
        if (p.Check(TokenType.Number))
            return p.Advance().Lexeme;
        if (p.Check(TokenType.String))
            return p.Advance().Lexeme;
        if (p.Check(TokenType.Identifier))
            return p.Advance().Lexeme;
        throw new ParseException(
            $"Expected property value but got '{p.Peek.Lexeme}'", p.Peek);
    }
}

public class ParseException : Exception
{
    public Token Token { get; }
    public ParseException(string message, Token token)
        : base($"{message} (line {token.Line}, col {token.Column})") => Token = token;
}
