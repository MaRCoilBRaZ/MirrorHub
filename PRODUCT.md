# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

Primary users are everyday Windows and Linux PC users who want to see or hear their phone (Android or iPhone/iPad) on their computer immediately—without installing a phone app, creating an account, paying a subscription, or wrestling with codecs, bitrates, and firewall rules. A secondary usage pattern is power-user daily use (running quietly from the system tray, audio-only background listening while gaming or working, multi-iPhone AirPlay, per-device profiles, and using the phone camera via OBS). Both groups benefit from a radical "connect and start" primary flow where technical depth stays hidden until explicitly requested.

## Product Purpose

MirrorHub brings two open-source mirroring engines—`scrcpy` for Android and `UxPlay` for iPhone/iPad—behind one clean, free desktop app on Windows and Linux. Success means a first-time user can connect an Android phone (USB or Wi-Fi QR/code) or select MirrorHub from iPhone Screen Mirroring and start mirroring or audio-only in seconds, with clear status and guided recovery when something blocks the connection (firewall, USB permissions, unsupported codec), while every advanced capability remains reachable without cluttering the main view.

## Positioning

A single, free, open-source (GPL-3.0), portable desktop hub for both Android and iPhone/iPad that requires zero companion app on the phone, bundles its engines on Windows (no separate setup), and leaves no background processes running on exit—replacing ad-ridden, laggy, paywalled proprietary mirroring apps with open protocols and guided simplicity.

## Operating Context

- **Runtime & UI stack:** Cross-platform desktop application built with Avalonia 11.3.23 on .NET 8 (`net8.0-windows` for Windows 10/11 and `net8.0` for Linux X11/Wayland). (`## Platform` records `web` as the closest non-mobile schema value; all UI is native desktop Avalonia XAML, not a browser page.)
- **External mirroring windows:** Mirroring video opens in external `scrcpy` (Android) and `UxPlay`/GStreamer (iPhone/iPad) windows, plus a separate `MirrorHub – Phone camera` window (`CameraWindow`). MirrorHub itself is the control hub, device/receiver manager, and tray companion.
- **Typical environments:** Home and desk setups—watching phone content on a larger monitor, listening to phone audio through PC headphones (audio-only mode while gaming/working), sharing up to 4 iPhones/iPads simultaneously, presenting or streaming via OBS virtual camera, or transferring APKs/files via drag-and-drop.
- **Background lifecycle:** Single-instance app with system tray icon, start-at-login / start-minimized / close-to-tray behavior, global keyboard shortcuts (Windows) or `--command` CLI bindings (Linux), and automatic log saving to `%AppData%\MirrorHub\mirrorhub.log` / `~/.config/MirrorHub/mirrorhub.log`.

## Capabilities and Constraints

- **Redesign scope:** Full UI redesign of the current desktop app (`MainWindow`, `CameraWindow`, and modal dialogs: `MessageDialog`, `Prompt`, `AppPicker`, QR pairing dialog) while keeping the external `scrcpy` and `UxPlay` engines and preserving every existing capability and behavior.
- **Android (`scrcpy` / `adb`):** USB and Wi-Fi mirroring (H.264 / H.265 / AV1 with automatic hardware-encoder fallback), quality presets (Balanced, Low latency, Best quality, Weak Wi-Fi + Custom), Audio only (Android 11+), Sound on both phone and PC (Android 13+, device-only fallback on older SDKs), mouse/keyboard control, `.mkv` recording, screenshots, QR/6-digit wireless pairing, one-click USB → Wi-Fi switch, per-device profiles with auto-mirror on connect, auto-reconnect, drag-and-drop APK install & file transfer, app launcher, Phone camera window (Android 12+, front/back, zoom, rotation, flip, mic, torch, OBS-ready).
- **iPhone / iPad (`UxPlay`):** AirPlay screen mirroring up to 4K (H.265), Audio only mode, 1–4 simultaneous receivers (`MirrorHub`, `MirrorHub 2`…), quality presets (Full HD, 1440p, 4K + Custom), Sound delay (ms) and Lowest latency (games), optional 4-digit PIN (automatic on Public networks on Windows), custom receiver name, `.mp4` recording, renderer selection with automatic fallback, pre-flight network/firewall checks with guided one-click fix on Windows and exact commands on Linux.
- **App-wide:** Live-apply settings (restarts active mirror/receiver 1 s after edits), notification-area tray menu including Restart, per-event desktop notifications, customizable global hotkeys (Windows) / copyable CLI commands (Linux), output folder picker, diagnostic log with Copy log.
- **Binding product constraints:**
  - UI language is English.
  - All existing functional capabilities must remain accessible and working; nothing is stripped out, only progressively disclosed.
  - Must run cleanly on both Windows and Linux under Avalonia 11 without OS-specific UI chrome breaking cross-platform parity.
  - Changes to external engines (`Scrcpy.cs`, `UxPlay.cs`, `Adb.cs`, `WatchedProcess.cs`, `Platform/*`) are out of scope unless needed to surface UI state cleanly.

## Brand Commitments

- **Name:** MirrorHub.
- **Voice:** Direct, plainspoken, reassuring English—clear labels and practical recovery hints instead of jargon (e.g., "Phone sound on the PC" rather than raw CLI flags).
- **Existing asset:** Application icon at `app.ico` (embedded as `avares://MirrorHub/app.ico`).
- **License & transparency:** Open source under GNU GPL v3.0; no upsells, paywalls, or telemetry.

## Evidence on Hand

- `README.md` — full feature inventory, quick-start guides, platform requirements, and CLI command list.
- `MainWindow.axaml`, `MainWindow*.cs` — current functional UI, quality presets, AirPlay pre-flight problem banner, device list, hotkeys, and log panel.
- `CameraWindow.axaml`, `CameraWindow.axaml.cs` — current phone camera controls.
- `Dialogs.cs` — current `MessageDialog`, `Prompt`, and `AppPicker` windows.
- `app.ico` — existing app icon.
- **Absences (do not fabricate):** No customer testimonials, user counts, telemetry metrics, or benchmark claims exist.

## Product Principles

1. **Connect and start first:** Opening the app should lead directly to connecting a device and starting mirroring or audio—never to a wall of configuration fields.
2. **Progressive disclosure over feature removal:** Every advanced parameter, profile, tool, and diagnostic log stays available and intact, but tucked behind clear secondary entry points so first-time users never feel overwhelmed.
3. **Guided recovery when things block:** Firewalls, USB permissions, missing encoders, and disconnected states explain what happened in plain language and put the fix right next to the message.
4. **Honest live state:** Whether a phone is plugged in, mirroring, playing audio-only, waiting for AirPlay, or restarting after a settings change should be legible at a glance.
5. **Quiet companion when not needed:** MirrorHub is meant to stay out of the way in the tray and vanish into the task once mirroring is running.
