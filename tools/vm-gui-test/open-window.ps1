# Runs in the test VM's desktop session (through the harness's run-on-desktop.ps1): writes test content into the
# guest work folder, opens it in Notepad or Edge, places the window and brings it to the front.
#
#   open-window.ps1 -Kind notepad|page -Lines 400 -X 40 -Y 40 -Width 900 -Height 800
#   open-window.ps1 -Path C:\...\notes.md ...   opens that file in Notepad instead
#   open-window.ps1 -Kind page -Browser edge|chrome [-Url https://...] ...   a normal browser window (tabs, address
#     bar) showing the generated test page, or -Url instead
param(
    [ValidateSet('notepad', 'page')][string]$Kind = 'notepad',
    [int]$Lines = 400,
    [string]$Path = '',
    [ValidateSet('edge', 'chrome', 'edge-app')][string]$Browser = 'edge-app',
    [string]$Url = '',
    [int]$X = 40, [int]$Y = 40, [int]$Width = 900, [int]$Height = 800
)
$ErrorActionPreference = 'Stop'
Add-Type -Namespace ScrollTest -Name Win -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(System.IntPtr h);
[DllImport("user32.dll")] public static extern bool ShowWindow(System.IntPtr h, int cmd);
[DllImport("user32.dll")] public static extern bool MoveWindow(System.IntPtr h, int x, int y, int w, int hgt, bool repaint);
'@
[ScrollTest.Win]::SetProcessDPIAware() | Out-Null
$dir = Join-Path $PSScriptRoot 'content'
New-Item -ItemType Directory -Force $dir | Out-Null
$rows = 1..$Lines | ForEach-Object { 'Line {0:D3} of {1} - scrolling capture test row' -f $_, $Lines }

if ($Kind -eq 'notepad') {
    $file = if ($Path) { $Path } else { Join-Path $dir "lines-$Lines.txt" }
    if (-not $Path) { Set-Content -Path $file -Value $rows -Encoding utf8 }
    Get-Process Notepad -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Process notepad.exe -ArgumentList "`"$file`""
    $name = 'Notepad'
}
else {
    if (-not $Url) {
        $file = Join-Path $dir "page-$Lines.html"
        # Numbered rows with a coloured picture every 25 rows, under a fixed header, beside a fixed side menu and above
        # a fixed footer (like a cookie bar).
        $colors = '#d9534f', '#f0ad4e', '#5cb85c', '#5bc0de', '#7b68ee'
        $items = for ($i = 0; $i -lt $rows.Count; $i++) {
            "<p>$($rows[$i])</p>"
            if (($i + 1) % 25 -eq 0) { "<div class=""pic"" style=""background:linear-gradient(90deg,$($colors[($i / 25) % 5]),#fff)""></div>" }
        }
        $items = $items -join "`n"
        $html = @"
<!DOCTYPE html><html><head><meta charset="utf-8"><title>Scroll test page</title><style>
body { margin: 0; font: 18px Segoe UI, sans-serif; }
header { position: fixed; top: 0; left: 0; right: 0; height: 56px; background: #1f3a5f; color: #fff;
         font-size: 22px; line-height: 56px; padding-left: 16px; }
nav { position: fixed; top: 56px; left: 0; bottom: 0; width: 160px; background: #e8edf3; padding: 12px; }
footer { position: fixed; left: 0; right: 0; bottom: 0; height: 40px; background: #333; color: #fff;
         line-height: 40px; padding-left: 200px; }
main { margin: 72px 0 60px 200px; }
p { margin: 0 0 10px; }
.pic { height: 90px; width: 420px; margin: 0 0 10px; border-radius: 8px; }
</style></head><body><header>Fixed page header</header><nav>Side menu<br>Home<br>About</nav><main>
$items
</main><footer>Fixed page footer</footer></body></html>
"@
        Set-Content -Path $file -Value $html -Encoding utf8
        $Url = "file:///$($file -replace '\\','/')"
    }
    $exe, $name = switch ($Browser) {
        'chrome' { 'C:\Program Files\Google\Chrome\Application\chrome.exe', 'chrome' }
        default { 'msedge.exe', 'msedge' }
    }
    # Close browsers left from the last scenario politely (a killed browser offers to restore its pages), and give
    # each start a new profile, so no tabs or bubbles come back.
    Get-Process msedge, chrome -ErrorAction SilentlyContinue | ForEach-Object { $_.CloseMainWindow() | Out-Null }
    Start-Sleep -Seconds 3
    Get-Process msedge, chrome -ErrorAction SilentlyContinue | Stop-Process -Force
    $profile = Join-Path $dir "$Browser-profile-$(Get-Random)"
    $browserArgs = @('--no-first-run', '--no-default-browser-check', '--disable-sync', '--hide-crash-restore-bubble',
        "--user-data-dir=`"$profile`"")
    $browserArgs += if ($Browser -eq 'edge-app') { "--app=`"$Url`"" } else { @('--new-window', "`"$Url`"") }
    Start-Process $exe -ArgumentList $browserArgs
}

$deadline = (Get-Date).AddSeconds(60)
$window = $null
while (-not $window -and (Get-Date) -lt $deadline) {
    Start-Sleep -Milliseconds 500
    $window = Get-Process $name -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne [IntPtr]::Zero -and $_.MainWindowTitle } |
        Select-Object -First 1
}
if (-not $window) { 'RESULT FAIL no window'; return }
Start-Sleep -Seconds 4
$window.Refresh()
$h = $window.MainWindowHandle
[ScrollTest.Win]::ShowWindow($h, 9) | Out-Null
[ScrollTest.Win]::MoveWindow($h, $X, $Y, $Width, $Height, $true) | Out-Null
[ScrollTest.Win]::SetForegroundWindow($h) | Out-Null
Start-Sleep -Seconds 1
"RESULT OK $name $($window.MainWindowTitle)"
