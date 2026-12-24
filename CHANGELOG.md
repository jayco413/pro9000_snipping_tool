# Changelog

All notable changes to this project are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.3.0] - 2026-12-23

### Added

- Compress a recording to a file size: click **Compress** on a video tab, type a size in MB (or pick 10, 25, 50 or
  100 MB), then save or copy a copy that is at or under it. Works on the trimmed part too. The picture size, then the
  frame rate, are lowered as needed, and the file is encoded again if the encoder overshoots.
- VM GUI test for compressing (`tools/vm-gui-test/compress-video.json`).

### Changed

- The video tools on a narrow window show only their icons, so they no longer run into the buttons on the right.

## [1.2.0] - 2026-12-23

### Added

- Window recordings: pick **Window** on the recording overlay and click a window. The recording follows the window
  as it moves, leaves out windows that cover it, and stops (keeping the video) if the window is closed. Also
  `--record window` (and `--record rectangle|fullscreen`).
- VM GUI test for recordings (`tools/vm-gui-test/record-window.json`).

### Fixed

- Starting a recording on a PC with no audio devices (such as a virtual machine) closed the app. The microphone and
  system audio buttons are now grayed out when there is no such device.

## [1.1.0] - 2026-12-14

### Added

- Scrolling window snips: click the part of a window that scrolls, and it is scrolled to the end and joined into one
  tall image. Works in text editors and in web browsers (tested in Edge and Chrome); press Esc to stop early. Also
  `--snip scrolling`.
- README screenshots.

### Changed

- The portable zip no longer includes debug symbols (`.pdb`) or `createdump.exe`.

## [1.0.0] - 2026-12-12

First public, open-source release (MIT). Versions 0.1.0-0.2.2 were private builds.

### Added

- Screenshots: rectangle, freeform, window and full-screen snips, with 3/5/10-second delays.
- Editor with pen, highlighter, eraser, shapes and emoji, ruler, crop, zoom, undo/redo; save as PNG, JPEG, GIF,
  BMP or TIFF; copy and share.
- Tabbed windows: every capture opens in a tab; tabs can be moved between windows; the session is kept.
- Screen recording to MP4 with microphone and system audio, pause/resume, trim and GIF export.
- Text extractor and Text actions (on-device OCR) with Quick redact; color picker with HEX/RGB/HSL.
- Optional takeover of Print Screen, Windows+Shift+S and Windows+Shift+R while the app runs.
- Notification-area icon, global hotkeys and command-line switches.
- WiX 5 MSI installer and a portable self-contained win-x64 zip, both built by the release workflow.

### Changed

- Documentation and UI text describe the app on its own terms; the "Differences" page is now
  [Not Yet Included](User%20Documentation/SnippingToolPro9000/Not%20Yet%20Included.md).
- The installer's publisher (Manufacturer) is now Slade Digital, LLC.

[Unreleased]: https://github.com/jayco413/pro9000_snipping_tool/compare/v1.3.0...HEAD
[1.3.0]: https://github.com/jayco413/pro9000_snipping_tool/compare/v1.2.0...v1.3.0
[1.2.0]: https://github.com/jayco413/pro9000_snipping_tool/compare/v1.1.0...v1.2.0
[1.1.0]: https://github.com/jayco413/pro9000_snipping_tool/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/jayco413/pro9000_snipping_tool/releases/tag/v1.0.0
