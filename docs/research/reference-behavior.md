# Reference behavior: WindowTop (the app we are matching)

> **Purpose.** This is the evidence base for the specs in `docs/spec/`. Every behavior the
> specs require should trace back to something here, or be marked as *our decision*.
>
> **Clean-room rule.** We use only WindowTop's **public descriptions** of its behavior:
> the website, README, release notes, issues and screenshots. We never copy its code,
> binaries, icons, images or prose. Labels below appear only so we can recognise each
> feature. Our UI uses our own wording and artwork.
>
> **Snapshot date:** 2026-11-02. The latest reference version is WindowTop **5.32.6** (released 2026-05-16).

## Sources

| ID | Source |
|----|--------|
| S1 | https://windowtop.info/ (home) |
| S2 | https://windowtop.info/features/always-on-top/ |
| S3 | https://windowtop.info/features/pip-picture-in-picture-crop/ |
| S4 | https://windowtop.info/features/glass-mode/ |
| S5 | https://windowtop.info/quick-toolbar-hotkeys/ |
| S6 | https://windowtop.info/faq-frequently-asked-questions/ |
| S7 | https://github.com/WindowTop/WindowTop-App (README) |
| S8 | https://github.com/WindowTop/WindowTop-App/releases (release notes, v3.2 → 5.32.6) |
| S9 | Issues #104, #133, #303, #313, #324 on WindowTop/WindowTop-App |
| S10 | Screenshots: Toolbar settings, Hotkeys settings, crop selector, PiP context menu, Smart Transparency popup, Quick Start PiP page |

## Scope we are matching

The user asked for exactly three features: **Always on Top**, **PiP (Picture in Picture) & Crop**, and **Glass Mode**.
Some shared infrastructure is needed to reach them: the title-bar arrow and quick toolbar, the tray icon, hotkeys, settings, exclusions, and elevation handling. That infrastructure is in scope only as far as these three features need it.

**Out of scope:** Anchors, Opacity (as a standalone feature), Dark Mode, licensing, trials, Pro gating, the Microsoft Store, auto-update, and translations beyond English.

---

## 1. Shared shell (toolbar, tray, hotkeys, settings)

