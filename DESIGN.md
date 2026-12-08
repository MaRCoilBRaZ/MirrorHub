---
name: MirrorHub
description: Cross-platform dark-neutral desktop control hub for Android (scrcpy) and iPhone/iPad (UxPlay) with stepped section-colored divider tabs.
colors:
  bg-ground: "#202020"
  bg-sheet: "#262626"
  bg-card: "#2E2E2E"
  bg-recessed: "#232323"
  bg-log: "#1A1A1A"
  border-subtle: "#3B3B3B"
  border-control: "#4A4A4A"
  text-primary: "#F8FAFC"
  text-body: "#E2E8F0"
  text-muted: "#A3B0C0"
  android-accent: "#0E7C7B"
  android-hover: "#0C6B6A"
  android-pressed: "#095958"
  android-glow: "#2DD4BF"
  airplay-accent: "#C24D18"
  airplay-hover: "#A84012"
  airplay-pressed: "#8F350D"
  airplay-glow: "#FB923C"
  camera-accent: "#2563EB"
  camera-hover: "#1D4ED8"
  camera-pressed: "#1E40AF"
  camera-glow: "#60A5FA"
  settings-accent: "#4B5869"
  settings-hover: "#3E4A59"
  settings-pressed: "#333D4B"
  settings-glow: "#94A3B8"
  status-success: "#34D399"
  status-warning: "#FBBF24"
  status-error: "#F87171"
  status-error-text: "#FECACA"
typography:
  headline:
    fontFamily: "Segoe UI, system-ui, -apple-system, sans-serif"
    fontSize: "26px"
    fontWeight: 700
    lineHeight: 1.2
    letterSpacing: "-0.02em"
  title:
    fontFamily: "Segoe UI, system-ui, -apple-system, sans-serif"
    fontSize: "15px"
    fontWeight: 600
    lineHeight: 1.35
    letterSpacing: "0em"
  body:
    fontFamily: "Segoe UI, system-ui, -apple-system, sans-serif"
    fontSize: "13.5px"
    fontWeight: 400
    lineHeight: 1.45
    letterSpacing: "0em"
  label:
    fontFamily: "Segoe UI, system-ui, -apple-system, sans-serif"
    fontSize: "12.5px"
    fontWeight: 500
    lineHeight: 1.3
    letterSpacing: "0em"
  mono:
    fontFamily: "Consolas, DejaVu Sans Mono, Liberation Mono, monospace"
    fontSize: "12px"
    fontWeight: 400
    lineHeight: 1.4
    letterSpacing: "0em"
rounded:
  sm: "6px"
  btn: "7px"
  md: "8px"
  lg: "10px"
  sheet: "12px"
  pill: "999px"
spacing:
  xs: "6px"
  sm: "12px"
  md: "16px"
  lg: "22px"
  xl: "28px"
components:
  button-primary:
    backgroundColor: "{colors.android-accent}"
    textColor: "#FFFFFF"
    typography: "{typography.title}"
    rounded: "{rounded.btn}"
    padding: "12px 24px"
    height: "46px"
  button-primary-hover:
    backgroundColor: "{colors.android-hover}"
  button-secondary-main:
    backgroundColor: "#242424"
    textColor: "{colors.text-primary}"
    typography: "{typography.title}"
    rounded: "{rounded.btn}"
    padding: "12px 20px"
    height: "46px"
  button-secondary:
    backgroundColor: "#252525"
    textColor: "{colors.text-body}"
    typography: "{typography.label}"
    rounded: "{rounded.sm}"
    padding: "7px 14px"
    height: "34px"
  nav-tab:
    backgroundColor: "{colors.android-accent}"
    textColor: "#FFFFFF"
    typography: "{typography.body}"
    rounded: "{rounded.md}"
    padding: "13px 16px"
  card-focal:
    backgroundColor: "{colors.bg-card}"
    textColor: "{colors.text-body}"
    rounded: "{rounded.lg}"
    padding: "22px"
---

# Design System: MirrorHub

## Overview

**Creative North Star: "The Tabbed Dark Workbench"**

