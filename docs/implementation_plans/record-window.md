# Window recordings (plan and handoff)

## Objective

Let a screen recording target one window instead of a dragged rectangle. The recording follows the window: it keeps
recording when the window moves, leaves out windows that cover it, and ends (keeping the video) if the window closes.

## Branch

`feature/record-window` from `develop`, pull request into `develop`; released as 1.2.0.

## What it does

The recording overlay now shows **Window** next to Rectangle and Full screen (Shift+Left/Right cycles the three;
`--record window` starts in it). Clicking a window records that window through Windows Graphics Capture
(ScreenRecorderLib's `WindowRecordingSource`), so only the window's own pixels are recorded. The output keeps the
window's visible size at the start; a resized window is scaled to fit (`StretchMode.Uniform`). The red outline and
the toolbar poll the window every 100 ms and move with it; the outline hides while it is minimized; if the window is
closed the recording is stopped and saved (or the setup is canceled if recording never began).

## Where the code is

| Layer | Files | Role |
| --- | --- | --- |
| Domain | `Services/RecordingLayout` | Recordable modes, outline bounds, toolbar position (moved out of the toolbar view), monitor for a region |
| Domain | `Services/CommandLineParser` | `--record [rectangle\|window\|fullscreen]`; other modes become rectangle |
| Platform | `Recording/ScreenRecordingSession` | `StartWindow` beside `Start`; both share `Record` |
| Platform | `Recording/AudioEndpoints` | Counts active audio devices with `IMMDeviceEnumerator` (see the fix below) |
| Platform | `Windowing/WindowBounds` | Visible bounds (moved from `WindowEnumerator`), window state (visible, minimized, closed), repaint |
| App | `Views/OverlayWindow`, `Capture/OverlaySession`, `Capture/OverlayResult.TargetWindow` | Window button in record mode; the clicked window is passed on |
| App | `Services/RecordingController` | Window tracking, stop on close, warm-up, repaint at start |
| App | `Views/RecordingFrameWindow`, `Views/RecordingToolbarWindow` | `SetRegion` to follow the window; system-audio button disabled without an output device |

## Problems found on the VM

1. **Crash with no audio devices.** ScreenRecorderLib's `GetSystemAudioCaptureDevices` (and the `Default` audio
   sources) crash the process with an access violation in `ListAudioDevices` when the machine has no audio devices.
   This affected every recording, not just window mode. `AudioEndpoints` now counts devices through Windows first,
   and the library is only asked when one exists.
2. **Black start.** Windows Graphics Capture only delivers a frame when the window changes, and the first window
   capture in a process takes a while to start, so the first recording of a still window opened black for up to about
   3 s. Two changes fix it: the window is redrawn for the first second of recording (`WindowBounds.Repaint`), and the
   first time a window recording is set up in a session, a 1.5 s throwaway capture of the window runs while the
   toolbar waits for Start (`WarmUpWindowCapture`), so the real one starts warm. Repaint alone still left under a
   second of black in 2 of 3 runs; with the warm-up, 0 of 4.

## Checklist

- [x] Domain layout and parser, with unit tests (`RecordingLayoutTests`, `CommandLineParserTests`)
- [x] Platform window source, window state, audio device check
- [x] Overlay, controller, frame and toolbar following the window
- [x] User documentation, README, CHANGELOG
- [x] Release x64 build with zero warnings; domain tests pass
- [x] Live check on the Windows 11 VM (below)
- [x] Pull request into `develop`

## Validation

| Command | Result |
| --- | --- |
| `dotnet build SnippingToolPro9000.slnx -c Release -p:Platform=x64` | Pass, 0 warnings |
| `dotnet test Tests/SnippingToolPro9000.Domain.Tests` | Pass (291 tests, 17 new) |
| `python -m vm_gui_test run tools/vm-gui-test/record-window.json` | 15/15, four runs in a row |

The VM check (`tools/vm-gui-test/record-window.json`, see its README) records Notepad while a topmost window covers
it and while it is moved, then reads the MP4's frames with OCR: the video is the window's visible size (490x374 for
a 500x380 window, the rest being Windows 11's invisible border), every frame from 0.5 s shows Notepad's text, and no
frame shows the covering window. It also checks that closing the window saves the recording and that rectangle
recordings still have the dragged size. Screenshots taken during the run showed the outline and toolbar following the
moved window.

**Not live-verified:** recording audio from a window (the VM has no audio devices; audio code is unchanged), a window
moved to another monitor (the VM has one), and resizing a window while recording.
