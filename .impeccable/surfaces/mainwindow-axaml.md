---
version: 1
slug: "mainwindow-axaml"
primary_target: "MainWindow.axaml"
related_targets: ["CameraWindow.axaml","App.axaml","Dialogs.cs"]
---

# Surface Brief: MainWindow & App UI

- **Scope:** `MainWindow.axaml`, `App.axaml`, `Dialogs.cs`
- **Visitor mode:** Operate (cross-platform desktop control hub for Windows & Linux in Avalonia 11)
- **Audience & primary task:** Everyday Windows/Linux users connecting an Android phone or iPhone/iPad and starting screen mirroring or audio-only in one click, while keeping advanced controls, device profiles, tools, and diagnostic logs available via progressive disclosure.
- **Constraints:** Preserve 100% of existing capabilities, live-apply settings, tray integration, and cross-platform parity. Future Light/Dark theme switching will build on the named brush resources in `App.axaml`.

## Direction contract

THESIS: MirrorHub replaces cluttered multi-checkbox mirroring panels with a calm dark-neutral (`#202020`/`#262626`) guided connect-and-start workspace framed by stepped section-colored divider tabs; it refuses both neon gamer dashboards and sterile default form walls.

OWN-WORLD: Neutral Fluent-dark shell (`#202020` ground, `#262626` active sheet, `#2E2E2E` cards, `#3B3B3B` borders), stepped Acetate divider tabs (`#0E7C7B` Android, `#D95D24` iPhone/iPad, `#2563EB` Camera, `#526072` Settings), Nordic high-contrast text (`#F8FAFC`/`#E2E8F0`/`#A3B0C0`), Braun-sized primary buttons (`46px` height, section-colored only on the main action), and neutral secondary buttons whose borders illuminate in the section's bright tint on hover.

STORY: Opening the app immediately tells a first-time user whether a phone is ready, what happens when they click Start, or how to connect via USB/QR/AirPlay—while power users expand Quality, Tools, Advanced settings, or Diagnostic log on demand.

FIRST VIEWPORT: 192px left stepped colored tab rail (`Android`, `iPhone / iPad`, `Phone camera`, `Settings`, plus bottom `Diagnostic log` toggle) flush against the neutral `1px`-bordered `WorkSheet`; Android opens directly onto the selected device heading, ready badge, bilateral `Phone → PC` route strip, Braun-sized `Start mirroring` (teal) + `Audio only` + `Stop` (neutral hover-glow), and collapsed `Quality & Options`, `Connection & Tools`, and `Advanced settings` drawers; `Phone camera` switches inline inside `WorkSheet`.

FORM: User-synthesized Acetate Tab Manual (`rw-manual-acetate-tab-board`) anchored on Fluent Dark ground (`canon`), Nordic contrast (`assigned`, #3), and Braun button sizing (`model-pick`, #1); `seed:d92ef2e571340450`.

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance
