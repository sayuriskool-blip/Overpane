# Technical spikes (open platform questions)

Each spike is a **time-boxed experiment** that must be finished before the requirements depending on it are implemented. Record the outcome here and in `docs/agent/KNOWLEDGE.md`. If the outcome changes a design decision, write or update an ADR.

**Status values:** `open` → `in progress` → `resolved: <answer>` (or `blocked`).

Spikes run as small throwaway programs under `spikes/<id>/` on a branch. They are **not** merged into `src/`. Only the findings get merged.

---

## SPIKE-01 — Hide the original window while keeping its DWM thumbnail live
**Blocks:** PIP-004, PIP-020, PIP-021, CROP-007 · **Status:** open

The DWM thumbnail of a **minimized** window is not live, so a PiP target cannot simply be minimized. Candidates, in order of preference:

1. **Layered alpha ≈ 0:** add `WS_EX_LAYERED` and call `SetLayeredWindowAttributes(alpha = 1)`, plus `ITaskbarList::DeleteTab`. Questions:
   - Is the DWM thumbnail drawn at the window's layered alpha (bad), or from the redirection surface (good)?
   - Does a nearly transparent window still intercept clicks? It should, unless `WS_EX_TRANSPARENT` is also set.
   - Do apps that already use `WS_EX_LAYERED` (per-pixel `UpdateLayeredWindow`) break?
2. **Move off-screen**, to a position outside the union of monitor rects, plus `DeleteTab`. Does Chromium's native-window occlusion tracker or Firefox throttle rendering of off-screen windows (#146)? Does Windows "rescue" off-screen windows on display change?
3. **Push to the bottom of the z-order and cover it.** Rejected unless 1 and 2 fail.

**Test matrix:** Chrome and Edge (YouTube playing), Firefox, Notepad, Explorer, Word, Spotify, VLC, a WinUI 3 app, a UWP app (Calculator), a game window (DirectX flip model), an `UpdateLayeredWindow` app.

**Measure:**
- Thumbnail live? (frame diff over 5 s)
- Audio/video continues?
- Taskbar/Alt+Tab hidden?
- Clicks pass to underlying windows?
- Restore is exact?

---

## SPIKE-02 — Interact-mode input routing
**Blocks:** PIP-041…047 · **Status:** open

Release notes imply that the reference **moves the invisible original under the cursor**, so real hardware input lands on it. "The hidden window moved to (0,0) and blocks input" and "moved above the taskbar" both point that way. Hypothesis:

- On each mouse move over the PiP:
  1. Map the PiP point to the source point.
  2. Position the invisible target so that source point lies under the physical cursor (`SetWindowPos` with `SWP_NOACTIVATE|SWP_NOZORDER|SWP_ASYNCWINDOWPOS`).
  3. Make the PiP view **click-through** in the thumbnail area, so the hardware event goes to the target.
  4. On leaving the PiP rect, park the target again (SPIKE-01 hide state).
- Scale problem: the PiP is smaller than the source, so pointer *motion* inside the PiP maps to larger motion in the source. Moving the target every mouse move keeps the mapping exact.

Alternatives to compare:
- (b) `PostMessage` of `WM_MOUSEMOVE`/`WM_*BUTTON*`/`WM_MOUSEWHEEL` to the child under the mapped point. Simple, but Chromium, Office and WPF largely ignore synthetic messages.
- (c) `SendInput` with the cursor temporarily warped. Rejected: it visibly moves the user's cursor.

**Measure:**
- Hover, click, double-click, drag-select, wheel and keyboard focus behave correctly in Chrome, Word, Explorer and Spotify.
- No focus flicker.
- Latency < 16 ms.
- No input leaks to the windows beneath when the cursor leaves.

**Cursor shape (PIP-042):** when the target is under the cursor, `GetCursorInfo` returns the target's cursor. Draw it scaled on the PiP.

**Text detection for smart drag (PIP-043):** the I-beam cursor (`IDC_IBEAM`) under the mapped point. Fall back to UIA `TextPattern` hit-testing.