MirrorHub is a cross-platform desktop utility built on Avalonia 11 (`net8.0-windows` and `net8.0`) that pairs a calm, non-black dark-neutral workspace with stepped, color-coded section tabs inspired by physical reference divider boards. Every screen prioritizes an immediate connect-and-start workflow: opening the app reveals device readiness, the bilateral Phone-to-PC route, and one unmistakable primary action, while technical controls, device tools, and diagnostic logs remain tucked inside collapsible drawers.

The system refuses both neon gamer dashboards and flat, form-heavy configuration walls.

**Light / Dark themes.** The user picks *Same as system*, *Light* or *Dark* (Settings → Appearance, or the sun/moon button next to "Diagnostic log"); Dark is the default. Every themed brush is defined twice in the `ThemeDictionaries` of `App.axaml` under the same key, and every reference is a `DynamicResource`, so the theme switches live. The hex values in this document describe the Dark palette. The Light palette uses light neutral surfaces (`#F0F0F0` ground, `#FAFAFA` sheet, `#FFFFFF` cards), dark slate ink (`#0F172A` / `#1E293B` / `#52606F`), darker section glows so accent text stays readable (`#0F766E`, `#C2410C`, `#1D4ED8`, `#475569`) and pale banners (amber `#FEF3C7`, red `#FEE2E2`). Section accent fills are the same in both themes. Colors set from C# go through `AppTheme.SetResource` (`Theme.cs`), never a hard-coded brush.

**Key Characteristics:**
- Non-black Fluent-dark neutral surfaces layered from deep frame to elevated card without drop shadows.
- Stepped colored navigation tabs along the left edge (`Android`, `iPhone / iPad`, `Phone camera`, `Settings`) inside a calm, neutral `1px` bordered working sheet.
- Generous 46px primary action buttons where only the single main action carries saturated section color, while neutral secondary buttons illuminate their borders in the section's bright tint on hover.
- Progressive disclosure by default: Quality & Options, Connection & Tools, Advanced settings, and the Diagnostic log stay collapsed until needed.

## Colors

The palette pairs neutral dark-charcoal work surfaces with four distinct, WCAG AA-verified (`>= 4.5:1` with white text) section accents and high-contrast Nordic typography.

### Primary
- **Deep Teal** (`#0E7C7B`, hover `#0C6B6A`, pressed `#095958`, hover-glow `#2DD4BF`): Owns the Android section tab, primary Start mirroring button, and Android focus/checked/hover-glow states.
- **Oxide Orange** (`#C24D18`, hover `#A84012`, pressed `#8F350D`, hover-glow `#FB923C`): Owns the iPhone / iPad AirPlay tab, primary Start receiver button, and AirPlay focus/checked/hover-glow states.

### Secondary
- **Cobalt Blue** (`#2563EB`, hover `#1D4ED8`, pressed `#1E40AF`, hover-glow `#60A5FA`): Owns the Phone camera section tab, primary Start camera button, and Camera focus/checked/hover-glow states.
- **Cool Slate** (`#4B5869`, hover `#3E4A59`, pressed `#333D4B`, hover-glow `#94A3B8`): Owns the Settings tab and Settings focus/checked/hover-glow states.

### Neutral
- **Workbench Ground** (`#202020`): Outer window frame, modal dialog background, and sidebar backing.
- **Working Sheet** (`#262626`): Main active section surface with a subtle `1px` neutral border (`#3B3B3B`).
- **Elevated Card** (`#2E2E2E`): Focal device/receiver cards and Expander drawer headers.
- **Recessed Control** (`#232323`): Text inputs, combo boxes, list boxes, and route-strip pills.
- **Diagnostic Log Surface** (`#1A1A1A`): Collapsible bottom log drawer container.
- **Subtle & Control Borders** (`#3B3B3B` / `#4A4A4A`): Resting borders for cards, expanders, and neutral secondary buttons.
- **Nordic Text Hierarchy** (`#F8FAFC` primary headings, `#E2E8F0` body/labels, `#A3B0C0` secondary hints): High-contrast legible ink across all dark surfaces.
- **Semantic Status** (`#34D399` ready, `#FBBF24` warning/amber notice, `#F87171` error, `#FECACA` error banner text): Used strictly for live connection states, codec notices, and AirPlay pre-flight errors.

