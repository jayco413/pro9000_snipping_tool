# Runs in the test VM's desktop session: opens Compress on the editor's video tab through UI Automation, sets the size
# limit to a share of the newest recording's size, presses Copy and checks the copied MP4 is at or under that size.
#
#   compress-video.ps1 [-Fraction 0.5] [-Timeout 180]
param([double]$Fraction = 0.5, [int]$Timeout = 180)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms
$auto = [System.Windows.Automation.AutomationElement]
$scope = [System.Windows.Automation.TreeScope]

function Find-ById($root, [string]$id, [int]$seconds = 20) {
    $condition = New-Object System.Windows.Automation.PropertyCondition ($auto::AutomationIdProperty), $id
    $deadline = (Get-Date).AddSeconds($seconds)
    while ((Get-Date) -lt $deadline) {
        $found = $root.FindFirst($scope::Descendants, $condition)
        if ($found) { return $found }
        Start-Sleep -Milliseconds 300
    }
    return $null
}

# Owned dialogs are listed under their owner window, so look below the app's windows too.
function Find-Window([string]$name, [int]$seconds = 20) {
    $condition = New-Object System.Windows.Automation.AndCondition @(
        (New-Object System.Windows.Automation.PropertyCondition ($auto::NameProperty), $name),
        (New-Object System.Windows.Automation.PropertyCondition ($auto::ControlTypeProperty), ([System.Windows.Automation.ControlType]::Window)))
    $deadline = (Get-Date).AddSeconds($seconds)
    while ((Get-Date) -lt $deadline) {
        $found = $auto::RootElement.FindFirst($scope::Children, $condition)
        if (-not $found) {
            foreach ($window in $auto::RootElement.FindAll($scope::Children, $pid_)) {
                $found = $window.FindFirst($scope::Descendants, $condition)
                if ($found) { break }
            }
        }
        if ($found) { return $found }
        Start-Sleep -Milliseconds 300
    }
    return $null
}

function Invoke-Element($element) { $element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }

$folder = Join-Path ([Environment]::GetFolderPath('MyVideos')) 'Screen Recordings'
$source = Get-ChildItem $folder -Filter *.mp4 | Sort-Object LastWriteTime | Select-Object -Last 1
if (-not $source) { "RESULT FAIL no recording in $folder"; return }

$app = Get-Process SnippingToolPro9000 -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $app) { 'RESULT FAIL the app is not running'; return }
$pid_ = New-Object System.Windows.Automation.PropertyCondition ($auto::ProcessIdProperty), $app.Id
$button = $null
foreach ($window in $auto::RootElement.FindAll($scope::Children, $pid_)) {
    $button = Find-ById $window 'CompressButton' 1
    if ($button -and -not $button.Current.IsOffscreen) { break }
    $button = $null
}
if (-not $button) { 'RESULT FAIL no Compress button on a video tab'; return }
Invoke-Element $button

$dialog = Find-Window 'Compress video'
if (-not $dialog) { 'RESULT FAIL the Compress video window did not open'; return }
$box = Find-ById $dialog 'SizeBox'
$copy = Find-ById $dialog 'CopyButton'
$status = Find-ById $dialog 'StatusText'
$estimate = Find-ById $dialog 'EstimateText'
$value = $box.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern)

$value.SetValue('abc')
Start-Sleep -Milliseconds 500
if ($copy.Current.IsEnabled) { 'RESULT FAIL Copy is enabled for a size that is not a number'; return }

$megabytes = [Math]::Round($source.Length * $Fraction / 1e6, 2)
$value.SetValue($megabytes.ToString([Globalization.CultureInfo]::CurrentCulture))
Start-Sleep -Seconds 2
"source $($source.Name) $($source.Length) bytes; limit $megabytes MB; estimate: $($estimate.Current.Name)"
if (-not $copy.Current.IsEnabled) { "RESULT FAIL Copy is disabled for $megabytes MB" ; return }
Invoke-Element $copy

$deadline = (Get-Date).AddSeconds($Timeout)
do {
    Start-Sleep -Milliseconds 500
    $text = $status.Current.Name
} while ($text -notmatch '^(Copied|Couldn)' -and (Get-Date) -lt $deadline)
"status: $text"
if ($text -notmatch '^Copied') { 'RESULT FAIL compressing did not finish'; return }

$files = [System.Windows.Forms.Clipboard]::GetFileDropList()
if ($files.Count -ne 1) { "RESULT FAIL the clipboard holds $($files.Count) files"; return }
$copied = Get-Item $files[0]
$limit = [long][Math]::Floor($megabytes * 1e6)
"copied $($copied.FullName) $($copied.Length) bytes (limit $limit)"
if ($copied.Length -le 0 -or $copied.Length -gt $limit) { 'RESULT FAIL the copy is not within the size limit'; return }
if ($copied.Length -lt $limit * 0.5) { 'RESULT FAIL the copy wasted more than half the size limit'; return }
Invoke-Element (Find-ById $dialog 'CloseButton')
'RESULT PASS'
