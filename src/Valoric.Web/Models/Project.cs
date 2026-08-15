namespace Valoric.Web.Models;

/// <summary>
/// A saved Valoric project. One project = one program, which is either
/// a shader (compiles to WGSL) or a UI layout (compiles to React + HTML).
/// Persisted to localStorage in the browser, so a user can build up
/// a library of hundreds of projects without a server.
/// </summary>
public sealed record Project(
    string Id,
    string Name,
    string Source,
    DateTimeOffset Created,
    DateTimeOffset Modified,
    string Kind = "shader"
)
{
    /// <summary>
    /// The built-in starter templates. These are the "greenfield" path:
    /// a user who opens the workspace without an existing shader picks
    /// one of these instead of staring at an empty editor.
    /// </summary>
    public static IReadOnlyList<Project> Templates { get; } =
        new List<Project>
        {
            new("tpl-gradient", "Gradient",
                "main { uv.x + uv.y }",
                DateTimeOffset.MinValue, DateTimeOffset.MinValue),

            new("tpl-radial", "Radial",
                "main { length(uv - vec2(0.5, 0.5)) }",
                DateTimeOffset.MinValue, DateTimeOffset.MinValue),

            new("tpl-checker", "Checkerboard",
                """
main {
  let cx = floor(uv.x * 8.0);
  let cy = floor(uv.y * 8.0);
  let i = cx + cy;
  let m = i - floor(i * 0.5) * 2.0;
  m
}
""",
                DateTimeOffset.MinValue, DateTimeOffset.MinValue),

            new("tpl-waves", "Waves",
                "main { sin(uv.x * 12.0) * cos(uv.y * 12.0) * 0.5 + 0.5 }",
                DateTimeOffset.MinValue, DateTimeOffset.MinValue),

            new("tpl-rings", "Rings",
                """
main {
  let d = length(uv - vec2(0.5, 0.5));
  sin(d * 40.0) * 0.5 + 0.5
}
""",
                DateTimeOffset.MinValue, DateTimeOffset.MinValue),

            new("tpl-plasma", "Plasma",
                """
main {
  let v1 = sin(uv.x * 10.0);
  let v2 = sin(uv.y * 10.0);
  let v3 = sin((uv.x + uv.y) * 10.0);
  let v4 = sin(length(uv - vec2(0.5, 0.5)) * 20.0);
  (v1 + v2 + v3 + v4) * 0.25 + 0.5
}
""",
                DateTimeOffset.MinValue, DateTimeOffset.MinValue),

            new("tpl-dotgrid", "Dot Grid",
                """
fn grid(p: vec2) -> float {
  let c = p - floor(p);
  let d = length(c - vec2(0.5, 0.5));
  1.0 - smoothstep(0.3, 0.35, d)
}
main { grid(uv * 6.0) }
""",
                DateTimeOffset.MinValue, DateTimeOffset.MinValue),

            new("tpl-blend", "Smooth blend",
                """
main {
  let t = clamp(uv.x, 0.0, 1.0);
  mix(vec3(0.1, 0.3, 0.8), vec3(0.9, 0.4, 0.2), t).xy
}
""",
                DateTimeOffset.MinValue, DateTimeOffset.MinValue),

            new("tpl-distance", "Distance field",
                """
main {
  let a = distance(uv, vec2(0.3, 0.3));
  let b = distance(uv, vec2(0.7, 0.7));
  min(a, b)
}
""",
                DateTimeOffset.MinValue, DateTimeOffset.MinValue),

            // ── UI templates (Kind = "ui") ───────────────────────────────
            new("tpl-ui-card", "Card",
                """
column(padding: 24, gap: 12, background: "#ffffff", radius: 12) {
  box(width: 280, height: 160, background: "#3b82f6", radius: 8) {}
  text("Card title", size: 18, weight: bold, color: "#1e293b")
  text("A short description of this card.", size: 14, color: "#64748b")
}
""",
                DateTimeOffset.MinValue, DateTimeOffset.MinValue, "ui"),

            new("tpl-ui-hero", "Hero section",
                """
column(padding: 48, gap: 16, align: center, background: "#0f172a") {
  text("Build interfaces at the speed of thought", size: 36, weight: bold, color: "#ffffff")
  text("A visual language that compiles to production React + HTML.", size: 18, color: "#94a3b8")
  row(gap: 12) {
    box(width: 120, height: 44, background: "#3b82f6", radius: 8) {
      text("Get started", size: 14, weight: bold, color: "#ffffff")
    }
    box(width: 120, height: 44, background: "#1e293b", radius: 8) {
      text("Learn more", size: 14, color: "#ffffff")
    }
  }
}
""",
                DateTimeOffset.MinValue, DateTimeOffset.MinValue, "ui"),

            new("tpl-ui-profile", "Profile card",
                """
column(padding: 24, gap: 16, align: center, background: "#f8fafc", radius: 16) {
  box(width: 80, height: 80, background: "#8b5cf6", radius: 40) {}
  text("Ada Lovelace", size: 20, weight: bold, color: "#1e293b")
  text("Mathematician & writer", size: 14, color: "#64748b")
  row(gap: 24) {
    column(align: center) {
      text("100", size: 18, weight: bold, color: "#1e293b")
      text("Projects", size: 12, color: "#94a3b8")
    }
    column(align: center) {
      text("1.2k", size: 18, weight: bold, color: "#1e293b")
      text("Followers", size: 12, color: "#94a3b8")
    }
  }
}
""",
                DateTimeOffset.MinValue, DateTimeOffset.MinValue, "ui"),
        };

    public Project WithSource(string newSource) =>
        this with { Source = newSource, Modified = DateTimeOffset.UtcNow };

    /// <summary>Templates matching a given kind (<c>"shader"</c> or <c>"ui"</c>).</summary>
    public static IReadOnlyList<Project> TemplatesFor(string kind) =>
        Templates.Where(t => t.Kind == kind).ToList();
}
