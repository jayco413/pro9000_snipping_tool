# Compress a recording to a file size (plan and handoff)

## Objective

Let the user pick a size in MB (for example 25 MB for an upload limit) and get an MP4 at or under it, from the whole
recording or the trimmed part.

## Branch

`feature/compress-to-size` from `develop`, pull request into `develop`; released as 1.3.0.

## What it does

A **Compress** button on the video tab (next to Trim and Export GIF) opens `CompressVideoWindow`: a size box with
10/25/50/100 MB presets, a live estimate (picture size, frame rate, sound) or the smallest size that works, then
**Save as** or **Copy**. The last size is kept in settings (`CompressTargetMegabytes`, default 25).

## Where the code is

| Layer | Files | Role |
| --- | --- | --- |
| Domain | `Services/VideoSizePlanner`, `Models/VideoSource`, `Models/VideoSizePlan`, `Models/VideoSizeDefaults` | Bitrate budget, picture size and frame rate for a size; minimum size; next budget after an attempt; parsing typed sizes |
| Platform | `Media/VideoCompressor` | Reads the clip, renders with `MediaComposition.RenderToFileAsync` and a custom `MediaEncodingProfile`, retries, copies a file that already fits |
| App | `Views/CompressVideoWindow`, `Views/EditorWindow` (Compress button, labels hidden on a narrow window) | UI |

## How the size is hit

- Budget: size × 8 × 0.92 (container overhead and encoder overshoot) ÷ length. Audio gets 128 kbps (96 kbps, the
  AAC minimum, when the total is under 1 Mbps). Video gets the rest, capped at the source's bitrate.
- The picture shrinks (keeping its shape, even sizes, not below 360 high) until each pixel gets 0.05 bits per frame,
  or the source's own figure when that is lower (so a 4K screen recording that fits is not shrunk). At 360 high the
  frame rate drops to 15.
- Windows' H.264 encoder often undershoots on screen recordings (much of the screen stays still). If a file fits but
  uses under 85% of the size, it is encoded once more with the budget scaled by size ÷ result (up to 2×); if a file
  is over, it is encoded again with a smaller budget. Up to 4 tries; the largest file that fits is kept.

## Validation

- Domain tests: 320 passed (new `VideoSizePlannerTests`, settings round-trip and range checks).
- Build: 0 warnings. `tools/Test-Portability.ps1` passed.
- Host, a 95 s 3862×2110 screen recording (29.9 MB): 25 MB → 21.5 MB at full size; 10 → 9.2 MB (2332×1274);
  5 → 4.7 MB (1526×834); 3 → 2.9 MB (1006×550); 1 MB → "Try 3 MB or more". About 10 s per try. A 15 MB recording
  with a 25 MB limit is copied as it is. A frame of the 5 MB copy is clean and readable.
- VM (`compress-video.json`): 10/10. A 14 s full-screen recording, limit 0.75 MB → 723,824 bytes; 0.49 MB →
  459,950 bytes. Screenshot confirms the narrow-window toolbar shows icons only.

## Not covered

- Save as through the file dialog in the VM (Copy covers the same code path).
- Cancelling mid-encode was not exercised in the VM.
