# valoric-csharp

Blazor on .NET 10 compiles Valoric source into WGSL shaders and semantic HTML.

**Reviewed 2026-11-27** · 2026-08-13 → 2026-08-15 · 13 commits

- **What it is** — Lexer, parser, type checker, and two emitters split across three projects
- **Focus** — Shares one front end between a GPU shader path and a UI markup path
- **Learning outcome** — Run the workspace on SSR or WebAssembly and switch targets from the gallery
- **Innovation** — `IEmitter` adds a target without touching lexing, parsing, or type checking
- **Build** — 2 days, 13 commits

## Screenshots / evidence

`dotnet test --nologo`, run 2026-11-27:

```
Passed!  - Failed:     0, Passed:    79, Skipped:     0, Total:    79, Duration: 45 ms - Valoric.Core.Tests.dll (net10.0)
```

## Run

```bash
dotnet restore
dotnet watch run --project src/Valoric.Web
dotnet run --project src/Valoric.Web
dotnet build
dotnet test
dotnet test tests/Valoric.Core.Tests
dotnet publish src/Valoric.Web/Valoric.Web.csproj -c Release -o ./publish
dotnet ./publish/Valoric.Web.dll
```

## Details

- WebGPU reaches Metal through JS interop on iOS Safari, and GitVersion turns commits into releases
