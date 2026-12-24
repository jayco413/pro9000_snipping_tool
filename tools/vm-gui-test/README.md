# Real-desktop GUI test (opt-in)

Drives the app on a Windows 11 desktop VM with real input, using
[vm-gui-test](https://github.com/jayco413/jayco413_vm_gui_test) (set up the VM once with its setup guide). It is
maintainer tooling: it is not part of the build or CI, which rely on the headless domain tests.

    python -m pip install "vm-gui-test @ git+https://github.com/jayco413/jayco413_vm_gui_test@v0.1.0"
    python -m vm_gui_test run tools/vm-gui-test/vm-gui-test.json [--no-build]
    python -m vm_gui_test run tools/vm-gui-test/browsers.json [--no-build]
    python -m vm_gui_test run tools/vm-gui-test/screenshots.json [--no-build]
    python -m vm_gui_test run tools/vm-gui-test/record-window.json [--no-build]
    python -m vm_gui_test run tools/vm-gui-test/compress-video.json [--no-build]

**Keep a VMConnect window open on the VM while it runs** (`vmconnect localhost <vm name>`). The harness sends its
own input from the host, but the app scrolls with `SendInput` inside the guest, and Windows drops that input while
no console is attached to the VM.

## `vm-gui-test.json`: scrolling window capture

Each scenario opens test content (numbered lines, `open-window.ps1`), asks the running app for a scrolling snip
(`start-snip.ps1`), clicks the content and then reads the auto-saved snip with Windows OCR (`check-snip.ps1`).
OCR now and then drops a number, so the check is on order: walking down the image, each readable line number must
be one more than the line above it, with every line present once.

| Scenario | Checks |
|---|---|
| Notepad, 400 lines | Every line once, in order (the end of the content stops the capture) |
| Short window (300 px), 120 lines | Same, with a small scrolling area |
| Window partly under the taskbar | Lines 1..n in order; the taskbar is left out |
| Notepad, 999 lines, Esc after 6 s | Capture stops early and keeps lines 1..n in order |
| Edge (app window) page with a fixed header and side menu | Every row once; the header appears once |

The app runs with `SNIPPINGTOOLPRO9000_SCROLL_TRACE` set, so each step (notches, offset, recoveries) is logged to
`scroll-trace.log` in the guest work folder; the last step prints the summary lines.

## `record-window.json`: window and rectangle recordings

Starts recordings with `--record window` / `--record rectangle`, presses the recording toolbar's buttons through UI
Automation (`recording-toolbar.ps1`), and reads frames of the saved MP4 with Windows OCR (`check-recording.ps1`).
The test VM has no audio devices, so this also covers recording without sound.

| Scenario | Checks |
|---|---|
| Record Notepad; a topmost window covers it for 4 s; Notepad is moved | The video is the window's visible size; every frame shows Notepad's text and none shows the cover window (from 0.5 s, so no black start) |
| Record Notepad, then close Notepad | The recording stops and is saved |
| Drag a 400x300 rectangle and record it | The video is 400x300 |

## `compress-video.json`: compress a recording to a size

Records the full screen while Notepad moves, then drives the video tab's **Compress** window through UI Automation
(`compress-video.ps1`): a size that is not a number disables Copy; a limit of half, then a third, of the recording's
size is copied, and the MP4 on the clipboard must be at or under the limit and use at least half of it.

## `browsers.json`: scrolling capture in web browsers

`install-browsers.ps1` turns off Edge's first-run pages, tips and pop-ups with machine policies and installs Google
Chrome (enterprise MSI) in the VM; each scenario starts the browser with a fresh profile, so nothing is restored and
no bubble covers the page. In both **Edge** and **Chrome**, in a normal window (tabs and address bar):

| Scenario | Checks |
|---|---|
| Test page: fixed header, fixed footer, fixed side menu, pictures between the numbered rows | Every row once, in order; header and footer once |
| A real Wikipedia article (`en.wikipedia.org/wiki/Screenshot`, needs internet) | No line of text appears twice, and the page's last line ("last edited") is there |

With the trace on, the two frames of every step are saved in `scroll-trace.log.frames`; the recorded pairs in
`Tests/SnippingToolPro9000.Domain.Tests/TestData/ScrollFrames` came from there.

## `screenshots.json`: README screenshots

Opens `demo.md` (a frozen copy of an earlier README, so the markup lands on the same words every time) in Notepad and
produces `capture-overlay.png`, `editor-scrolling.png` and `editor-markup.png` in `vm-gui-test-output/windows/`;
copy them to `docs/screenshots/` (as `capture-overlay.png`, `scrolling-result.png` and `editor-markup.png`). The
coordinates assume the VM's 1024x768 screen.

Output: `vm-gui-test-output/<vm>/` (screenshots, `result.json`; git-ignored).