### 1.1 Title-bar arrow and quick toolbar (S5, S7, S8, S10)
- A small **arrow (chevron) tab** is drawn on the title bar of the **foreground window**. Hovering it for the *hover time* (default **500 ms**, shown as a slider in Toolbar Settings) expands a **toolbar** of large icon buttons with uppercase captions.
- The default toolbar preview shows **PIP, SET DARK, SET TOP, OPACITY** (SET DARK and OPACITY are out of scope for us). Glass was shown by default in 5.32.0, but 5.32.1 reverted that, so **Glass is hidden by default**. **Crop is hidden by default**.
- **Arrow position** can be set to Left, Center or Right (center by default). The arrow is **draggable** along the title bar. 5.30.3 added "Disable arrow drag".
- Arrow options: **color**, **thickness** (100%–400%, added in 5.26), and **toolbar theme**.
- **Alternative trigger** (off by default): "integrate with the minimize button". Hovering the window's minimize button shows the toolbar. Windows with no minimize button fall back to the arrow.
- The toolbar can be **disabled entirely**, leaving hotkeys only. A hotkey can also **temporarily disable** the toolbar.
- Button tooltips show the configured **hotkey**.
- The toolbar has a small **settings button** that opens Toolbar Settings (#262).
- Some buttons have **sub-options**. For example, INTERACT has check items "Enable read mode" and "Enable smart drag", and SET TOP has "Disable when maximized".
- When the PiP view is large enough, the toolbar is also available **on the PiP view**.
- **Admin (elevated) windows:** the toolbar shows a shield. Enabling a mode on such a window asks Windows for elevation, then performs the action without restarting the app. If the action came from a hotkey, the app first shows its own confirmation dialog.
- The toolbar is not shown in **excluded** programs (blacklist mode) or non-included programs (whitelist mode).
- **Game mode detection** (on by default) suppresses the toolbar and popups while a fullscreen game runs.

### 1.2 Tray icon (S2, S5, S8)
- The tray icon menu opens **Settings**, including All Settings and Toolbar Settings.
- PiP items: **"Minimize all PiPs"** and **"Minimize & close all PiPs"** (5.31.5).
- **Exit** restores every window's modified state (topmost, PiP-hidden, glass transparency) to normal (fix in 5.17-ish, #259).

### 1.3 Hotkeys (S10 Hotkeys settings screenshot)

| Action | Reference default |
|---|---|
| Toggle Always-on-Top | **Alt+Z** |
| Disable Always-on-Top for all windows | none |
| Toggle Glass (Smart Transparency) | none |
| Toggle PiP | **Alt+Q** |
| Toggle Interact (control via PiP) | **Alt+1** (shown as "Alt + D1") |
| Choose crop region in PiP mode | none |
| Crop (directly from native window) | none |
| Minimize all PiP windows to taskbar, keep PiP views | none |
| Minimize active PiP to taskbar, keep PiP view | none |
| Temporarily disable toolbar | none |

- The hotkeys page is grouped by feature. Each row has a key-capture box and a delete (trash) button.
- A notification when Always-on-Top is toggled by hotkey (`ShowToggledHotKeyNotification`) defaults to **off** since 5.14.

### 1.4 Settings and other shared behavior
- Settings window: a left navigation rail. Pages include Quick Start, Toolbar, Hotkeys, Blacklist/Whitelist and All Settings (with per-feature sections such as "PiP & Crop"). The window uses Fluent dark styling.
- **Blacklist / whitelist** of programs (tray → Settings → Blacklist / Whitelist windows).
- **Save Window Configuration** remembers per-window state such as always-on-top, PiP position and crop (#448). *Stretch goal for us.*
- **Crash safety:** windows hidden by PiP must never be lost. Since v3.2 a second process recovers hidden windows if the app crashes. A global exception handler shows details instead of crashing (#151).
- Supported OS: **Windows 10 2004+ and Windows 11, 64-bit only**, with native ARM64 since 5.31.9.
- Idle memory target: roughly **≤ 30 MB** (5.31.9 note).

---

## 2. Always on Top (S2, S7, S8)
- Toggling Always on Top keeps a window above others even when another window is activated. Triggers: toolbar **SET TOP** button, hotkey **Alt+Z**, and a "disable for all windows" hotkey.
- **Highlight border** around topmost windows:
  - On by default since 5.9.
  - Settings for **color** (red by default; "red border" appears throughout the notes), **opacity** and **width**.
  - Uses **rounded corners** on Windows 11 to match rounded windows (5.9).
  - Follows **move and resize** in both axes (#302).
  - Disappears on **close** (#43), comes back after **restore from minimize** (5.31.6), and is **not visible on other virtual desktops** or in Task View previews.
  - Must not appear **above drag-and-drop visuals**.
  - Sits **above** Dark and Glass overlays.
  - Inherits the window's opacity if Opacity is used (#299).
- **"Disable when maximized"** temporarily drops topmost while the window is maximized and reapplies it on restore. It is a per-window toggle in the toolbar's SET TOP options, and a settings option can make it the **default for all windows** (#303, 5.22).
- **Watchdog:** some apps (Edge, for example) drop their topmost flag over time. The app periodically re-asserts it (v3.3.9, gileli121/WindowTop#14).
- Exiting the app removes topmost from every window the app set.
- **Elevated windows** go through the elevation flow (§1.1).
- Windows that are already topmost by themselves are left alone (inferred).

## 3. PiP (Picture in Picture) & Crop (S3, S7, S8, S9, S10)

### 3.1 Core PiP
- **PiP** turns a window into a small, **interactive, always-on-top live thumbnail**. Triggers: toolbar **PIP** button and hotkey **Alt+Q**.
- **Rendering:** a DWM thumbnail of the source window. "DwmRegisterThumbnail exception" appears in the notes, and the taskbar preview "uses native Windows DWM thumbnail APIs".
- By default the original window is **hidden** while in PiP. **"Show original window"** (off by default) keeps it visible, and can also be toggled from the toolbar. When the original is visible, clicking the PiP **activates the original window** instead of exiting PiP (#243).
- The PiP has a **thin border** (black, 50% opacity, from v5.6).
- It is not shown in **Alt+Tab** (v5.5).
- It can be **resized**. "Keep scale ratio" keeps the aspect ratio and is on by default.
- **Default PiP size** is a percentage setting with a maximum of **400%** (5.21.1).
- **Live preview** is on by default. When it is off, the PiP shows a static snapshot taken when PiP was enabled.
- **Title bar** is on by default. It shows the source icon and title above the PiP view, can be used to drag the PiP, and has **Minimize** and **Close** buttons (5.31). Right-clicking it opens the context menu.
- **Context menu** (right-click PiP or its title bar). Early items: *Close window*, *Minimize to taskbar*, *Minimize others to the taskbar*, *Enable live preview* (check), *Keep scale ratio* (check). The labels were "updated for clarity" in 5.31.
- **Hover preview** is on by default. When Interact is off and the mouse is over the PiP, a **bigger preview** appears.
- **Minimize PiP to taskbar** (5.31):
  - The PiP disappears from screen and gets a taskbar button.
  - The button icon is the app icon with a **PiP or Crop badge** overlaid.
  - Hovering the button shows a **live preview**. When crop is on, the crop region is highlighted in that preview.
  - Clicking the button restores the PiP to its previous position and size.
  - This works across monitors with different DPI.
- Tray menu: "Minimize all PiPs" (originals go to the taskbar, PiP views stay) and "Minimize & close all PiPs".
- **Multiple PiPs** can exist at once (implied by the "all PiPs" actions).
- **Chromium video keeps playing** while in PiP (#146). That is, the hidden window must not be treated as occluded.
- If the source window is minimized while hidden, the live preview must keep working (#242).

### 3.2 Interact mode
- In **Interact** mode you control the source window with mouse and keyboard *through* the PiP view.
  - Hotkey **Alt+1**.
  - Enabled automatically for a configurable **app list**. Defaults: Chrome, Edge, Brave, Vivaldi, Epic, SlimBrowser, Comodo Dragon, Avast browser, Firefox, Word, Excel, OneNote, PowerPoint, Outlook, Slack, Spotify, VLC, PotPlayer and Notepad++.
- Required behaviors:
  - Hover states work in the source.
  - Clicking doesn't make the window lose focus.
  - Scrolling works and doesn't send arrow keys.
  - The **mouse cursor shape** is mirrored into the PiP (#104).
  - Works for File Explorer and Word (5.16.1 regression).
  - Works for elevated windows via the elevation flow.
  - No UI freezes.
- **Read mode** is on by default. While interacting, it shows a **bigger preview around the cursor, including the cursor**, so you can work in a tiny PiP.
- **Smart drag** is on by default:
  - Dragging where there is no text moves the PiP.
  - Dragging over text selects text.
  - With smart drag off, the PiP can only be dragged by its title bar, and plain mouse use passes through.
- Notes imply a technique where the **hidden original window is positioned under the cursor**:
  - "hidden window … moved to (0,0) and blocks user input"
  - "hidden window sometimes moved above the taskbar"

### 3.3 Auto-move ("Stay away from text or images")
- Off by default. The PiP **moves away from text and images** on the content beneath it.
- Detection: **capture-based**, falling back to **UI Automation** when capture is denied.
- Works better on Windows 11.
- Algorithm preference "Minimum movement" (the Anchors default since 5.30).

### 3.4 Crop
- Crop shows only a **sub-region** of the source window (#133, 5.20). Triggers:
  - A toolbar **CROP** button (hidden by default). A checkbox under the PiP button's options can show it.
  - A hotkey.
  - On the PiP view: a "choose crop region" action.
  - **Directly from the native window**, without enabling PiP first (5.22, #313).
- **Selector UI** (S10):
  - The window is dimmed, with a dashed selection rectangle.
  - The hint "Select a crop area …" is shown.
  - A mini action bar under the selection has: ✓ apply, **"Select without titlebar"** (the client area), a zoom/magnifier, reset, and ✗ cancel.
- **Region detection** (5.29, #324): analyzes the window's elements and offers regions to pick on hover, like Firefox's screenshot tool. It shows "Detecting crop regions" while working. Manual selection is still available.
- **Visibility modes** (Settings → All Settings → PiP & Crop):
  - "Crop while hiding the original window" (default).
  - "Crop into an additional PiP view" (the original stays visible).
- With **Show original window** on, the crop can be **edited from the native window**, and the PiP updates live (5.22).
- While interacting, there is an **indication of the crop region** on the source.
- Changing crop while minimized updates the taskbar badge.
- Crop and position are saved with Save Window Configuration (#448).

## 4. Glass Mode / "Smart Transparency" (S4, S7, S8, S10)
- Glass is a more advanced Opacity. Image detection splits the window into three layers, and each gets its **own opacity**:
  - **Background**: blank areas around content.
  - **Texts**: text, including shapes.
  - **Images**.
- Typical use: a code editor whose background is see-through, so a website behind it stays visible while the text stays readable.
- **Activation:** the toolbar **GLASS** button (hidden by default) or a hotkey (none by default).
- **Popup "Smart Transparency"**, from the 2022 GIF:
  - **Opacity** slider, shown as %; 40% in the GIF.
  - **Blur Level**: "Disabled", or a level.
  - **Images**: 100% in the GIF.
  - **Texts**: 50% in the GIF.
  - **Filter Images** checkbox (on).
  - Changes **apply immediately** (5.32.0).
- **Rendering notes:**
  - Text is rendered **bright on a dark background** (5.19).
  - The blur filter is **off by default** because it is slow.
  - 5.32 rebuilt the engine as a **four-pass DirectX 11 compute pipeline**: GPU noise reduction, better shape/background separation, and more accurate text detection. It runs on any DX11 GPU and on ARM64, with no CUDA.
  - Default **background level 0.75** (previously 0.6).
- **Architecture hints:**
  - A separate **renderer process** per window ("RendererManager … killing a renderer process").
  - A **frame/overlay window** above the target: "border … created behind the dark frame", "empty frame is left on the screen".
  - The target is made **transparent**: "Failed to disable transparency for the window".
- **Performance rules:**
  - Suspend rendering while the window is **fully covered**.
  - Stop capture and **free buffers** while minimized or on another virtual desktop.
  - Correct across **mixed-DPI monitors** (#9).
  - No input lag.
  - **Filter Images** skips image detection when a frame is unlikely to contain images.
- Restores the window cleanly when turned off or when the window closes, leaving no orphan frames.

---

## Ambiguities and how we resolve them

| # | Ambiguity | Resolution |
|---|---|---|
| A1 | The S3 page says both "Hide original window … enabled by default" and "Default = Off" | Default **hidden**. Matches the README "(*Default)" and the 5.15 note. |
| A2 | Base size that "Default PiP size %" refers to | *Our decision:* 100% = PiP width of 320 DIP. Range 25–400%. |
| A3 | Glass "background level 0.75" vs. the "Opacity" slider | *Our decision:* background **transparency** 0.75, i.e. background opacity **25%**. To be confirmed during the M4 visual parity review. |
| A4 | AOT border default width and opacity | *Our decision:* 3 DIP, 100% opacity, `#E81123` red. |
| A5 | What the PiP title bar "Close" does | *Our decision:* **exit PiP** and restore the original window. The context menu has a separate "Close window" item that closes the app window itself. |
| A6 | Number of glass blur levels | *Our decision:* 0 (Disabled) to 10. |
| A7 | Crop selector "magnifier" button | *Our decision:* "Detect regions" toggle (element detection). |
