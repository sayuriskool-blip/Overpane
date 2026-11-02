# 0002 — .NET 10 + WPF + CsWin32 stack

- **Status:** Accepted
- **Date:** 2026-11-02
- **Requirements:** NFR-002, NFR-003, NFR-012, SHELL-070

## Context
The product is a Windows-only utility. It manipulates other processes' windows, draws overlays, renders DWM thumbnails, and runs GPU image processing. The reference app is written in C#, with its glass algorithm in C++. We must support x64 and ARM64 on Windows 10 2004 and later.

## Decision
- **C# on .NET 10.**
  - .NET 10 is LTS, supported until November 2028.
  - Framework-dependent at first; self-contained single-file for releases.
  - TFM `net10.0-windows10.0.22621.0`, for the WinRT projections (Windows.Graphics.Capture).
  - `SupportedOSPlatformVersion` 10.0.19041.0.
- **WPF for all regular UI.** It is mature and handles DPI well, and Fluent styling is possible through resources.
- **Raw Win32 layered windows for the overlays** that track other windows at high frequency (borders, glass overlay). This keeps WPF layout and render latency out of the hot path.
- **CsWin32 for P/Invoke.** It generates correct, blittable signatures from Windows metadata, so we avoid hand-written interop bugs.
- **Vortice.Windows** (Direct3D11, DXGI, D3DCompiler) for GPU work, starting in M4.
- **H.NotifyIcon.Wpf** for the tray icon.
- **xUnit v3** for tests. Logic that can be pure goes into `Overpane.Core` (`net10.0`) so it can be tested anywhere.
- **Build hygiene:** central package management (`Directory.Packages.props`), nullable reference types enabled, warnings treated as errors.

## Alternatives considered
- **C++/Win32:** maximum control, but slower UI development and more room for bugs. The hot paths (DWM thumbnails, GPU compute) run in the OS or on the GPU regardless of language.
- **WinUI 3:** looks modern, but tool windows and overlays are awkward, and its control over the tray, DPI and z-order is weaker.
- **Rust:** works well with Win32, but its UI options are weaker.

## Consequences
- Building requires the .NET 10 SDK. The Windows SDK targeting pack is restored automatically.
- WPF windows work for the PiP view, because the DWM thumbnail is drawn over the HWND's client area. Overlays must not use WPF.
- ARM64 builds come from the same code (`-r win-arm64`).
