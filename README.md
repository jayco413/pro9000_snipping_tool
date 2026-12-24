# Snipping Tool Pro 9000

[![CI](https://github.com/jayco413/pro9000_snipping_tool/actions/workflows/ci.yml/badge.svg)](https://github.com/jayco413/pro9000_snipping_tool/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

<img src="Assets/AppIcon-512.png" alt="Snipping Tool Pro 9000 icon" width="96" align="right" />

A Windows desktop app for taking screenshots and screen recordings, marking them up and sharing them.
Written in C# with WPF on .NET 10.

> Snipping Tool Pro 9000 is an independent open-source project. It is not affiliated with, endorsed by or
> sponsored by Microsoft. Windows is a trademark of the Microsoft group of companies.

## Screenshots

![The editor with a snip marked up with the highlighter, pen and a rectangle](docs/screenshots/editor-markup.png)

| Scrolling window snip: the overlay outlines the part that scrolls | The result: the whole document in one tall image |
|---|---|
| ![Capture overlay in scrolling-window mode over Notepad](docs/screenshots/capture-overlay.png) | ![The editor showing a scrolling capture of a whole document](docs/screenshots/scrolling-result.png) |

## Why

A screenshot tool you can read, change and extend: every capture opens in a tab instead of replacing the last one,
text and colors are captures of their own, and everything runs locally with no account and no telemetry.

## Features

- **Snips**: rectangle, freeform, window, full screen and scrolling window (scrolls a window to the end and joins it
  into one tall image), with optional 3/5/10-second delay.
- **Markup**: pen, highlighter, eraser, shapes and emoji, ruler with snapping, crop, zoom, undo/redo.
- **Tabs**: each capture opens in its own tab; drag tabs between windows; your session is kept.
- **Screen recording** of an area, a window (follows it as it moves; windows over it are left out) or the full
  screen, to MP4 with microphone and system audio, trim, GIF export, and compression to a file size (for
  example under 25 MB).
- **Text extractor** and **Text actions** using on-device OCR, with Quick redact for emails and phone numbers.
- **Color picker** that copies HEX, RGB or HSL.
- Optional use of **Print Screen**, **Windows+Shift+S** and **Windows+Shift+R** while the app runs.
- Global hotkeys, notification-area icon and command-line switches.

The full user guide is in [User Documentation](User%20Documentation/SnippingToolPro9000/INDEX.md).

## Install

Requires Windows 10 version 2004 (build 19041) or later, x64. Both downloads are self-contained; no .NET install is
needed.

From the [latest release](https://github.com/jayco413/pro9000_snipping_tool/releases/latest):

- **Installer**: `SnippingToolPro9000-<version>-Setup.msi` installs for all users, adds a Start menu shortcut, starts
  the app at sign-in and turns on the screenshot keys. Install with `msiexec /i SnippingToolPro9000-<version>-Setup.msi TAKEOVERKEYS=0`
  to leave the keys alone. See [Installing](User%20Documentation/SnippingToolPro9000/Installing.md).
- **Portable**: unzip `SnippingToolPro9000-<version>-win-x64.zip` anywhere and run `SnippingToolPro9000.exe`.

Each asset has a `.sha256` file for verification. The binaries are not code-signed, so Windows SmartScreen may
warn on first run.

## Usage

- **Ctrl+Shift+Alt+S**: new snip · **Ctrl+Shift+Alt+R**: new recording · **Ctrl+Shift+Alt+T**: text extractor ·
  **Ctrl+Shift+Alt+C**: color picker (hotkeys are configurable in `appsettings.json`).
- After a snip, the image is on the clipboard and open in the editor; save with **Ctrl+S**.

See [Capturing Screenshots](User%20Documentation/SnippingToolPro9000/Capturing%20Screenshots.md),
[Editing and Markup](User%20Documentation/SnippingToolPro9000/Editing%20and%20Markup.md),
[Screen Recording](User%20Documentation/SnippingToolPro9000/Screen%20Recording.md) and
[Settings and Shortcuts](User%20Documentation/SnippingToolPro9000/Settings%20and%20Shortcuts.md).

## Build from source

Requirements: Windows 10/11 x64 and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/jayco413/pro9000_snipping_tool.git
cd pro9000_snipping_tool
dotnet build SnippingToolPro9000.slnx -c Release -p:Platform=x64
dotnet test Tests/SnippingToolPro9000.Domain.Tests -c Release
dotnet run --project SnippingToolPro9000 -c Release
```

Build the MSI (WiX 5 comes from NuGet; it publishes the app self-contained first):

```powershell
dotnet build Installer/SnippingToolPro9000.Installer.wixproj -c Release
# -> Installer/bin/Release/SnippingToolPro9000-Setup.msi
```

## Project layout

| Path | What |
|---|---|
| `SnippingToolPro9000/` | WPF app: windows, editor, capture overlay, tray icon. |
| `SnippingToolPro9000.Domain/` | Platform-independent models and services (settings, tabs, file naming, GIF planning). |
| `SnippingToolPro9000.Platform/` | Windows services: screen capture, recording (ScreenRecorderLib), OCR, keyboard hook, storage. |
| `Tests/SnippingToolPro9000.Domain.Tests/` | xUnit tests. |
| `tools/vm-gui-test/` | Opt-in real-desktop test of scrolling capture on a Windows VM, and the README screenshots. |
| `Installer/` | WiX 5 MSI project. |
| `User Documentation/` | End-user guide. |

## Contributing

Contributions are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md) and the [Code of Conduct](CODE_OF_CONDUCT.md).
Report security issues privately as described in [SECURITY.md](SECURITY.md).

## License

[MIT](LICENSE) © Slade Digital, LLC. Third-party packages keep their own licenses (notably
[ScreenRecorderLib](https://github.com/sskodje/ScreenRecorderLib), MIT).
