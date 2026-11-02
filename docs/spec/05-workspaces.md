# 05 — Workspaces: save, restore and transfer (WKS)

> **Status: idea, not scheduled.** Captured on 2026-11-02 at the owner's request as future work. It is outside the parity scope of [00-overview.md](00-overview.md). Don't start it until the owner asks. Refine these draft requirements with the owner before implementing them.

Ref: Ours (owner request). This is not a reference-app feature, so the clean-room rule doesn't constrain it beyond the usual "no WindowTop code or assets".

## Goal

The owner uses two PCs, a laptop and a desktop. On either one, Overpane should:
- **save** what is open as a named workspace: apps, windows, their positions, and every browser tab;
- **restore** that workspace later on the same PC;
- **transfer (copy)** it to the other PC, so Overpane there opens the same apps, sites and tabs and lays the windows out the same way.

## Draft requirements

| ID | Pri | Requirement |
|---|---|---|
| WKS-001 | P0 | **Save workspace.** For each eligible top-level window (SHELL-001), record its app identity, title, monitor, position and size (`DWMWA_EXTENDED_FRAME_BOUNDS`), show state (normal, maximized, minimized), z-order, virtual desktop, and any active Overpane state (AOT, PiP, Glass). App identity is the exe path and arguments for desktop apps, and the AUMID for packaged apps. |
| WKS-002 | P0 | **Browser tabs.** For each browser window, record its tabs in order with their URLs, plus the active tab and pinned tabs. Record tab groups where the browser exposes them. Edge and Chrome come first; Firefox follows. Private/InPrivate/incognito windows are never recorded. |
| WKS-003 | P0 | **Restore on the same PC.** Relaunch apps that aren't running, reopen browser windows with their tabs, and match windows that are already open instead of duplicating them. Then move and size every window. Restoring never closes, minimizes or hides anything that is already open. |
| WKS-004 | P0 | **Transfer between PCs.** Export a workspace on one PC and open it with Overpane on the other. The source PC is left untouched: this is a copy, not a move. |
| WKS-005 | P0 | **Different screens.** When the other PC has different monitors, map each window by monitor role (primary or secondary, left or right) and by its position relative to the work area, and adjust for DPI. Every window must land fully on screen (in the spirit of NFR-001). |
| WKS-006 | P1 | **Missing apps.** When an app isn't installed on the destination, list it in a summary. Open its website instead if a known web equivalent exists; otherwise skip it. |
| WKS-007 | P1 | **Named workspaces.** Save several under names; rename, overwrite and delete them. Restore from the tray menu and from a hotkey. |
| WKS-008 | P0 | **Privacy.** Workspace files hold URLs and window titles, so they stay on the owner's PCs or in a folder the owner chooses (for example their own OneDrive). Nothing is sent to a third-party service. |

## Open questions for the owner

- **Moving the workspace between PCs:** a sync folder you already use (OneDrive or similar), a file you carry over, or a direct connection over the home network?
- **When it happens:** a one-off "copy everything now" (as described), or continuous sync?
- **Which browsers** do you use on each PC?
- **Documents inside apps** (open Word files, VS Code folders): include them where an app's command line can reopen them, or windows and tabs only?
- **Relation to SHELL-091** (per-app remembered Overpane state): kept as a separate feature, sharing its window-matching logic.

## Technical notes (verify before building)

- **Research existing open source first** (AGENTS.md §5).
  - Microsoft PowerToys **Workspaces** (MIT license) saves a set of apps with their window positions and relaunches them. Evaluate it to reuse or adapt for WKS-001, WKS-003 and WKS-005.
  - Look for maintained parsers of browser session files as well.
- **Browser tabs:** no Windows API lists a browser's tabs. Options, best first:
  1. A small companion browser extension that reports tabs to Overpane over native messaging. It gives full URLs, groups and pins, and is reliable.
  2. Read the browser's own session files: Chromium's `Sessions` folder (SNSS format) and Firefox's `sessionstore.jsonlz4`. These formats are undocumented and can lag behind the live state.
  3. UI Automation on the tab strip. It gives tab titles but only the active tab's URL.
- **Reopening tabs:** Chromium browsers accept `--new-window <url> <url> …` on the command line. Window placement happens after launch through `WindowMutator`.
- **Packaged apps:** read the AUMID with `SHGetPropertyStoreForWindow` / `PKEY_AppUserModel_ID` and relaunch through `IApplicationActivationManager`.
