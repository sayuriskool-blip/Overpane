# 04 — Glass Mode ("Smart Transparency")

Ref: research §4. Glass splits a target's pixels into three layers: **Background**, **Text/Shapes** and **Images**. It renders the window with a separate opacity per layer, so for example the editor background becomes see-through while the text stays crisp. Optionally, what shows through is blurred.

## Activation

| ID | Pri | Requirement |
|---|---|---|
| GLASS-001 | P0 | Toggle with the toolbar **GLASS** button (hidden by default; enable it in Toolbar settings) or the **Toggle Glass** hotkey (unbound by default). |
| GLASS-002 | P0 | Enabling Glass:<br>1. Journal the target state (SHELL-080).<br>2. Create the **glass overlay** for the target.<br>3. Start capture and processing.<br>4. Once the first processed frame is presented, make the target itself **visually invisible but fully interactive** (SPIKE-03).<br>No flash of un-processed content. |
| GLASS-003 | P0 | Disabling Glass, or the target closing, stops processing, restores the target's original layered/alpha state, and destroys the overlay. No orphan frames (ref #257), and no "failed to restore transparency" errors (ref #376). |
| GLASS-004 | P0 | Glass can be active on several windows at once. Each has its own settings instance, initialized from the global defaults. |

## Overlay window

| ID | Pri | Requirement |
|---|---|---|
| GLASS-010 | P0 | The overlay is a per-pixel-alpha, click-through (`WS_EX_LAYERED|WS_EX_TRANSPARENT|WS_EX_NOACTIVATE|WS_EX_TOOLWINDOW`) window. It covers exactly the target's visible bounds (extended frame bounds), is kept **immediately above** the target in z-order, and is excluded from capture (`WDA_EXCLUDEFROMCAPTURE`). |
| GLASS-011 | P0 | It tracks move, resize, minimize/restore, maximize (including maximized offset quirks, ref #256), cloak/uncloak, and DPI changes in lockstep with the target. |
| GLASS-012 | P0 | All input reaches the target natively. Overpane never synthesizes input for Glass. There must be no perceptible added input latency (NFR-005). |
| GLASS-013 | P1 | The AOT border (if any) is above the overlay (AOT-018). PiP of a glass target shows the *un-glassed* source. Documented limitation. |

## Processing pipeline

| ID | Pri | Requirement |
|---|---|---|
| GLASS-020 | P0 | Capture the target with **Windows.Graphics.Capture** (`CreateForWindow`), border and cursor disabled where supported (`IsBorderRequired = false`, `IsCursorCaptureEnabled = false`). Use free-threaded frame pool, BGRA8, D3D11 device shared with processing. |
| GLASS-021 | P0 | Process on the GPU with **Direct3D 11 compute shaders**, in four passes:<br>(1) **luma + local statistics**: luminance, local contrast and variance in a small window;<br>(2) **classification**: background vs. text/shapes vs. images, using the background-color estimate, edge density, color-count/variance, and a texture measure. Images are detected only when *Filter Images* is on;<br>(3) **denoise**: majority filter or morphological cleanup of the class map to remove speckle and keep glyph edges intact;<br>(4) **compose**: output premultiplied BGRA, where each class gets its opacity, text/shapes are recolored **bright on dark** (ref 5.19), and blur is applied if enabled. |
| GLASS-022 | P0 | Fallback when no hardware DX11 device exists: **WARP** device, same shaders. |
| GLASS-023 | P0 | The classification math is also implemented as a **CPU reference** in `Overpane.Core`. It is used in unit tests against golden images, so shader changes can be verified headlessly (NFR-012). |
| GLASS-024 | P0 | Present via a DirectComposition or `UpdateLayeredWindow` path that supports per-pixel alpha without copying through GDI every frame. Mechanism: ADR-0004. |
| GLASS-025 | P0 | Frame pacing: process only when a new frame arrives (WGC is change-driven), capped at the target monitor refresh rate. Coalesce bursts. |

## Smart Transparency popup (settings per window)

| ID | Pri | Requirement |
|---|---|---|
| GLASS-030 | P0 | The GLASS ▾ opens a compact popup titled **Smart Transparency**, attached under the toolbar, with live-updating controls (ref 5.32.0 "applies immediately"):<br>• **Background** opacity slider: 0–100%, default **25%** (= background level 0.75; see research A3);<br>• **Blur** slider: Disabled, 1–10, default **Disabled**;<br>• **Images** opacity slider: 0–100%, default **100%**;<br>• **Text** opacity slider: 0–100%, default **100%** *(reference GIF shows 50%; to be confirmed in visual parity review)*;<br>• **Filter images** checkbox (detect images as a separate layer), default **on**. |
| GLASS-031 | P0 | Global defaults for these values live on the **Glass** settings page. The popup edits the current window's values, and a "Save as default" link writes them to the global defaults. |
| GLASS-032 | P1 | Settings changes apply to the next processed frame, and also force an immediate reprocess of the last frame so static windows update at once. |

## Blur

| ID | Pri | Requirement |
|---|---|---|
| GLASS-040 | P1 | When Blur > 0, what is visible **through** the background layer is blurred. Mechanism (ADR-0004):<br>• preferred: a monitor-region WGC capture beneath the overlay, with the overlay and the target excluded, then a separable Gaussian blur on the GPU (σ = level × 2 DIP), composited as the background-layer fill;<br>• fallback: the system acrylic/blur-behind accent on the overlay, with the level mapped to the tint opacity. |
| GLASS-041 | P1 | Blur off is the default and must cost nothing. No monitor capture runs while blur is Disabled. |

## Resource management

| ID | Pri | Requirement |
|---|---|---|
| GLASS-050 | P0 | Suspend processing while the target is **fully occluded** by other windows (region test using the z-ordered rects of windows above it). Resume on uncover. |
| GLASS-051 | P0 | While the target is **minimized** or **cloaked**, stop capture, release frame-pool and texture buffers, and hide the overlay. Recreate on restore. |
| GLASS-052 | P0 | Correct on mixed-DPI multi-monitor setups (ref #9) and when the target spans monitors. |
| GLASS-053 | P1 | Process isolation: each glass target's capture and processing runs on its own worker thread with its own D3D device context. A GPU device-removed error recovers by recreating the device, without crashing the app. *(The reference uses renderer processes; we start with threads plus device-lost recovery, and revisit if crashes in drivers become an issue. See ADR-0004.)* |

## Acceptance tests

1. VS Code (dark theme) with Glass at defaults: the editor background is see-through (desktop wallpaper visible), code text is fully readable, and typing has no perceptible lag.
2. Word with an image: Images at 100% shows the picture opaque. Filter images off makes the picture follow the background opacity.
3. Sliders update the rendering in real time while dragged.
4. Blur 5: the content behind is blurred. Blur Disabled: no extra GPU work (verify in Task Manager GPU column).
5. Minimize, then restore: no orphan overlay, and rendering resumes. Cover the window completely: GPU use drops to ~0.
6. Move the window across 100%/150% monitors: the overlay stays aligned.
7. Close the target while glass is on: no frame is left behind.
8. Kill Overpane: the watchdog restores the target to fully opaque.
9. GPU device lost (simulate with `dxcap -forcetdr` or a driver restart Win+Ctrl+Shift+B): glass recovers within 2 s.
