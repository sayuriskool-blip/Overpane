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

## DWM
- **DWM thumbnails of a minimized window are not live.** That is why the hidden-original needs a non-minimized mechanism. — reference release notes (#242) + MS docs. (PIP-021, SPIKE-01)
- **A thumbnail draws over the destination HWND's client area**, on top of any content there. Keep chrome outside `rcDestination`. — MS docs. (PIP-011)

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
- **Local SDK without admin:** Microsoft's signed `dotnet-install.ps1 -Channel 10.0 -InstallDir %LOCALAPPDATA%\Microsoft\dotnet`. Then set `DOTNET_ROOT` and `PATH` to that folder. — 2026-11-02.

## App-specific quirks
- **Chromium** pauses video and rendering for windows it considers occluded (native window occlusion tracking). The hidden-original mechanism must not trigger this. — reference issue #146. (PIP-020)
- **Microsoft Edge** (historically) drops topmost on its own. Hence the topmost watchdog. — reference v3.3.9. (AOT-030)

## Performance measurements
_(none yet — record numbers with machine specs and date)_
