# KNOWLEDGE — platform facts & gotchas

> Durable, **verified** facts that future sessions need: Win32/DWM/WGC/UIA behavior, app-specific quirks, and measured performance numbers.
>
> Each entry has:
> - a one-line fact;
> - evidence (a repro, doc link, or measurement) and the date;
> - related requirement or spike IDs.
>
> If something turns out to be wrong, strike it through and add the correction. Don't just delete it.
>
> Unverified hypotheses belong in `docs/research/spikes.md`, not here.

## Windows / Win32
- **UIPI:** a medium-IL process cannot call `SetWindowPos`/`SetWindowLongPtr` or post most messages to windows of a higher-IL process. Reading (`GetWindowRect`, `GetWindowText` via `SendMessageTimeout`) works. — MS docs, "User Interface Privilege Isolation". (SHELL-060)
- **`WS_EX_TOPMOST` is a style bit**, but it must be changed with `SetWindowPos(HWND_TOPMOST/NOTOPMOST)`, not `SetWindowLongPtr`. — MS docs. (AOT-002)
- **`GetWindowRect` includes invisible resize borders** on Windows 10/11. Use `DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS)` for the visible bounds. — MS docs. (AOT-010, GLASS-010)
- **`SetWindowDisplayAffinity(WDA_EXCLUDEFROMCAPTURE)`** requires Windows 10 2004+ and works only on windows owned by the calling process. — MS docs. (PIP-051, GLASS-010)
- **`SWP_ASYNCWINDOWPOS` makes topmost and bounds changes asynchronous** for windows on other threads. Tests must poll for the new state (`WindowProbe.WaitUntil`) rather than assert immediately. — `WindowMutatorTests`, 2026-11-02. (AOT-002, PIP-046)
- **A `SetWindowLong(GWL_EXSTYLE)` can cancel a still-pending `SWP_ASYNCWINDOWPOS` z-order request for the same window.**
  - Evidence:
    - `SetTopmost` (async) immediately followed by `SetLayeredAlpha` lost topmost in about 1 of 5 parallel suite runs; the style never got `WS_EX_TOPMOST` within 3 s.
    - Waiting for topmost before the style write: 0 failures in 40 runs.
    - Re-posting the topmost request after the style write: 0 failures in 40 runs.
  - Fix: `JournalReverter.ReassertTopmost` runs after every extended-style write, and `JournalRules.RevertOrder` reverts topmost entries last.
  - Applies to any future async positioning (`SetBounds`, PiP placement): re-post or order it after style writes.
  - — 2026-11-02, CI failure on PR #1. (AOT-002, ADR-0005)
- **`SetWindowLong(GWL_EXSTYLE)` cannot clear `WS_EX_TOPMOST`.** Writing a stale ex-style without the bit leaves a topmost window topmost; only `SetWindowPos` changes it. — PowerShell probe, Win11 26200, 2026-11-02.
- **Per-pixel layered windows** (`UpdateLayeredWindow`) have no `GetLayeredWindowAttributes` values. Calling `SetLayeredWindowAttributes` on them wipes their content, so `WindowMutator.SetLayeredAlpha` refuses them. — Win32 docs + mutator design, 2026-11-02. (SPIKE-01, SPIKE-03)
- **A process's first `ShowWindow` call is swallowed** when the process was started hidden (`STARTUPINFO.wShowWindow`). In a probe, a window shown that way never became visible. This matters for test hosts, and for Overpane's own first window if it is launched hidden. — fork B probe, Win11 26200, 2026-11-02.
- **WinForms `ShowInTaskbar = true` adds `WS_EX_APPWINDOW`.** A tool window with `APPWINDOW` still gets a taskbar button, so eligibility treats it as an app window. — `WindowInspectorTests`, 2026-11-02. (SHELL-001)
- **WinForms `Opacity` + `TransparencyKey`** produce a layered window with `LWA_ALPHA|LWA_COLORKEY`. Tests use this for the "already layered" case. — `WindowMutatorTests`, 2026-11-02.