### Named Rules
**The One Colored Action Rule.** Within any view, only the single primary action button (`Start mirroring`, `Start receiver`, `Start camera`, or modal primary confirm) uses the saturated section fill. All secondary buttons remain neutral dark and communicate interactivity via bright border illumination on pointer hover.

**The Stepped Tab Ownership Rule.** Each top-level domain (`Android`, `iPhone / iPad`, `Phone camera`, `Settings`) owns one saturated divider color on the left rail, while the working sheet stays neutral (`#262626` with a subtle `1px` `#3B3B3B` border) so the content never feels boxed in by color.

## Typography

**Display & UI Font:** `Segoe UI, system-ui, -apple-system, sans-serif` (native OS sans on Windows and Avalonia default sans fallback on Linux)
**Monospace Font:** `Consolas, DejaVu Sans Mono, Liberation Mono, monospace`

**Character:** Clean, unadorned desktop utility typography using a single native UI sans family with clear weight and size steps; monospace is reserved strictly for diagnostic logs and Linux CLI command snippets.

### Hierarchy
- **Headline** (`700`, `26px`, line-height `1.2`, tracking `-0.02em`): Section titles and active device names (`Pixel 8`, `iPhone / iPad`, `Phone camera`, `Settings`).
- **Title** (`600`, `15px`, line-height `1.35`): Card section headings (`Startup`, `Notifications`), primary button labels, and AirPlay live status.
- **Body** (`400`, `13.5px`, line-height `1.45`): Checkboxes, route-strip text, empty-state guidance, and form labels.
- **Label** (`500`, `12.5px`, line-height `1.3`): Status pills, preset summaries, compact utility buttons, and muted explanatory hints.
- **Mono** (`400`, `12px`, line-height `1.4`): Diagnostic log entries and copyable `--command` strings.

## Layout

The main window (`1040x700` default, `860x580` minimum) splits into a fixed `192px` stepped left navigation rail and a fluid working sheet (`WorkSheet`) constrained to a `760px` max content width with `28px` horizontal and `24px` vertical padding. A collapsible bottom `Diagnostic log` drawer (`176px` height) spans the full width below the workspace when opened. `CameraWindow` (`600px` wide, height-to-content) and modal dialogs reuse the same sheet, card, and button spacing rhythm (`16px` vertical section spacing, `12px` inline button spacing).

### Named Rules
**The Connect-and-Start Surface Rule.** The default viewport contains only connection state, the bilateral route strip, and primary Start/Audio/Stop controls. Multi-field configuration, device tools, and logs stay collapsed inside Expander drawers until expanded.

## Elevation & Depth

Depth is conveyed entirely through flat tonal layering and crisp 1px/2px borders rather than drop shadows: outer frame (`#202020`) → working sheet (`#262626`) → elevated card (`#2E2E2E`) → recessed input/pill (`#232323`). Focus, selection, and hover elevation shift border color to the section's bright glow tint (`#2DD4BF`, `#FB923C`, `#60A5FA`, `#94A3B8`) instead of casting blurred halos.

### Named Rules
**The Flat-Tonal Elevation Rule.** Surfaces are flat at rest with zero drop shadows; depth steps up by lightness (`#202020` → `#262626` → `#2E2E2E`) and interactive affordance responds via crisp border illumination.

## Shapes

- **Working Sheet:** Generous outer rounding (`12px` radius) with a subtle `1px` neutral border (`#3B3B3B`).
- **Cards:** Soft structural rounding (`10px` radius) with `1px` subtle borders (`#3B3B3B`).
- **Inputs & Expanders:** Compact control rounding (`6px`–`8px` radius).
- **Primary & Secondary Main Buttons:** Tactile `7px` radius at `46px` minimum height.
- **Stepped Nav Tabs:** Left-only rounded tab geometry (`8px 0 0 8px`) that steps flush into the working sheet when active (`Margin 6px` left) and recesses when inactive (`Margin 18px` left).
- **Status & Route Badges:** Full pill (`999px` radius) for status indicators and `8px` radius for the bilateral route strip.

