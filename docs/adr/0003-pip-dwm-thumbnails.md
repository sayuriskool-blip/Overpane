# 0003 — PiP rendering via DWM thumbnails

- **Status:** Accepted
- **Date:** 2026-11-02
- **Requirements:** PIP-002, PIP-013, PIP-037, CROP-005

## Context
PiP must show a live view of another process's window. The view is scaled, and may be cropped. It must be cheap enough to run several at once, and it must work for GPU-rendered apps such as Chromium, games and UWP apps.

## Decision
Use **DWM thumbnails**.

- `DwmRegisterThumbnail(pipHwnd, targetHwnd)` connects the source window to the PiP window.
- `DwmUpdateThumbnailProperties` sets:
  - `rcSource`: the crop region, in source-window coordinates;
  - `rcDestination`;
  - `opacity`;
  - `fSourceClientAreaOnly = false`.
- The compositor scales the live surface itself, so there is no CPU cost.
- The reference uses the same mechanism; its release notes mention a "DwmRegisterThumbnail exception".

A **second thumbnail** is registered into the popup windows for three cases: the static snapshot (live preview off), the hover preview, and read mode. Taskbar previews use iconic bitmaps captured via WGC (SPIKE-05).

## Alternatives considered
- **WGC capture plus our own rendering:** flexible, but it costs a GPU/CPU copy every frame. It also shows a yellow capture border on Windows 10, and some packaging modes prompt for capture permission.
- **PrintWindow / BitBlt:** not live for GPU-rendered apps, and expensive.

## Consequences
- A thumbnail only renders while its source is not minimized. Hiding the original window therefore needs a different mechanism (SPIKE-01).
- The thumbnail is always drawn on top of the destination window's client content. The PiP title bar must sit outside `rcDestination`.
- Thumbnails give no access to pixels. Features that need pixels use WGC separately: auto-move detection, crop-region edge analysis, and taskbar iconic bitmaps.
