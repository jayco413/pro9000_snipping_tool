# WPF Desktop Guidelines

Conventions specific to Snipping Tool Pro 9000, a WPF desktop app.

## 1. Project layout

- `SnippingToolPro9000` is the executable (WPF, `net10.0-windows10.0.19041.0`). It holds windows, views, editor controls and the composition root (`Services/AppServices.cs`).
- `SnippingToolPro9000.Platform` wraps every Windows API: screen capture, OCR, recording, media editing, global hotkeys, clipboard, share sheet and settings storage. It must stay free of view code.
- `SnippingToolPro9000.Domain` (`net10.0`, no Windows dependencies) holds all logic that can be tested without a desktop: geometry, file naming, OCR text composition, sensitive-text detection, undo/redo, GIF stitching, command-line and hotkey parsing, settings serialization.
- New logic that does not need a window or a Windows API belongs in Domain and gets unit tests in `Tests/SnippingToolPro9000.Domain.Tests`.

## 2. Build platform

- The executable and Platform projects build for x64 only. Always pass `-p:Platform=x64` when building those projects or the solution.

## 3. Look and feel

- The UI follows the Windows 11 Fluent look through WPF's `ThemeMode` (light, dark or system). Use the Fluent theme resources (`TextFillColorPrimaryBrush`, `AccentFillColorDefaultBrush` and so on) rather than hard-coded colors, except for the fixed annotation palettes.
- Shared button styles (`IconButton`, `IconToggle`, `TextButton`, `SwatchRadio`) live in `App.xaml`. Reuse them for new toolbar controls.

## 4. Coordinates and DPI

- The app is per-monitor DPI aware (v2). Captured images and overlay selections are kept in physical pixels (`PixelRect`, `PixelPoint`); convert to DIPs only at the view edge.
- Overlay windows are placed with `WindowPlacement.SetBounds` in physical pixels. Do not position them with WPF `Left`/`Top` alone.

## 5. Configuration

- Global hotkeys and the feedback URL are configured in `appsettings.json` (merged with `appsettings.{DOTNET_ENVIRONMENT}.json`). User preferences are stored separately in `%LOCALAPPDATA%\SnippingToolPro9000\settings.json` through `ISettingsStore`.
- Win+Shift+S and Win+Shift+R are reserved by Windows and cannot be registered with `RegisterHotKey`. Default hotkeys use Ctrl+Shift+Alt instead; Print Screen and Win+Shift+S/R are claimed only through the low-level keyboard hook (`ScreenshotKeyHook`), which runs on its own thread, keeps its key state logic in Domain (`ScreenshotKeyTracker`), and is controlled by user settings.

## 6. Manual verification

- UI behavior that unit tests cannot reach (overlay selection, recording, clipboard, share) must be checked by running the Release x64 build before a change is called complete. Record what was checked in the feature workspace implementation plan.