## Components

### Buttons
- **Primary (`Button.Primary.*`):** `46px` min-height, `12px 24px` padding, `7px` radius, bold `15px` white text over section accent fill (`#0E7C7B`, `#C24D18`, `#2563EB`, `#4B5869`), darkening cleanly on `:pointerover` and `:pressed`, and dimming to `0.45` opacity on `:disabled`.
- **Secondary Main (`Button.SecondaryMain`):** `46px` min-height, `12px 20px` padding, `7px` radius, neutral `#242424` fill with `1.5px` `#4A4A4A` border; illuminates border in the active section's bright glow tint on `:pointerover` and depresses to `#1C1C1C` on `:pressed`.
- **Compact Secondary (`Button.Secondary`):** `34px` min-height, `7px 14px` padding, `6px` radius, neutral `#252525` fill with `1px` `#454545` border and section-scoped hover border illumination.
- **Dialog Primary (`Button.DialogPrimary`):** `34px` min-height, `7px 16px` padding, `6px` radius so modal primary actions align vertically with `Button.Secondary` cancel buttons.

### Navigation (`Button.NavTab`)
- Stepped left-rail divider tabs (`8px 0 0 8px` radius, `13px 16px` padding). Active tabs sit flush against `WorkSheet` (`6px` left margin, `1.0` opacity, bold); inactive tabs recess (`18px` left margin, `0.90` opacity) and slide slightly left (`12px` margin) on hover. `Phone camera` carries a subtle external-window vector icon to signal opening `CameraWindow`.

### Cards & Expanders
- Elevated `#2E2E2E` containers (`10px` radius for cards, `8px` radius for Expanders) with `#3B3B3B` borders. Expander headers inherit `#2E2E2E` dark surfaces and illuminate their borders in the active section glow color on hover.

### Inputs & Selection Controls
- Recessed `#232323` background with `#4A4A4A` borders (`6px` radius). Focus borders, checked `CheckBox` fills, checked `RadioButton` rings, and selected `DeviceList` rows bind to the active section's accent/glow tokens rather than falling back to OS default blue.

### Status & Notice Banners
- Full-bordered alert boxes (`8px` radius, `12px 9px` padding): dark amber (`#2D2212` bg, `#92400E` border, `#FDE68A` text) for actionable Android notices and codec fallbacks; dark vermilion (`#34191B` bg, `#991B1B` border, `#FECACA` text) for AirPlay pre-flight failures with inline recovery buttons.
- **Update card** (`UpdateCard`, bottom of the left rail above *Diagnostic log*): shown only when a new version is downloaded ("Update ready" → `Restart to update`) or available on Linux / non-installed builds ("Update available" → `Download…`). Neutral sheet surface (`BgSheetBrush`, `BorderSubtleBrush` `1px`, `8px` radius, `12px 10px` padding), a `7px` `StatusActiveBrush` dot, and one compact `Button.DialogPrimary`: positive news, so never the amber notice colors. It stays visible in every section and mirrors the action in *Settings → Updates* and the tray menu.

## Do's and Don'ts

### Do:
- **Do** keep every primary view focused on connection status, the Phone → PC route, and the single colored Start action, tucking secondary options into collapsed Expanders.
- **Do** override `:pointerover`, `:pressed`, and `:disabled` on `/template/ ContentPresenter#PART_ContentPresenter` in `App.axaml` so Avalonia `FluentTheme` never flashes grey on custom buttons.
- **Do** use drawn vector `<Path>` geometry for all UI icons (Play, Audio, Stop, Chevrons, External window) and named brush resources for all colors.

### Don't:
- **Don't** color secondary buttons (`Audio only`, `Stop`, pairing, tools) with saturated fills; keep them neutral dark with hover border illumination.
- **Don't** use pure `#000000` black backgrounds, drop shadows, one-sided border stripes on rounded boxes, or eyebrow kickers above headings.
- **Don't** let `FluentTheme` default blue bleed into checkboxes, radio buttons, text-box focus rings, or list selections inside teal/orange/slate sections.