## WinEvents (SHELL-003)
All observed on Windows 11 build 26200 with own-process hooks, 2026-11-02 (fork B probe and `WindowTrackerTests`):
- **Top-level z-order changes don't identify the window.** `SetWindowPos(HWND_TOP/TOPMOST/NOTOPMOST)` raises only `EVENT_OBJECT_REORDER` with `OBJID_CLIENT` on the **desktop** window. The tracker reports this as `ZOrderChanged` with handle 0, and features must re-query z-order themselves. Minimize and restore do raise `REORDER` with `OBJID_WINDOW` on the window itself.
- **`HIDE` and `DESTROY` arrive after the HWND is dead** (`IsWindow` is false). A root-ancestor check can't filter them, which is why the tracker keeps a known-window set and offers `Observe(hwnd)`.
- **Creating a window raises `NAMECHANGE` and `LOCATIONCHANGE` before any `SHOW`.** Tests must let these settle.
- **Event sequences:**
  - Minimize: `REORDER` → `SHOW` → `LOCATIONCHANGE` → `MINIMIZESTART`.
  - Restore: `REORDER` → `FOREGROUND` → `LOCATIONCHANGE` → `MINIMIZEEND`.
  - Maximize: `LOCATIONCHANGE` only.
- **Moves are not coalesced by Windows.** 20 synchronous moves produce 20 `LOCATIONCHANGE` events. With the tracker's 16 ms coalescing, 30 moves arrive as 1–5 events.
- **Out-of-context hooks and the coalescing timer (`SetTimer` with a `TIMERPROC` and a null HWND)** are delivered through the hooking thread's message loop. In the app, that is the WPF UI thread.
- **The foreground lock** stops a background test process from taking foreground focus, so the real-activation test skips itself in that case.
- **GitHub-hosted Windows runners** raise `EVENT_SYSTEM_FOREGROUND` when a window is first shown, but **not** when `Form.Activate()`/`SetForegroundWindow` later moves the foreground, even though `GetForegroundWindow` confirms the change. Other WinEvents (show, location, name, destroy) are delivered normally there. Evidence: CI runs 41445825112 and 41446395637, where each window shows exactly one Foreground event, from its show.
  - Consequences for tests:
    - The tracker's foreground handling is tested with `NotifyWinEvent(EVENT_SYSTEM_FOREGROUND)`, which runs in every environment.
    - Real activation is tested only off CI.
  - Also: on runners without a foreground lock, a newly shown window is already foreground once it settles, so activating it again raises nothing.
  - — 2026-11-02.

## Shell window classes (SHELL-001)
- **Observed live on the dev machine:** `Progman`, `Shell_TrayWnd`, `Shell_SecondaryTrayWnd`, `Windows.UI.Core.CoreWindow` (hosted by SystemSettings and TextInputHost), `EdgeUiInputTopWndClass`, `DummyDWMListenerWindow`, `ThumbnailDeviceHelperWnd`.
- **From general Windows shell knowledge, not observed yet:** `WorkerW`, `NotifyIconOverflowWindow`, `TopLevelWindowForOverflowXamlIsland`, `XamlExplorerHostIslandWindow`, `MultitaskingViewFrame`, `ForegroundStaging`, `TaskListThumbnailWnd`, `Shell_InputSwitchTopLevelWindow`, `Shell_LightDismissOverlay`, `EdgeUiInputWndClass`.
- The list lives in `EligibilityRules.ShellWindowClasses`. Most of these are also excluded by the tool-window, cloaked or no-frame rules.

