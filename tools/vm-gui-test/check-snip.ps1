# Runs in the test VM over SSH: waits for the auto-saved snip, reads it with Windows OCR and reports which of the
# numbered test lines ("Line 001 of 400 ...") it shows. Prints one "RESULT ..." line for the harness to match.
#
#   check-snip.ps1 -Lines 400 [-Timeout 180] [-Header 'Fixed page header'] [-Partial]
#   -Partial: the capture was stopped early (Esc); pass when lines 1..n are present without gaps, n < Lines.
#   -Footer 'text': a fixed footer that must appear exactly once.
#   -RealPage -ExpectText 'text': any page (no numbered lines): pass when no line of text (40+ characters) appears
#     twice, which a stitching error would cause, and the text near the end of the page is there.
param([int]$Lines = 400, [int]$Timeout = 180, [string]$Header = '', [switch]$Partial, [string]$CopyTo = '', [string]$ImagePath = '', [switch]$ShowText,
    [string]$Footer = '', [switch]$RealPage, [string]$ExpectText = '')
$ErrorActionPreference = 'Stop'
$folder = Join-Path ([Environment]::GetFolderPath('MyPictures')) 'Screenshots'
$deadline = (Get-Date).AddSeconds($Timeout)
$file = if ($ImagePath) { Get-Item $ImagePath } else { $null }
while (-not $file -and (Get-Date) -lt $deadline) {
    Start-Sleep -Seconds 1
    $file = Get-ChildItem $folder -Filter *.png -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -Last 1
}
if (-not $file) { "RESULT FAIL no snip saved in $Timeout s"; return }
Start-Sleep -Seconds 2
if ($CopyTo) { Copy-Item $file.FullName $CopyTo -Force }

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Media.Ocr.OcrEngine, Windows.Foundation, ContentType = WindowsRuntime]
$null = [Windows.Graphics.Imaging.BitmapDecoder, Windows.Foundation, ContentType = WindowsRuntime]
$null = [Windows.Storage.StorageFile, Windows.Foundation, ContentType = WindowsRuntime]
$asTask = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } |
    Select-Object -First 1
function Await($op, [Type]$type) { $t = $asTask.MakeGenericMethod($type).Invoke($null, @($op)); $t.Wait(-1) | Out-Null; $t.Result }

$engine = [Windows.Media.Ocr.OcrEngine]::TryCreateFromUserProfileLanguages()
$image = [System.Drawing.Image]::FromFile($file.FullName)
$size = "$($image.Width)x$($image.Height)"
$entries = New-Object System.Collections.Generic.List[object]
$texts = New-Object System.Collections.Generic.List[object]
$footers = 0
$headers = 0
$sliceHeight = 500; $overlap = 60; $scale = 2  # OCR reads small monospace text far better enlarged
$tmp = Join-Path $env:TEMP "ocr-slice.png"
for ($top = 0; $top -lt $image.Height; $top += $sliceHeight - $overlap) {
    $h = [Math]::Min($sliceHeight, $image.Height - $top)
    $slice = New-Object System.Drawing.Bitmap ($image.Width * $scale), ($h * $scale)
    $g = [System.Drawing.Graphics]::FromImage($slice)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.DrawImage($image, (New-Object System.Drawing.Rectangle 0, 0, ($image.Width * $scale), ($h * $scale)), (New-Object System.Drawing.Rectangle 0, $top, $image.Width, $h), [System.Drawing.GraphicsUnit]::Pixel)
    $g.Dispose(); $slice.Save($tmp, [System.Drawing.Imaging.ImageFormat]::Png); $slice.Dispose()
    $storage = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($tmp)) ([Windows.Storage.StorageFile])
    $stream = Await ($storage.OpenAsync([Windows.Storage.FileAccessMode]::Read)) ([Windows.Storage.Streams.IRandomAccessStream])
    $decoder = Await ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($stream)) ([Windows.Graphics.Imaging.BitmapDecoder])
    $bitmap = Await ($decoder.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap])
    $result = Await ($engine.RecognizeAsync($bitmap)) ([Windows.Media.Ocr.OcrResult])
    $stream.Dispose()
    # OCR splits evenly spaced (monospace) text into columns, so rebuild the rows from the words' positions.
    $words = foreach ($l in $result.Lines) { foreach ($w in $l.Words) { [pscustomobject]@{ T = $w.Text; X = $w.BoundingRect.X; Y = $w.BoundingRect.Y + $w.BoundingRect.Height / 2 } } }
    $rows = @()
    foreach ($w in ($words | Sort-Object Y)) {
        if ($rows.Count -and [Math]::Abs($rows[-1].Y - $w.Y) -lt 12) { $rows[-1].W += $w } else { $rows += [pscustomobject]@{ Y = $w.Y; W = @($w) } }
    }
    foreach ($row in $rows) {
        $text = ($row.W | Sort-Object X | ForEach-Object T) -join ' '
        if ($ShowText) { Write-Host $text }
        $y = $top + $row.Y / $scale
        $texts.Add([pscustomobject]@{ Y = $y; T = $text })
        if ($text -notmatch '(?i)line|scrolling capture') { continue }
        $number = $null
        $m = [regex]::Match($text, '(?i)line\s*([0-9OoIl|]{3})\b')
        if ($m.Success) { $number = [int]($m.Groups[1].Value -replace '[Oo]', '0' -replace '[Il|]', '1') }
        $entries.Add([pscustomobject]@{ Y = $y; N = $number })
    }
    if ($top + $h -ge $image.Height) { break }
}
$image.Dispose()

