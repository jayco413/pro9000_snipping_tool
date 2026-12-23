# Runs in the test VM's desktop session: does something to the Notepad window that a window recording should follow.
#
#   window-actions.ps1 -Action move -X 300 -Y 260 [-Seconds 2]   slides Notepad to X,Y
#   window-actions.ps1 -Action cover -X 200 -Y 250 -Seconds 4    shows a window labelled COVER over that point
#   window-actions.ps1 -Action close                             closes Notepad
param([ValidateSet('move', 'cover', 'close')][string]$Action, [int]$X = 0, [int]$Y = 0, [double]$Seconds = 2)
$ErrorActionPreference = 'Stop'
Add-Type -Namespace RecordTest -Name Win -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
[DllImport("user32.dll")] public static extern bool GetWindowRect(System.IntPtr h, out RECT r);
[DllImport("user32.dll")] public static extern bool MoveWindow(System.IntPtr h, int x, int y, int w, int hgt, bool repaint);
public struct RECT { public int Left, Top, Right, Bottom; }
'@
[RecordTest.Win]::SetProcessDPIAware() | Out-Null
$notepad = Get-Process Notepad -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne [IntPtr]::Zero } | Select-Object -First 1
switch ($Action) {
    'move' {
        if (-not $notepad) { 'RESULT FAIL no Notepad window'; return }
        $h = $notepad.MainWindowHandle
        $r = New-Object RecordTest.Win+RECT
        [RecordTest.Win]::GetWindowRect($h, [ref]$r) | Out-Null
        $w = $r.Right - $r.Left; $hgt = $r.Bottom - $r.Top
        $steps = 20
        for ($i = 1; $i -le $steps; $i++) {
            $nx = $r.Left + [int](($X - $r.Left) * $i / $steps)
            $ny = $r.Top + [int](($Y - $r.Top) * $i / $steps)
            [RecordTest.Win]::MoveWindow($h, $nx, $ny, $w, $hgt, $true) | Out-Null
            Start-Sleep -Milliseconds ([int]($Seconds * 1000 / $steps))
        }
        "RESULT OK moved to $X,$Y"
    }
    'cover' {
        Add-Type -AssemblyName System.Windows.Forms, System.Drawing
        $form = New-Object System.Windows.Forms.Form
        $form.Text = 'Cover'
        $form.FormBorderStyle = 'None'
        $form.StartPosition = 'Manual'
        $form.TopMost = $true
        $form.ShowInTaskbar = $false
        $form.BackColor = [System.Drawing.Color]::White
        $form.Bounds = New-Object System.Drawing.Rectangle $X, $Y, 420, 160
        $label = New-Object System.Windows.Forms.Label
        $label.Text = 'COVER WINDOW'
        $label.Font = New-Object System.Drawing.Font 'Segoe UI', 36
        $label.ForeColor = [System.Drawing.Color]::Black
        $label.Dock = 'Fill'
        $label.TextAlign = 'MiddleCenter'
        $form.Controls.Add($label)
        $timer = New-Object System.Windows.Forms.Timer
        $timer.Interval = [int]($Seconds * 1000)
        $timer.Add_Tick({ $form.Close() })
        $form.Add_Shown({ $timer.Start() })
        [System.Windows.Forms.Application]::Run($form)
        'RESULT OK covered'
    }
    'close' {
        if (-not $notepad) { 'RESULT FAIL no Notepad window'; return }
        $notepad.CloseMainWindow() | Out-Null
        'RESULT OK closed'
    }
}
