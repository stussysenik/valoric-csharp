using System.Text;
using Valoric.Core.Ast;

namespace Valoric.Core.Compiler;

/// <summary>
/// Lowers a typed AST to semantic HTML with inline CSS. This is the
/// "visual compiler for production UI" backend: the same IR that the
/// WGSL emitter turns into a fragment shader, this emitter turns into a
/// styled <c>&lt;div&gt;</c> tree.
///
/// <para>
/// Supported UI nodes: <see cref="Expr.Box"/>, <see cref="Expr.Row"/>,
/// <see cref="Expr.Column"/>, <see cref="Expr.Text"/>. Any shader-only node
/// (numbers, math, vector constructors) inside <c>main</c> is an error in
/// this backend — the caller should guide the user toward the Shader target.
/// </para>
/// </summary>
public sealed class ReactHtmlEmitter : IEmitter
{
    /// <summary>Singleton instance — the emitter is stateless.</summary>
    public static ReactHtmlEmitter Instance { get; } = new();

    public string TargetName => "React + HTML";

    public string Emit(Program program)
    {
        var sb = new StringBuilder();
        var main = program.Entry
            ?? throw new InvalidOperationException("Program has no 'main' entry point.");

        EmitNode(main.Body, sb, indent: 0);
        return sb.ToString();
    }

    private static void EmitNode(Expr expr, StringBuilder sb, int indent)
    {
        var pad = new string(' ', indent * 2);
        switch (expr)
        {
            case Expr.Box b:
                var boxStyle = MergeStyle("position: relative;", b.Props);
                sb.AppendLine($$"""<div style="{{boxStyle}}">""");
                foreach (var c in b.Children) EmitNode(c, sb, indent + 1);
                sb.AppendLine($"{pad}</div>");
                break;

            case Expr.Row r:
                var rowStyle = MergeStyle("display: flex; flex-direction: row;", r.Props);
                sb.AppendLine($$"""<div style="{{rowStyle}}">""");
                foreach (var c in r.Children) EmitNode(c, sb, indent + 1);
                sb.AppendLine($"{pad}</div>");
                break;

            case Expr.Column c:
                var colStyle = MergeStyle("display: flex; flex-direction: column;", c.Props);
                sb.AppendLine($$"""<div style="{{colStyle}}">""");
                foreach (var ch in c.Children) EmitNode(ch, sb, indent + 1);
                sb.AppendLine($"{pad}</div>");
                break;

            case Expr.Text t:
                var escaped = EscapeHtml(t.Content);
                var textStyle = InlineStyle(t.Props);
                if (string.IsNullOrEmpty(textStyle))
                    sb.AppendLine($"{pad}<span>{escaped}</span>");
                else
                    sb.AppendLine($"{pad}<span style=\"{textStyle}\">{escaped}</span>");
                break;

            default:
                throw new InvalidOperationException(
                    $"React HTML emitter: cannot emit '{expr.GetType().Name}' — " +
                    $"this node is valid for the Shader target but not for UI. " +
                    $"Switch to the Shader target or wrap this in a text()/box().");
        }
    }

    /// <summary>
    /// Build an inline <c>style</c> attribute from UI properties, merging
    /// them over a base layout rule (e.g. the flex context for row/column).
    /// </summary>
    private static string MergeStyle(string baseStyle, IReadOnlyList<UiProp> props)
    {
        var sb = new StringBuilder(baseStyle.TrimEnd(';', ' '));
        foreach (var prop in props)
            sb.Append($"; {ToCss(prop)}");
        return sb.ToString().TrimEnd(';') + ";";
    }

    private static string InlineStyle(IReadOnlyList<UiProp> props)
    {
        if (props.Count == 0) return "";
        var sb = new StringBuilder();
        foreach (var prop in props)
            sb.Append($" {ToCss(prop)}");
        return sb.ToString().Trim();
    }

    /// <summary>
    /// Map a single Valoric UI property to a CSS declaration.
    /// Unrecognized properties pass through as-is (custom CSS escape hatch).
    /// </summary>
    private static string ToCss(UiProp prop)
    {
        var (name, value) = (prop.Name, prop.Value);
        return name switch
        {
            "width" => $"width: {ToPx(value)};",
            "height" => $"height: {ToPx(value)};",
            "padding" => $"padding: {ToPx(value)};",
            "margin" => $"margin: {ToPx(value)};",
            "gap" => $"gap: {ToPx(value)};",
            "radius" => $"border-radius: {ToPx(value)};",
            "background" or "bg" => $"background-color: {value};",
            "color" => $"color: {value};",
            "size" => $"font-size: {ToPx(value)};",
            "weight" => $"font-weight: {value};",
            "align" => $"text-align: {value};",
            "border" => $"border: {value};",
            // pass-through for any custom CSS property the user writes
            _ => $"{name}: {value};",
        };
    }

    /// <summary>
    /// Append "px" to a bare numeric value; leave strings (hex colors,
    /// keywords, full CSS values) untouched.
    /// </summary>
    private static string ToPx(string value)
    {
        if (double.TryParse(value, out _) && !value.Contains('"'))
            return $"{value}px";
        return value;
    }

    private static string EscapeHtml(string s) =>
        s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
