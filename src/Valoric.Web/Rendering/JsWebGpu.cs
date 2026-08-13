using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Valoric.Core.Rendering;

namespace Valoric.Web.Rendering;

/// <summary>
/// Browser rendering backend. Bridges .NET to the WebGPU ES module
/// (webgpu.js) via IJSRuntime. On macOS the browser maps these calls down to
/// Metal — this is the "WebGPU to Metal" path the stack promises.
/// </summary>
public sealed class JsWebGpu : IRenderBackend, IAsyncDisposable
{
    private readonly IJSRuntime _js;
    private IJSObjectReference? _ctx;       // the object returned by create()
    private readonly ElementReference _canvas;

    public JsWebGpu(IJSRuntime js, ElementReference canvas)
    {
        _js = js;
        _canvas = canvas;
    }

    public bool IsSupported => true; // the component only mounts this when supported

    public async void SetShader(string wgsl)
    {
        await EnsureCreated();
        await _ctx!.InvokeVoidAsync("setShader", wgsl);
    }

    public async void Render()
    {
        await EnsureCreated();
        await _ctx!.InvokeVoidAsync("render");
    }

    private async Task EnsureCreated()
    {
        if (_ctx is not null) return;
        // import() the ES module, then call its create(canvas) factory
        var module = await _js.InvokeAsync<IJSObjectReference>(
            "import", "./webgpu.js");
        _ctx = await module.InvokeAsync<IJSObjectReference>("create", _canvas);
        await module.DisposeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_ctx is not null) await _ctx.DisposeAsync();
    }
}
