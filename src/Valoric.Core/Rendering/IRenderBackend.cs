namespace Valoric.Core.Rendering;

/// <summary>
/// Abstraction over "take this WGSL and draw a frame." Two implementations
/// exist: <c>Valoric.Web</c> runs it in the browser via JS-interop WebGPU
/// (navigator.gpu), and <c>Valoric.Rendering</c> runs it natively via Silk.NET
/// (wgpu-native -> Metal). The compiler core produces WGSL and calls this —
/// it never knows which backend is live, so the same compile output runs on
/// both web and desktop.
/// </summary>
public interface IRenderBackend
{
    /// <summary>True if the current environment actually has a GPU device.</summary>
    bool IsSupported { get; }

    /// <summary>Compile WGSL into a render pipeline.</summary>
    void SetShader(string wgsl);

    /// <summary>Draw one frame with the current shader.</summary>
    void Render();
}