# Slices overlap, so the same text can be read twice: keep one reading per position.
$readLines = New-Object System.Collections.Generic.List[object]
foreach ($t in ($texts | Sort-Object Y)) {
    if (-not ($readLines | Where-Object { [Math]::Abs($_.Y - $t.Y) -lt 8 -and $_.T -eq $t.T })) { $readLines.Add($t) }
}
if ($Header) { $headers = @($readLines | Where-Object { $_.T -like "*$Header*" } | Group-Object { [Math]::Round($_.Y / 20) }).Count }
if ($Footer) { $footers = @($readLines | Where-Object { $_.T -like "*$Footer*" } | Group-Object { [Math]::Round($_.Y / 20) }).Count }

if ($RealPage) {
    $norm = $readLines | Where-Object { $_.T.Length -ge 40 } | ForEach-Object { ($_.T -replace '\s+', ' ').Trim().ToLowerInvariant() }
    $dupes = @($norm | Group-Object | Where-Object Count -gt 1)
    $hasEnd = -not $ExpectText -or [bool]($readLines | Where-Object { $_.T -like "*$ExpectText*" })
    $ok = $dupes.Count -eq 0 -and $hasEnd -and $readLines.Count -gt 10
    $detail = "size=$size text-lines=$($readLines.Count) repeated=$($dupes.Count) end-text=$hasEnd"
    if ($dupes.Count) { $detail += ' e.g. "' + $dupes[0].Name.Substring(0, [Math]::Min(60, $dupes[0].Name.Length)) + '"' }
    if ($ok) { "RESULT PASS $detail" } else { "RESULT FAIL $detail" }
    if (-not $ImagePath) { Remove-Item $file.FullName }
    return
}

# Slices overlap, so the same row can be read twice: merge rows less than half a line apart, keeping a readable number.
$merged = New-Object System.Collections.Generic.List[object]
foreach ($e in ($entries | Sort-Object Y)) {
    if ($merged.Count -and ($e.Y - $merged[$merged.Count - 1].Y) -lt 8) {
        if ($null -eq $merged[$merged.Count - 1].N) { $merged[$merged.Count - 1] = $e }
    }
    else { $merged.Add($e) }
}

# OCR now and then drops a number ("Line of 400"), so check order instead of a full set: walking down the image,
# every readable number must be exactly one more than the row above it, read or not.
$expected = $null; $errors = @(); $unread = 0; $first = $null; $last = $null
foreach ($e in $merged) {
    if ($null -eq $e.N) { $unread++; if ($null -ne $expected) { $expected++ }; continue }
    if ($null -eq $first) { $first = $e.N - $unread; $expected = $e.N }
    if ($e.N -ne $expected) { $errors += "expected $expected, read $($e.N)"; $expected = $e.N }
    $last = $e.N; $expected++
}
if ($null -ne $expected) { $last = $expected - 1 }
$ok = $errors.Count -eq 0 -and $first -eq 1 -and $merged.Count -gt 1 -and $unread -le [Math]::Max(2, $merged.Count * 0.05)
if ($Partial) { $ok = $ok -and $last -lt $Lines -and $last -gt 1 } else { $ok = $ok -and $last -eq $Lines -and $merged.Count -eq $Lines }
if ($Header) { $ok = $ok -and $headers -eq 1 }
if ($Footer) { $ok = $ok -and $footers -eq 1 }
$detail = "size=$size rows=$($merged.Count) first=$first last=$last unread=$unread"
if ($errors.Count) { $detail += " order-errors=$($errors.Count): " + (($errors | Select-Object -First 5) -join '; ') }
if ($Header) { $detail += " header-count=$headers" }
if ($Footer) { $detail += " footer-count=$footers" }
if ($ok) { "RESULT PASS $detail" } else { "RESULT FAIL $detail" }
if (-not $ImagePath) { Remove-Item $file.FullName }
