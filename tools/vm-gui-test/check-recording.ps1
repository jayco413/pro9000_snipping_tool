# Runs in the test VM over SSH: waits for a new auto-saved screen recording, checks its frame size, and reads frames
# from it with Windows OCR. Prints one "RESULT ..." line for the harness to match.
#
#   check-recording.ps1 -Width 600 -Height 380 [-Expect 'Line 0'] [-Forbid 'COVER'] [-Count 2] [-CopyTo dir]
#   -Width/-Height: the size the recorded window was given (MoveWindow); the video must have its visible size.
#   -Expect: text every sampled frame must show (spaces ignored); -Forbid: text no frame may show.
#   -Count: how many recordings the folder must hold (the newest one is checked).
param([int]$Width, [int]$Height, [string]$Expect = 'capture', [string]$Forbid = 'COVER', [int]$Count = 1,
    [int]$Timeout = 60, [string]$CopyTo = '')
$ErrorActionPreference = 'Stop'
$folder = Join-Path ([Environment]::GetFolderPath('MyVideos')) 'Screen Recordings'
$deadline = (Get-Date).AddSeconds($Timeout)
$files = @()
while ($files.Count -lt $Count -and (Get-Date) -lt $deadline) {
    Start-Sleep -Seconds 1
    $files = @(Get-ChildItem $folder -Filter *.mp4 -ErrorAction SilentlyContinue | Sort-Object LastWriteTime)
}
if ($files.Count -lt $Count) { "RESULT FAIL $($files.Count) recording(s) saved in $Timeout s, expected $Count"; return }
$file = $files[-1]
Start-Sleep -Seconds 2

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Media.Ocr.OcrEngine, Windows.Foundation, ContentType = WindowsRuntime]
$null = [Windows.Graphics.Imaging.BitmapDecoder, Windows.Foundation, ContentType = WindowsRuntime]
$null = [Windows.Storage.StorageFile, Windows.Foundation, ContentType = WindowsRuntime]
$null = [Windows.Media.Editing.MediaComposition, Windows.Foundation, ContentType = WindowsRuntime]
$asTask = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } |
    Select-Object -First 1
function Await($op, [Type]$type) { $t = $asTask.MakeGenericMethod($type).Invoke($null, @($op)); $t.Wait(-1) | Out-Null; $t.Result }

$storage = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($file.FullName)) ([Windows.Storage.StorageFile])
$clip = Await ([Windows.Media.Editing.MediaClip]::CreateFromFileAsync($storage)) ([Windows.Media.Editing.MediaClip])
$props = $clip.GetVideoEncodingProperties()
$duration = $clip.OriginalDuration.TotalSeconds
$composition = New-Object Windows.Media.Editing.MediaComposition
[System.Collections.Generic.ICollection[Windows.Media.Editing.MediaClip]].GetMethod('Add').Invoke($composition.Clips, @($clip)) | Out-Null
$wantW = $Width - ($Width % 2); $wantH = $Height - ($Height % 2)
# -Width/-Height are the size the window was given, which includes Windows 11's invisible resize border (about 7 px
# at the sides and bottom); the recording has the visible window, so it may be up to 16 px smaller.
$sizeOk = $props.Width -le $wantW -and $props.Width -ge $wantW - 16 -and $props.Height -le $wantH -and $props.Height -ge $wantH - 16

$engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages()
if ($CopyTo) { New-Item -ItemType Directory -Force $CopyTo | Out-Null }
$tmp = Join-Path $env:TEMP 'ocr-frame.png'
$bad = New-Object System.Collections.Generic.List[string]
$frames = 0
for ($t = 0.5; $t -lt $duration - 0.2; $t += 0.75) {
    $thumb = Await ($composition.GetThumbnailAsync([TimeSpan]::FromSeconds($t), 0, 0, [Windows.Media.Editing.VideoFramePrecision]::NearestFrame)) ([Windows.Graphics.Imaging.ImageStream])
    $net = [System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($thumb)
    $image = [System.Drawing.Image]::FromStream($net)
    if ($CopyTo) { $image.Save((Join-Path $CopyTo ('frame-{0:00.00}.png' -f $t)), [System.Drawing.Imaging.ImageFormat]::Png) }
    # OCR reads small text far better enlarged.
    $big = New-Object System.Drawing.Bitmap ($image.Width * 2), ($image.Height * 2)
    $g = [System.Drawing.Graphics]::FromImage($big)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.DrawImage($image, 0, 0, $big.Width, $big.Height)
    $g.Dispose(); $big.Save($tmp, [System.Drawing.Imaging.ImageFormat]::Png); $big.Dispose(); $image.Dispose(); $net.Dispose()
    $png = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($tmp)) ([Windows.Storage.StorageFile])
    $stream = Await ($png.OpenAsync([Windows.Storage.FileAccessMode]::Read)) ([Windows.Storage.Streams.IRandomAccessStream])
    $decoder = Await ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
    $bitmap = Await ($decoder.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
    $result = Await ($engine.RecognizeAsync($bitmap)) ([Windows.Media.Ocr.OcrResult])
    $stream.Dispose()
    $text = ($result.Lines | ForEach-Object { $_.Text }) -join ' '
    $flat = $text -replace '\s', ''
    $frames++
    if ($Expect -and $flat -notmatch [Regex]::Escape(($Expect -replace '\s', ''))) { $bad.Add(('{0:0.00}s: no "{1}" in "{2}"' -f $t, $Expect, $text.Substring(0, [Math]::Min(80, $text.Length)))) }
    if ($Forbid -and $flat -match [Regex]::Escape(($Forbid -replace '\s', ''))) { $bad.Add(('{0:0.00}s: shows "{1}"' -f $t, $Forbid)) }
}

$summary = "$($file.Name) $($props.Width)x$($props.Height) (window ${Width}x${Height}) $([Math]::Round($duration, 1)) s, $frames frames read"
if (-not $sizeOk) { "RESULT FAIL frame size: $summary"; return }
if ($frames -lt 2) { "RESULT FAIL too short: $summary"; return }
if ($bad.Count) { "RESULT FAIL $summary; $($bad -join '; ')"; return }
"RESULT PASS $summary"
