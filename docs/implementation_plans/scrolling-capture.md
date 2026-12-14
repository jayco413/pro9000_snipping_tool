# Scrolling window capture (plan and handoff)

## Objective

Add a **Scrolling window** snip mode: click the part of a window that scrolls, and the app scrolls it top to bottom,
capturing as it goes, and stitches the captures into one tall image that is handled like any other snip.

## Branch

`feature/scrolling-capture` from `develop`. No pull request yet.

## What it does

Pick **Scrolling window** on the overlay toolbar (the last mode button), from the main window's **Mode** list, with
Shift+Left/Right in the overlay, or with `--snip scrolling`. Point at a window: the overlay outlines the part that
scrolls, usually a child window such as a browser page or an editor's text area. Click it, and the app:

1. scrolls it to the top with the mouse wheel,
2. scrolls down step by step, capturing the area each time,
3. stitches the captures into one tall image, which then goes through the normal snip path (clipboard, border,
   auto-save, new editor tab).

It stops at the end of the content, at 20,000 px, after 500 steps, or when Esc is pressed. Whatever was captured up
to then is kept. User docs: `User Documentation/SnippingToolPro9000/Capturing Screenshots.md` ("Scrolling window
snips").

## Where the code is

| Layer | Files | Role |
| --- | --- | --- |
| Domain | `Models/PixelFrame`, `ScrollTarget`, `ScrollMatch`, `ScrollMatchKind`, `CaptureMode.Scrolling` | Data types |
| Domain | `Services/ScrollOffsetFinder` | Lines up two frames: fixed header/footer rows, then how far the content moved. Hashes rows over the span of changed columns, less a narrow trailing scrollbar strip (≤ 48 px). Ignores blank rows; needs 85% of non-blank overlapping rows to match. |
| Domain | `Services/ScrollStitcher` | Appends only newly revealed rows; first frame's header and last frame's footer appear once. |
| Domain | `Services/ScrollStepPlanner` | Wheel notches per step: aims to move 40% of the scrolling band. |
| Domain | `Services/ScrollTargetSelector` | Innermost child window under the click that is at least 100×100. |
| Platform | `Capture/ScrollTargetLocator` | Walks child windows with `ChildWindowFromPointEx`. |
| Platform | `Input/ScrollInput` | `SendInput` wheel events at the click point; Esc check with `GetAsyncKeyState`. |
| Platform | `Capture/ScrollingCapturer` | The loop: wait for each scroll to start and then settle, stitch, adapt the step, and recover from overshoot. |
| App | `Views/OverlayWindow`, `Capture/OverlayResult`, `Services/AppController`, `Services/AppServices`, `Views/EditorWindow` | Button, hover outline, routing; `FinishSnip` was split out of `HandleSnip` so both paths share it. |

## Checklist

- [x] Domain models and services, with unit tests
- [x] Platform interop, locator, input, capturer
- [x] Overlay, controller, Mode list, services wiring
- [x] User documentation, README, CHANGELOG
- [x] Release x64 build with zero warnings; domain tests pass
- [x] Live check in Notepad (see below)
- [ ] Live check of overshoot recovery and other apps (see Next steps)
- [ ] Pull request into `develop`

## Validation

| Command | Result |
| --- | --- |
| `dotnet build SnippingToolPro9000.slnx -c Release -p:Platform=x64` | Pass, 0 warnings |
| `dotnet test Tests/SnippingToolPro9000.Domain.Tests -c Release` | Pass, including 19 new scrolling tests (`ScrollFrames.cs` renders synthetic scrolled windows) |

### Live check (Release x64, Notepad, 300-line file)

- The overlay outlined Notepad's text area, not its toolbar or status bar, so target selection works.
- First run: some lines were missing and capture stopped early. There were two bugs:
  1. The offset finder hashed only the widest run of changed columns. Columns that never change (text that starts
     the same way on every line) split off the line numbers, and the rest lined up at a wrong offset. Fixed by
     hashing the whole changed span, less a trailing scrollbar strip. Regression test:
     `ColumnsThatNeverChange_DoNotHideTheColumnsThatTellRowsApart`.
  2. Two matching captures taken before the app reacted to the wheel looked settled and unchanged, so capture
     ended. Fixed by waiting for a change (up to 800 ms) before waiting for it to settle.
- After the fixes, lines 1–300 were captured with no gaps.
- **Not live-verified:** overshoot recovery. When a multi-notch step doesn't line up, the capturer scrolls back and
  retries with half the notches. It was added because Notepad speeds up quick wheel bursts (5 notches moved 540 px
  instead of 288).

## Next steps

1. **Testing sandbox.** Don't drive the mouse on the owner's desktop. Add a Windows Sandbox config (`.wsb`) and a
   script that build their paths from the repository location. The config maps a self-contained publish read-only
   and maps an output folder; the script opens test content, starts `--snip scrolling`, clicks, and saves the
   clipboard image and screenshots. Windows Sandbox must be enabled as a Windows feature, which needs admin and a
   reboot. Per `AGENTS.md`, keep it opt-in and out of the normal test run.
2. Live-check in the sandbox: overshoot recovery, a short window (about 300 px tall), a browser page with a fixed
   header and a side menu, Esc mid-capture, and the end-of-content stop.
3. Open a PR into `develop`.

## Known limitations (documented for users)

- Static side panels and the scrollbar thumb repeat down the side of the image, because full-width rows are stitched.
- Animated content can stop the capture early, where frames no longer line up.
- Esc also reaches the captured app.
- The window is left scrolled where capture ended.
- Downgrade note: settings store enums as text. A build without this feature that reads
  `"LastCaptureMode": "Scrolling"` fails to deserialize settings and falls back to the defaults.

## Lessons learned

- Synthetic test frames missed the "identical columns across rows" case that real text produces; live data found it.
