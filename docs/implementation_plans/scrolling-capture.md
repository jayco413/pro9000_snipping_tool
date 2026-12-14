# Scrolling window capture (plan and handoff)

## Objective

Add a **Scrolling window** snip mode: click the part of a window that scrolls, and the app scrolls it top to bottom,
capturing as it goes, and stitches the captures into one tall image that is handled like any other snip.

## Branch

`feature/scrolling-capture` from `develop`, pull request into `develop`.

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
- [x] Live check of other apps, short windows, Esc and the end of the content on a Windows 11 VM (see below)
- [x] README screenshots
- [x] Pull request into `develop`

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

### VM check (Windows 11 VM, `tools/vm-gui-test/vm-gui-test.json`)

Instead of Windows Sandbox (needs a Windows feature, admin and a reboot), the check runs on the Hyper-V test VM of
[vm-gui-test](https://github.com/jayco413/jayco413_vm_gui_test), which needs no elevation. Result: 13/13 checks pass:
Notepad 400 lines, a 300 px window, a window partly under the taskbar, Esc mid-capture, and an Edge page with a fixed
header and side menu. See `tools/vm-gui-test/README.md`.

The first runs found four bugs, now fixed:

1. **Esc was missed.** It was read once per step (every ~0.5 s) with `GetAsyncKeyState`'s "down now" bit, so a quick
   tap fell between checks. `ScrollInput.WatchEscape` now installs a low-level keyboard hook for the capture.
2. **Duplicated lines at the end.** The last step of a document is short (the content runs out). The next step then
   changed a few pixels without scrolling (NoMatch, not Unchanged), the capturer took that for an overshoot, scrolled
   back, and the offset finder accepted a false match with ~12 shared rows of look-alike text. Fixes:
   `ScrollStepPlanner.IsShortStep` (a short step does not grow the step, and the next mismatch ends the capture
   instead of backing up) and `ScrollOffsetFinder.MinOverlapRows`/`MinOverlapShare` (at least 1/8 of the band, and
   16 rows, must overlap).
3. **The taskbar was captured.** A window reaching under the taskbar made the taskbar part of the target: its last
   lines were hidden and the tray icons' animation kept the frames from matching. Targets are now clipped to the
   monitor's work area.
4. **Overshoot recovery** ran in the early runs (at the end of the content, which item 2 now handles). In the VM,
   Notepad did not speed up quick wheel bursts, so a mid-content overshoot did not happen there; the recovery path is
   unchanged and still covers it.

### Browser check (`tools/vm-gui-test/browsers.json`, Edge and Chrome)

Edge and Chrome in normal windows; a test page with a fixed header, footer and side menu and pictures, and a real
Wikipedia article: 12/12 pass. The first browser runs stopped after one or two steps. Frames saved by the trace showed
why, and `ScrollOffsetFinder` was reworked:

1. **A flicker in the browser's tab strip** (one changed row) made every column count as changed, which pulled the
   static side menu into the comparison, and ended the fixed header at row 0. Columns now count as changed only if
   they change in at least 5% of rows (`MinChangedColumnShare`), and for each offset the header, band and footer are
   chosen together to explain the most rows (a dynamic programme over prefix sums), so a stray row no longer matters.
2. **Fractional scrolling.** Chromium scrolls by fractions of a pixel (here 204.5 px) and draws some elements a pixel
   higher than others, so only about half the rows match at any single offset. A row that matches one pixel either
   side now counts (exact matches score double, so the right offset still wins); `MinMatchRatio` is 0.75 of rows
   matching exactly or within one pixel.
3. Two regressions the VM runs caught while getting there. Preferring the band on ties stitched a footer's plain
   background rows in at every step; counting plain rows as fixed (the first fix for that) let a 34-row band win in
   Notepad, where a ten-line jump leaves only the tens digit to compare and a third of its rows are blank. Final rules:
   only non-blank rows count for the header and footer, ties go to the header and footer, and the band must be at least
   a quarter of the frame (`MinBandShare`).

Tests: `ARowThatRedrawsInTheHeader_DoesNotStopTheHeaderBeingFixed`, `AFractionalScroll_StillLinesUp`,
`PlainRowsOfAFixedFooter_StayInTheFooter`, and `RecordedScrollFramesTests` on two frame pairs recorded in the VM
(Notepad's ten-line jump; Chrome with toolbar, page header and footer), stored gzip-compressed in
`Tests/.../TestData/ScrollFrames`. The recorded pairs fail on both the original finder and the regressed one. Test-setup lessons: a killed
browser offers to restore its pages over the content (use a fresh profile and close it politely), and Windows
PowerShell's progress bar makes large downloads crawl.

Diagnostics: set `SNIPPINGTOOLPRO9000_SCROLL_TRACE` to a file path to log every step; the two frames of every step are saved in `<trace>.frames`.

## Known limitations (documented for users)

- Static side panels and the scrollbar thumb repeat down the side of the image, because full-width rows are stitched.
- Animated content can stop the capture early, where frames no longer line up.
- Esc also reaches the captured app.
- The window is left scrolled where capture ended.
- Only what is on screen is captured: parts under the taskbar or off screen are left out.
- Downgrade note: settings store enums as text. A build without this feature that reads
  `"LastCaptureMode": "Scrolling"` fails to deserialize settings and falls back to the defaults.

## Lessons learned

- Synthetic test frames missed the "identical columns across rows" case that real text produces; live data found it.
- Rows of text that differ in a few characters line up by chance when only a sliver overlaps: require a real overlap.
- `GetAsyncKeyState` polling misses short key presses; use a low-level hook for "was it pressed".
- Inside a Hyper-V guest, `SendInput` needs a console (VMConnect) attached.
- Exact row matching breaks on browsers: they redraw bits of their own UI and scroll by fractions of a pixel.
- Save the failing frames: guessing from screenshots got nowhere; the pixels showed the cause in minutes.
