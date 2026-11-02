# ChatGPT Glass (special build), shown as "RRStudio"

> **Branding (CGG-017, CGG-018):** everything visible calls the app **RRStudio**, with its own icon, and the website's interface shows "----" instead of "ChatGPT". Internal names stay: the code, the `OverpaneChatGlass` data folders, the settings keys, `Overpane.exe`, and the chatgpt.com addresses.

A see-through ChatGPT window. It lives on the `special/chatgpt-glass` branch, which is **never merged into `main`**. It reuses Overpane's shell (settings, hotkeys, tray, logging, crash handler, single instance), but has none of the M2+ features (Always on Top for other windows, PiP, toolbar).

## What it is

Overpane opens its own window that hosts **chatgpt.com** in Microsoft Edge WebView2. With **Glass** on, every page surface becomes transparent, so only the prompt and response text, images, the input box, and menus or dialogs stay visible. Your desktop shows through everywhere else.

Because the page is real web content, typing, scrolling, clicking, selecting, copy and paste, IME, voice input, file upload and keyboard shortcuts all work natively. Nothing is captured or re-rendered.

This is route **B** of the two routes considered. Route A (glass over the ChatGPT desktop app via capture and a shader, SPIKE-03) was not chosen: it is more complex, and its text would be a processed copy.

It **never touches other apps' windows**, including the ChatGPT desktop app. Exit or a crash simply closes our own window; there is nothing to restore.

## Install / update / run

Requirements: Windows 10 2004+ or Windows 11, and the Microsoft Edge WebView2 Runtime (preinstalled on Windows 11).

```powershell
# from the repo root (branch special/chatgpt-glass)
powershell -ExecutionPolicy Bypass -File scripts\publish-chatgpt-glass.ps1
# optional: also add a Start menu shortcut
powershell -ExecutionPolicy Bypass -File scripts\publish-chatgpt-glass.ps1 -StartMenuShortcut
```

- The script builds a **self-contained** folder (no .NET install needed), by default `%LOCALAPPDATA%\Programs\RRStudio`. With `-StartMenuShortcut` it also creates an "RRStudio" Start-menu entry.
- Start it with `Overpane.exe` in that folder.
- To update, exit the app (⋯ → Exit, or tray → Exit) and run the script again. Your sign-in and settings are kept, because they live outside that folder.
- From source instead: `dotnet run --project src/Overpane.App`.

## Using it

| Action | How |
|---|---|
| Glass on/off | **Ctrl+Alt+G**, ⋯ → Glass, or tray → Glass |
| Show / hide the window | **Ctrl+Alt+C**, or click the tray icon. The X button hides it to the tray. |
| Window buttons | Hover over the top strip of the window: pin (keep on top), ⋯ (more options), minimize, hide (X). The strip is invisible otherwise, but you can always drag the window by it. Double-click it to maximize. |
| Keep on top | Pin button, ⋯ → Keep on top, or tray → Keep on top |
| Background tint | ⋯ → Background tint (None, 15–70% black behind the page) |
| Text halo | ⋯ → Text halo: an outline in the opposite brightness of each text color, for readability over busy backgrounds |
| Page theme | ⋯ → Page theme: Dark (default), Follow Windows, or Light. ChatGPT's own theme setting must be "System" for this to apply. |
| Zoom | Ctrl + mouse wheel, Ctrl+Plus/Minus, Ctrl+0. Remembered. |
| Reload / home / open in browser | ⋯ menu (F5 also reloads) |
| Hotkeys | ⋯ → Settings → Hotkeys |
| Exit | ⋯ → Exit, or tray → Exit |

**Signing in:** use the Log in button inside the window. Email, Microsoft and Apple sign-in work. Google may refuse sign-in from embedded browsers. Overpane never sees or stores your credentials: the sign-in is between the page and OpenAI, and the session is kept in the WebView2 profile.

**Links:** links from ChatGPT to other sites open in your default browser. ChatGPT pages and the sign-in flow stay in the window.

**Custom style:** ⋯ → Edit custom style opens `glass.user.css` in Notepad. Rules there are added after the built-in glass style while glass is on, and apply as soon as you save. The file has examples, e.g. hiding the sidebar or giving your own messages a faint backdrop. Use it if a ChatGPT site update makes something look wrong before the app is updated.

