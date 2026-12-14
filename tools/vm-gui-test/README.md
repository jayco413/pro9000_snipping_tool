# Real-desktop GUI test (opt-in)

Drives the app on a Windows 11 desktop VM with real input, using
[vm-gui-test](https://github.com/jayco413/jayco413_vm_gui_test) (set up the VM once with its setup guide). It is
maintainer tooling: it is not part of the build or CI, which rely on the headless domain tests.

    python -m pip install "vm-gui-test @ git+https://github.com/jayco413/jayco413_vm_gui_test@v0.1.0"
    python -m vm_gui_test run tools/vm-gui-test/vm-gui-test.json [--no-build]
    python -m vm_gui_test run tools/vm-gui-test/screenshots.json [--no-build]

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
| Edge page with a fixed header and side menu | Every row once; the header appears once |

The app runs with `SNIPPINGTOOLPRO9000_SCROLL_TRACE` set, so each step (notches, offset, recoveries) is logged to
`scroll-trace.log` in the guest work folder; the last step prints the summary lines.

## `screenshots.json`: README screenshots

Produces `capture-overlay.png`, `editor-scrolling.png` and `editor-markup.png` in `vm-gui-test-output/windows/`;
copy them to `docs/screenshots/` (as `capture-overlay.png`, `scrolling-result.png` and `editor-markup.png`). The
coordinates assume the VM's 1024x768 screen.

Output: `vm-gui-test-output/<vm>/` (screenshots, `result.json`; git-ignored).