---

## SPIKE-03 — Glass: make the target invisible but still capturable and interactive
**Blocks:** GLASS-002, GLASS-012, GLASS-020 · **Status:** open

The glass overlay shows the processed image, so the real target must not be visible. But WGC must still capture its **unfaded** content, and it must still receive input.

**Questions:**
- Does `CreateForWindow` capture return the window's content at full opacity when the window has `SetLayeredWindowAttributes(alpha = 1)`? (Expected yes: WGC captures the window's visual, not the composed desktop. Verify.)
- Do apps that use DirectComposition or the flip model capture correctly under layered alpha?
- Can we avoid `WS_EX_LAYERED` on the target entirely? For example, `DwmSetWindowAttribute(DWMWA_CLOAK)` is only allowed for own windows, so it is probably not an option. Verify, and record the finding.
- Hit-testing: does a window with alpha 1/255 still receive mouse input? (Layered windows with LWA_ALPHA > 0 do receive input.)

**Measure:** capture correctness on 8 apps, input works, restoring alpha works.

---

## SPIKE-04 — Glass blur-behind
**Blocks:** GLASS-040 · **Status:** open

Compare these two approaches by quality, cost and robustness:
- (a) Monitor-region WGC capture, with overlay and target excluded via `SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)`, then a GPU Gaussian blur.
  - Note: `WDA_EXCLUDEFROMCAPTURE` can only be set on **our own** windows. For the target we rely on its near-zero alpha (SPIKE-03), so it is effectively invisible in the monitor capture anyway.
- (b) System `SetWindowCompositionAttribute(ACCENT_ENABLE_ACRYLICBLURBEHIND)` on the overlay. This is an undocumented API.

**Decide:** default path and fallback.

---

## SPIKE-05 — PiP taskbar presence for a minimized PiP
**Blocks:** PIP-070…073 · **Status:** open

Use a dedicated hidden-owner proxy window with `WS_EX_APPWINDOW`, `DWMWA_FORCE_ICONIC_REPRESENTATION` and `DWMWA_HAS_ICONIC_BITMAP`, answering `WM_DWMSENDICONICTHUMBNAIL` / `WM_DWMSENDICONICLIVEPREVIEWBITMAP` with `DwmSetIconicThumbnail` / `DwmSetIconicLivePreviewBitmap`. Bitmaps come from a WGC snapshot of the source with the crop highlight composited.

**Questions:**
- Do these work while the source is hidden (SPIKE-01 state)?
- Is grouping with the target app possible via `SHGetPropertyStoreForWindow` + `PKEY_AppUserModel_ID`?
- Mixed DPI behavior?

---

## SPIKE-06 — Crop region detection sources
**Blocks:** CROP-010 · **Status:** open

**Questions:**
- How rich is the UIA tree for Chrome (with `--force-renderer-accessibility` off, the tree is lazily enabled when a UIA client attaches), Firefox, Electron, Office, UWP and WPF?
- How long does a `FindAll(TreeScope.Descendants)` with a cache request take on large pages? What should the cap on depth and count be?
- For opaque surfaces (video, games), can edge/black-bar analysis on a WGC frame find the content rect reliably?

**Decide:** candidate pipeline and limits.

---

## SPIKE-07 — Topmost watchdog and z-order edge cases
**Blocks:** AOT-013, AOT-017, AOT-030, AOT-034 · **Status:** open

**Questions:**
- Keeping the border overlay "directly above" a topmost target: should it be owned by the target (owned windows stay above their owner — but we can't own a window by another process's HWND? Cross-process ownership via `SetWindowLongPtr(GWLP_HWNDPARENT)` is possible but risky)? Or should it reposition with `SetWindowPos(hwndInsertAfter = target's previous sibling)` on each z-order change (`EVENT_OBJECT_REORDER`)?
- Which apps drop topmost by themselves (Edge, Teams, some games)?
- How does `SWP_NOOWNERZORDER` interact with owned dialogs?

**Decide:** the border z-order strategy.
