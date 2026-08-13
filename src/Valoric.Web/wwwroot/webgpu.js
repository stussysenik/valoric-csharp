// Valoric WebGPU browser backend.
// Takes WGSL produced by Valoric.Core and renders it to a <canvas> via the
// navigator.gpu WebGPU API. On macOS the browser maps these calls to Metal.
//
// ES module. Valoric.Web imports it and calls create(canvas):
//   const ctx = await import('./webgpu.js').then(m => m.create(canvas));
//   ctx.setShader(wgsl);   // compile WGSL into a render pipeline
//   ctx.render();          // draw one frame (fullscreen triangle)
export async function create(canvas) {
    if (!navigator.gpu) {
        throw new Error('WebGPU is not supported in this browser.');
    }
    const adapter = await navigator.gpu.requestAdapter();
    if (!adapter) {
        throw new Error('No GPU adapter found.');
    }
    const device = await adapter.requestDevice();
    const context = canvas.getContext('webgpu');
    const format = navigator.gpu.getPreferredCanvasFormat();
    context.configure({ device, format, alphaMode: 'premultiplied' });

    // Fullscreen-triangle vertex shader. The fragment shader comes from the
    // compiler; we just pass clip-space position through to it.
    const vertexWgsl = /* wgsl */`
        @vertex
        fn vs_main(@builtin(vertex_index) vid: u32) -> @builtin(position) vec4f {
            var pos = array<vec2f, 3>(
                vec2f(-1.0, -1.0),
                vec2f( 3.0, -1.0),
                vec2f(-1.0,  3.0),
            );
            return vec4f(pos[vid], 0.0, 1.0);
        }
    `;
    const vsModule = device.createShaderModule({ code: vertexWgsl });

    let pipeline = null;

    function buildPipeline(code) {
        const fsModule = device.createShaderModule({ code });
        pipeline = device.createRenderPipeline({
            layout: 'auto',
            vertex: { module: vsModule, entryPoint: 'vs_main' },
            fragment: { module: fsModule, entryPoint: 'main', targets: [{ format }] },
            primitive: { topology: 'triangle-list' },
        });
    }

    return {
        setShader(code) { buildPipeline(code); },
        render() {
            if (!pipeline) { console.warn('No shader set'); return; }
            const enc = device.createCommandEncoder();
            const pass = enc.beginRenderPass({
                colorAttachments: [{
                    view: context.getCurrentTexture().createView(),
                    clearValue: [0, 0, 0, 1],
                    loadOp: 'clear',
                    storeOp: 'store',
                }],
            });
            pass.setPipeline(pipeline);
            pass.draw(3);
            pass.end();
            device.queue.submit([enc.finish()]);
        },
    };
}