## Where things are stored

| What | Where |
|---|---|
| Settings (`settings.json`), custom style (`glass.user.css`) | `%APPDATA%\OverpaneChatGlass` |
| WebView2 profile (sign-in cookies, cache) | `%LOCALAPPDATA%\OverpaneChatGlass\WebView2` |
| Logs, crash reports | `%LOCALAPPDATA%\OverpaneChatGlass\logs`, `…\crash` |

To sign out completely, sign out in ChatGPT, or exit and delete the `WebView2` folder.

The special build uses its own folder names and single-instance names, so it runs alongside a full Overpane build.

## Known limits

- The window draws its own transparency (per-pixel alpha). Clicks on see-through areas still go to the ChatGPT window, not to what is behind it; move or hide the window to reach things underneath.
- Glass removes **all** backgrounds outside the composer, menus and dialogs: user-message bubbles, code-block backgrounds, buttons. That is by design ("only text"). Add your own backdrops via the custom style if you want some back.
- With Background tint at None and text halo off, text over a busy or same-colored background can be hard to read. Use the tint or the halo.
- The stylesheet uses only semantic selectors (element types, ARIA roles, the composer's text field), never ChatGPT's class names, because those change with every deployment. A large redesign of chatgpt.com can still need a style update.
- Embedded iframes (e.g. some canvas or preview content) get glass when they load, and toggling updates them too. A frame whose color scheme differs from the page's may still paint an opaque canvas (not observed yet).
- No blur of what is behind the window.
- Each launch opens ChatGPT's start page rather than the last conversation.
- CGG-017: logos drawn as an SVG wordmark next to a visually hidden text copy of the name (the sidebar's product switcher) are handled by showing the renamed text and hiding the wordmark. Other image logos are not changed.

## Requirements (special build)

IDs are `CGG-xxx`; code comments and tests cite them.

| ID | Requirement |
|---|---|
| CGG-001 | A top-level window hosts chatgpt.com in WebView2. Its client area is composed with per-pixel alpha (blur-behind with an empty region), and the WebView2 default background is transparent, so transparent page areas show the desktop. |
| CGG-002 | Glass on: every element outside the composer and outside menus, popovers, dialogs, list boxes and tooltips gets a transparent background, no background image, no box shadow and no backdrop filter. Applied as a constructed stylesheet in `adoptedStyleSheets` in every document and frame; the page DOM is never modified. |
| CGG-003 | Glass off: the stylesheet is removed and the page renders normally. |
| CGG-004 | Glass toggles with Ctrl+Alt+G (default), the ⋯ menu and the tray. The state is remembered; a fresh install starts with glass on. The hotkey brings back a hidden or minimized window. |
| CGG-005 | Ctrl+Alt+C (default) shows the window, or hides it when it is the active window. The tray icon shows it. Only this build's actions (CGG-004, CGG-005) register global hotkeys. |
| CGG-006 | Optional text halo (default on): a text shadow whose color is the opposite brightness of each element's text color (relative color syntax), with a black fallback. |
| CGG-007 | Background tint 0–90% black behind the page while glass is on (default 0%). |
| CGG-008 | Page color scheme: Dark (default), System or Light, via WebView2 `PreferredColorScheme`. |
| CGG-009 | Keep on top (default off), from the pin button, the ⋯ menu and the tray. |
| CGG-010 | Window placement (restored bounds, maximized) and zoom persist. The first launch centers the window on its monitor at 560×780 DIP, shrunk to 90% of the work area if needed. Implausible saved bounds are ignored; off-screen bounds are pulled back by Windows. |
| CGG-011 | Top-level navigations stay in the window when they target ChatGPT (chatgpt.com, openai.com), are redirects or script-driven, or happen while the page is not ChatGPT (mid sign-in). Otherwise a user-initiated link opens in the default browser. New windows open in the default browser except sign-in popups. Only http, https and mailto addresses are ever handed to the shell. |
| CGG-012 | `glass.user.css` (≤ 256 KB) is appended to the glass stylesheet and reloaded live when it changes. ⋯ → Edit custom style creates it with instructions and opens it. |
| CGG-013 | Sign-in happens in the page; the app never handles credentials. The WebView2 profile lives in the app's local data folder. |
| CGG-014 | WebView2 failures recover: a renderer crash or hang reloads the page; a browser-process exit recreates the view; a missing runtime shows a message with a download link. |
| CGG-015 | The build has its own data folder (`OverpaneChatGlass`) and single-instance names, so it runs alongside a full Overpane build. A second launch shows the running window. |
| CGG-017 | In the website's own interface, "ChatGPT" reads "----": text nodes and the placeholder, aria-label and title attributes, including content added later. A page script does this in the top frame on chatgpt.com and openai.com only. Conversation turns (AI answers and the user's messages), the composer, conversation titles and code are never changed. An SVG wordmark (`svg[role=img]`) that follows a visually hidden copy of the name is replaced by that renamed text; other logos are unaffected. |
| CGG-018 | The program is shown as **RRStudio**: window title (taskbar, Alt+Tab), tray tooltip and "Show RRStudio" item, the hide notification, hotkey descriptions, the Settings window and About page, error dialogs, the exe's file description, the install folder and the Start-menu shortcut. The app, window and tray icon is `Assets/rrstudio.ico`, made from the user's 45×45 image (sizes 16–256; above 48 px it is upscaled). |
| CGG-019 | While glass is on, all page text uses Lucida Console: replies, the user's messages, the composer, the sidebar, menus and code blocks. Math keeps its own fonts. |
| CGG-020 | While glass is on, these are hidden: the header's New chat, Chat actions and Share buttons and the project breadcrumb; the user message's copy, share and edit buttons; the reply's read-aloud, share, regenerate and more buttons; the code block's word-wrap toggle and border; the composer's attach (+), dictate, voice and send buttons; the "can make mistakes" disclaimer; and web citations with their favicons. Enter still sends, and drag-and-drop or paste still attaches. |
| CGG-021 | While glass is on, the composer has no surface, border, outline, shadow or placeholder, and its controls are grayscale. |
| CGG-022 | While glass is on, a "_" marker sits where typing starts. In the one-line composer, the effort/model button sits to its left (CSS grid placement only; the multi-line composer keeps the site's own layout). |
| CGG-023 | The window draws subtle light-gray typed-character corner marks: " __" over "\|" at the top-left and "\|__" at the bottom-left (Lucida Console). |
| CGG-024 | While glass is on, the copy buttons of a reply and of its code blocks are invisible until that reply is hovered. |
| CGG-025 | While glass is on, no scrollbars or scroll arrows are shown; scrolling still works. |
| CGG-026 | While glass is on, nothing in a reply is bold. |
| CGG-027 | Resizing: an invisible 14 DIP resize band along every edge. Corner handles reach 28 DIP along both adjacent edges, at all four corners including the caption strip's top corners. The page is inset 14 DIP on the sides and bottom so the band never covers it. Caption buttons sit below the top band and clear of the top-right handle, and the rest of the strip still moves the window. Hit-testing comes from an own WM_NCHITTEST hook (`ResizeZones`) that runs before WindowChrome's. |
| CGG-028 | While glass is on, images the user uploaded (in sent messages, `[aria-label="User attachment"]`, and waiting in the composer) have square corners, are grayscale and are 70% opaque. |
| CGG-016 | The caption strip has no background. Its only buttons are pin, ⋯, minimize and hide, drawn as small black icons with no background in any state. They are visible only while the pointer is over the strip (or the ⋯ menu is open). The strip remains a drag handle while invisible. |

## Verification

- Automated: `dotnet test --solution Overpane.slnx` covers the link policy, the stylesheet and page script (including escaping of user CSS), default layout, settings defaults and persistence, hotkey availability, and the own-window composition helpers.
- Verified by the user on 2026-11-02 (Windows 11 26200, 3840×2160 at 150%, WebView2 156): sign-in, reading, typing, scrolling, clicking, both hotkeys, the ⋯ menu, keep on top, move, resize, minimize, hide/show ("everything works perfectly in terms of function").
- Verified by the agent with screenshots on the same machine: glass on/off by hotkey, typing in the composer, ⋯ → Exit with a clean watchdog shutdown and saved placement, the hover-only caption strip (CGG-016), and Settings → Hotkeys/About.
- Not verified: Windows 10, mixed-DPI moves, WebView2 process-failure recovery (CGG-014), sign-in with Google.
