# WORKLOG

> **Append-only, newest first.** One entry per session.
>
> Template:
> ```
> ## YYYY-MM-DD — <short title>
> **Agent:** <tool/model> · **Branch/PR:** <…>
> - Done: …
> - Decisions: … (ADR-NNNN if any)
> - Requirement IDs touched: …
> - Verified: … / Not verified: …
> - Follow-ups: …
> ```

## 2026-11-02 — Project bootstrap (M0)
**Agent:** Claude Code (Opus 5.5) · **Branch:** `main` (initial commit)

- **Done:**
  - Researched WindowTop's public material for the three in-scope features:
    - the website feature pages and FAQ;
    - the GitHub README;
    - every release note from v3.2 to 5.32.6;
    - key issues (#104, #133, #303, #313, #324);
    - screenshots of the toolbar settings, hotkeys settings, crop selector, PiP context menu and Smart Transparency popup.
  - Wrote `docs/research/reference-behavior.md` (the evidence base) and the specs `docs/spec/00…04`, with stable IDs and acceptance tests.
  - Wrote the architecture doc, ADRs 0001–0006, and the spike plan (SPIKE-01…07).
  - Wrote the agent operating files: AGENTS.md, CLAUDE.md, the `docs/agent/*` files, and `.claude` commands.
  - Scaffolded the solution: Core, Platform (CsWin32), App (WPF tray), and Core.Tests (xUnit v3). Also central package management, `.editorconfig`, and CI.
- **Decisions:**
  - Product name **Overpane**, to avoid using the reference's brand.
  - Stack: .NET 10 + WPF + CsWin32 (ADR-0002).
  - PiP rendering via DWM thumbnails (ADR-0003).
  - Glass pipeline: WGC → D3D11 compute → overlay (ADR-0004, proposed).
  - Crash safety: journal + watchdog (ADR-0005).
  - Elevation via an on-demand helper (ADR-0006).
  - Reference ambiguities A1–A7 resolved; see the research doc.
- **Requirement IDs touched:** spec authoring only. Settings defaults encoded for AOT-010/011/021, PIP-003/004/011/036/037/040/043/044/050, CROP-007, GLASS-030 and SHELL-020/021/031/033/055/090.
- **Verified:** CI build and tests on `windows-latest` (see the Actions tab).
- **Not verified:** no local build, because the .NET SDK is not installed on the dev machine.
- **Follow-ups:** M1 per STATUS.md.
