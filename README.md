# Valoric

.NET 10 Blazor hybrid — SSR + WebAssembly. WebGPU renderer via JS interop (maps to Metal on iOS Safari).

## Runtime

.NET 10.0 SDK (`10.0.x`). [Install →](https://dotnet.microsoft.com/download/dotnet/10.0)

## Dev

```bash
# restore packages (first time or after changing deps)
dotnet restore

# run dev server with hot reload
dotnet watch run --project src/Valoric.Web

# run without watch
dotnet run --project src/Valoric.Web
```

Dev server: `http://localhost:5131` (HTTP) · `https://localhost:7193` (HTTPS)

## Build & Test

```bash
# build (Debug)
dotnet build

# build Release
dotnet build --configuration Release

# run all tests
dotnet test

# run tests for a single project
dotnet test tests/Valoric.Core.Tests
```

## Publish

```bash
# publish web app → ./publish
dotnet publish src/Valoric.Web/Valoric.Web.csproj -c Release -o ./publish

# run published app
dotnet ./publish/Valoric.Web.dll
```

## Architecture

```
[Valoric Lang source] → Lexer → Parser → Type-check → AST (IR)
                                                      ├─ WgslEmitter  → WGSL shader
                                                      └─ ReactHtmlEmitter → React + HTML
```

One shared front-end (lex/parse/type-check) feeds multiple emitters via the
`IEmitter` interface. Adding a new target (SwiftUI, Flutter, Tailwind…) is a
new `IEmitter` implementation.

## Projects

| Project | What |
|---|---|
| `Valoric.Core` | Lexer, parser, AST, type-check, `IEmitter` + WGSL/React emitters |
| `Valoric.Rendering` | `IRenderBackend` abstraction |
| `Valoric.Web` | Blazor hybrid (SSR + WASM), WebGPU bridge, workspace UI |
| `Valoric.Core.Tests` | xunit — lexer, parser, type-check, both emitters |

## Targets

| Target | Emitter | What you write | Output |
|---|---|---|---|
| **Shader** | `WgslEmitter` | `main { uv.x + uv.y }` | WGSL fragment shader → WebGPU |
| **UI** | `ReactHtmlEmitter` | `main { box(width: 200) { text("Hi") } }` | Semantic HTML + inline CSS |

## CI

GitHub Actions (`.github/workflows/ci.yml`): restore → build Release → test → publish → GitHub Release. Uses GitVersion (conventional commits → semver).

## iOS

No native shell yet. The web app runs on iOS Safari — WebGPU there maps to Metal. A Blazor Hybrid / MAUI iOS shell would wrap the same `Valoric.Web` without a second renderer.
