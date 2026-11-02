# 0004 — Glass Mode pipeline: WGC → D3D11 compute → layered overlay

- **Status:** Proposed (finalize after SPIKE-03 and SPIKE-04)
- **Date:** 2026-11-02
- **Requirements:** GLASS-002, GLASS-010…025, GLASS-040, GLASS-050…053

## Context
Glass must process another window's content pixel by pixel, in real time. The reference moved from CUDA to a four-pass DirectX 11 compute pipeline in 5.32. It shows the result in an overlay "frame" window above the target, and makes the target itself transparent.

## Decision
1. **Capture.** Capture the target window with Windows.Graphics.Capture: a `GraphicsCaptureItem` created via `IGraphicsCaptureItemInterop::CreateForWindow`. Use a free-threaded frame pool on a shared D3D11 device, with the cursor and border disabled.
2. **Process.** Run four HLSL compute passes. Shaders are compiled at startup through Vortice.D3DCompiler (fxc/dxc) and cached.
   - *stats*: luma, local contrast, variance.
   - *classify*: a label map of background / text / image. Images are detected only when Filter Images is on.
   - *denoise*: majority or morphological cleanup of the labels.
   - *compose*: per-class alpha, text recolored to bright-on-dark, optional blur fill.
   - The same math is mirrored as a CPU reference in `Overpane.Core/Glass`, so tests can check it.
3. **Present.** Show the result in a per-pixel-alpha overlay window above the target.
   - Preferred: a **DirectComposition** visual with a premultiplied-alpha swap chain (`CreateSwapChainForComposition`). This is zero-copy.
   - Fallback: `UpdateLayeredWindow` from a mapped staging texture.
4. **Target visibility.** After the first frame is presented, make the target a layered window with alpha ≈ 1/255. It should then still be captured and still receive mouse input (to be confirmed by SPIKE-03).
5. **Blur.** Capture the monitor region behind the window and blur it on the GPU with a Gaussian blur. Fallback: an acrylic accent on the overlay (SPIKE-04).
6. **Isolation.** One worker thread and one device context per target, with recovery from device-lost errors. Separate renderer *processes* (as the reference uses) are deferred unless driver crashes show they are needed.

## Alternatives considered
- **Magnification API** (`MagSetImageScalingCallback`): deprecated, CPU-only, and cannot classify pixels.
- **Desktop Duplication:** captures the composed desktop, which includes our overlay and the transparent target. That is the wrong input.
- **CUDA/OpenCL:** vendor-specific. The reference dropped CUDA for this reason.

## Consequences
- Requires an OS that supports WGC: Windows 10 1903 or later. Borderless capture needs Windows 11, or Windows 10 2104 or later.
- On Windows 10, a yellow capture border may appear when `IsBorderRequired` cannot be set. We document this, and request capture-without-border access where it is available.