## DWM
- **DWM thumbnails of a minimized window are not live.** That is why the hidden-original needs a non-minimized mechanism. — reference release notes (#242) + MS docs. (PIP-021, SPIKE-01)
- **A thumbnail draws over the destination HWND's client area**, on top of any content there. Keep chrome outside `rcDestination`. — MS docs. (PIP-011)
- **Per-pixel transparency for our own top-level window: use blur-behind with an empty region, not an extended frame.**
  - WPF `WindowChrome` with `GlassFrameThickness="-1"` (frame extended over the whole client area) plus a transparent clear color is *not* see-through on Windows 11: DWM fills the extended frame with the accent color (purple on the dev PC), with or without `DWMWA_SYSTEMBACKDROP_TYPE = DWMSBT_NONE`.
  - `DwmEnableBlurBehindWindow` with `DWM_BB_ENABLE | DWM_BB_BLURREGION` and the empty region `CreateRectRgn(0, 0, -1, -1)` makes DWM compose the client area with its alpha channel and draw no blur. The region can be deleted right after the call. Hit-testing stays rectangular: fully transparent pixels still receive clicks (the window is not layered).
  - In WPF also set `HwndSource.CompositionTarget.BackgroundColor = Colors.Transparent` and keep `GlassFrameThickness="0"`.
  - — prototype screenshots over a known backdrop, Win11 26200, 2026-11-02. (CGG-001; relevant to GLASS-024)

## Windows.Graphics.Capture
- `GraphicsCaptureSession.IsBorderRequired` (disable the yellow border) needs Windows 11 or Windows 10 2104+, plus the `graphicsCaptureWithoutBorder` capability for packaged apps. — MS docs. (GLASS-020)

## Build & tooling
- **xunit.v3 4.x requires Microsoft.Testing.Platform** under the .NET 10 SDK. VSTest mode fails with "Testing with VSTest target is no longer supported". We opt in via `global.json` → `"test": { "runner": "Microsoft.Testing.Platform" }`. Syntax is `dotnet test --solution Overpane.slnx`; TRX output is `--report-xunit-trx`. — local + CI, 2026-11-02.
- **System.Text.Json escapes `+` as `\u002B`** with the default encoder. The settings context uses `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` so hotkeys stay readable ("Alt + Q"). This is safe because the file is never embedded in HTML. — `SettingsStoreTests`, 2026-11-02.
- **WPF projects exclude `System.IO` from implicit usings** (it would clash with `System.Windows.Shapes.Path`). Add `using System.IO;` per file in `Overpane.App`. — build error CS0103, 2026-11-02.
- **XAML-generated partial classes are `public`.** For an `internal` window, set `x:ClassModifier="internal"`, or you get CS0262. — 2026-11-02.
- **XML comments cannot contain `--`.** Writing `--watchdog` inside `<!-- -->` in a csproj broke every CI job (MSB4025). — CI run 41412998071.
- **CsWin32 output** is emitted to `src/Overpane.Platform/obj/<cfg>/<tfm>/generated/` (`EmitCompilerGeneratedFiles=true`). Read the generated signatures there instead of guessing overloads.
- **MAX_PATH:** test executables under very deep checkout paths fail to start with Win32Exception 206 ("filename or extension is too long"). Keep checkouts in a short path such as `C:\src\Overpane`. — local, 2026-11-02.
- **Claude Code subagent worktrees (`isolation: "worktree"`) branch from the default branch (`main`), not from the current feature branch.** Tell each subagent to `git merge --ff-only <feature-commit>` first. — 2026-11-02, M1 parallel build.
- **CsWin32 cannot generate `GetWindowLongPtr`/`SetWindowLongPtr` for AnyCPU** (PInvoke001 "not found"). Use `GetWindowLong`/`SetWindowLong` with `GWL_STYLE`/`GWL_EXSTYLE`; both styles fit in 32 bits. — fork A, 2026-11-02.
- **System.Text.Json has no built-in `nint` support.** `JournalEntry.Target` uses a `[JsonConverter]` that stores HWNDs as int64. — fork A, 2026-11-02.
- **The single-instance mutex is session-wide**, so only one `Overpane.exe` (normal mode) can run at a time across all checkouts and worktrees. Watchdog and restore-all modes don't take the mutex. — M1 parallel build, 2026-11-02.
- **A real WindowTop install is running on the dev machine.** Its arrow and toolbar windows show up in window enumeration and can interfere with manual testing of the arrow, toolbar and hotkeys (Alt+Z and Alt+Q collide). Quit it before manual acceptance tests. — fork B enumeration, 2026-11-02.
- **Claude Code tool parameters decode `\uXXXX` escapes.** Writing C# such as `"\uE718"` through the Write tool or a heredoc stores the raw private-use character instead. Generate such escapes from a script (e.g. Python `chr(92) + "uE718"`), or use XAML `&#xE718;` entities. — 2026-11-02.
- **The dev PC's primary monitor is 3840×2160 at 150%.** DPI-unaware probes (plain PowerShell) see it as 2560×1440; call `SetProcessDPIAware` before reading coordinates or taking screenshots. — 2026-11-02.
- **Local SDK without admin:** Microsoft's signed `dotnet-install.ps1 -Channel 10.0 -InstallDir %LOCALAPPDATA%\Microsoft\dotnet`. Then set `DOTNET_ROOT` and `PATH` to that folder. — 2026-11-02.

## App-specific quirks
- **Windowed (HWND) WebView2 with `DefaultBackgroundColor = Transparent` shows its parent window's pixels**, including alpha that DWM honors (see DWM above), so the desktop shows through transparent page areas. No composition (visual) hosting is needed, and input, IME and accessibility stay native. — ChatGPT Glass prototype, WebView2 runtime 156 / SDK 1.0.4314.35, 2026-11-02. (CGG-001)
- **WebView2 156 supports CSS relative color syntax with `currentColor`** (`rgb(from currentColor r g b)`), so a text-shadow color can be derived per element; a luminance test scaled far past 0..255 and clamped by `rgb()` yields black for light text and white for dark text. — screenshots in both page themes, 2026-11-02. (CGG-006)
- **chatgpt.com front ends:** the signed-out page (`/unauth-mweb/`) uses atomic StyleX-style class names (`x1abc…`) and a `form` containing `textarea#mobile-composer-prompt`; the signed-in app is a different front end. Class names and ids are not stable selectors; ARIA roles, element types and `form:has(textarea, [contenteditable=true])` are. — DOM inspection, 2026-11-02. (CGG-002)
- **chatgpt.com (signed in, 2026-11):** the composer is a `contenteditable` editor whose placeholder is CSS content from `p[data-placeholder]`. The sidebar's product switcher shows an SVG wordmark (`svg[role=img]`, `aria-hidden`) next to a visually hidden (`position:absolute; clip-path: inset(50%)`) text span with the name. The sidebar is not in the DOM while collapsed. To inspect the live page, start the app with `WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=9333 --remote-debugging-address=127.0.0.1` and use CDP `Runtime.evaluate` over the page's websocket. — 2026-11-02. (CGG-017)
- **chatgpt.com conversation markup (signed in, 2026-11-02):**
  - Turns no longer carry `data-message-author-role`, and there is no `article`. Replies are `div[data-turn-key]`; user turns are `div[data-chatgpt-search-unit-key]`/`[data-content-search-unit-key]` ending in `:user`.
  - Action buttons have stable `aria-label`s: Copy, Read aloud, Share, Regenerate response, More actions, Copy message, Share prompt, Edit message, Copy code, Enable word wrap.
  - Code blocks are `[data-code-block]`. Citations are `[data-d-component=popover-trigger]` pills containing `[data-d-component=favicon]`.
  - The disclaimer is a `[data-markdown-copy=exclude]` div. The header breadcrumb is `nav[aria-label=Breadcrumb]`.
  - The one-line composer is a CSS grid (`[data-composer-footer-responsive][data-composer-layout=single-line]`) with leading-controls, input, expansion-control and trailing-controls children. The send button only appears once the editor's state has text; `execCommand` input did not trigger it.
  - — CDP inspection, 2026-11-02. (CGG-017, CGG-020…026)
- **WPF gets no `MouseEnter`/`MouseLeave` over a `WindowChrome` caption area**: it is non-client (`HTCAPTION`), so only elements with `IsHitTestVisibleInChrome` see the mouse. Detect hover by polling `GetCursorPos` + `WindowFromPoint` (root must be our window). — ChatGPT Glass caption strip, 2026-11-02. (CGG-016)
- **Chromium** pauses video and rendering for windows it considers occluded (native window occlusion tracking). The hidden-original mechanism must not trigger this. — reference issue #146. (PIP-020)
- **Microsoft Edge** (historically) drops topmost on its own. Hence the topmost watchdog. — reference v3.3.9. (AOT-030)

## Performance measurements
_(none yet — record numbers with machine specs and date)_
