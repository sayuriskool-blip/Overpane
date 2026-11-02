# STATUS

> **Overwrite this file at the end of every session.** It must always describe *now*. History goes in WORKLOG.md.

- **Last updated:** 2026-11-02
- **This branch:** `special/chatgpt-glass`, the **ChatGPT Glass special build**, shown to the user as **RRStudio** (CGG-017/018). It is never merged into `main`; for the main product's status (M2 Always on Top), see `docs/agent/STATUS.md` on `main`.
- **Standalone since 2026-11-02:** the finished program lives in its own private repo, `sayuriskool-blip/RRStudio` (checkout `C:/Users/PC/Documents/GitHub/RRStudio`). It is installed as `RRStudio.exe`, with data in the `RRStudio` app-data folders. Update the standalone there when the owner asks. This branch is the historical source, and the full app will offer this look as a preset.
- **What it is:** docs/special/chatgpt-glass.md (usage, data folders, limits, requirements CGG-001…028).
- **Local toolchain:** .NET SDK 10.0.403 in `%LOCALAPPDATA%\Microsoft\dotnet`. Set `DOTNET_ROOT` and `PATH` to it before building.

## Now
- **Working and in daily use by the user:** WebView2 window on chatgpt.com, glass on/off (Ctrl+Alt+G), show/hide (Ctrl+Alt+C), ⋯ menu (tint, halo, page theme, keep on top, reload, home, open in browser, custom style, Settings, Exit), tray, persisted placement and zoom, link policy, hover-only caption strip.
- **Tests:** 368 (367 pass; 1 foreground test skips under the Windows foreground lock). The Release build has zero warnings.
- **Installed copy:** `%LOCALAPPDATA%\Programs\RRStudio\Overpane.exe` (Start-menu shortcut "RRStudio"), published by `scripts/publish-chatgpt-glass.ps1`. To update it: Exit the app, then rerun the script.

## Next (in order)
1. The user's next round of cosmetic changes (they asked for the caption change first and will send more).
2. Optional: reopen the last ChatGPT conversation on launch instead of the start page.

## Blockers / open questions for the user
- None.

## Verification state
- Verified by the user on 2026-11-02: everything functional (sign-in, reading, typing, scrolling, hotkeys, menu, window handling).
- Verified by the agent with screenshots: hover-only caption strip (CGG-016), Settings → Hotkeys, clean Exit.
- Not verified: Windows 10, mixed-DPI moves, WebView2 process-failure recovery (CGG-014), Google sign-in.
