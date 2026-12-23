# Runs in the test VM's desktop session: asks the running app for a snip, or with -Record a screen recording (a second
# start of the app hands its arguments to the running one). -PointAt moves the pointer once the overlay is up, so it
# outlines what is under it.
param([Parameter(Mandatory)][string]$App, [string]$Mode = 'scrolling', [string]$PointAt = '', [switch]$Record)
Start-Process -FilePath $App -ArgumentList $(if ($Record) { '--record' } else { '--snip' }), $Mode
if ($PointAt) {
    Add-Type -Namespace ScrollTest -Name Cursor -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
'@
    [ScrollTest.Cursor]::SetProcessDPIAware() | Out-Null
    $x, $y = $PointAt -split ',' | ForEach-Object { [int]$_ }
    Start-Sleep -Seconds 2
    [ScrollTest.Cursor]::SetCursorPos($x - 5, $y - 5) | Out-Null
    Start-Sleep -Milliseconds 200
    [ScrollTest.Cursor]::SetCursorPos($x, $y) | Out-Null
}
'RESULT OK'
