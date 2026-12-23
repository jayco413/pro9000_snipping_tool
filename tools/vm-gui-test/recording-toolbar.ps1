# Runs in the test VM's desktop session: presses a button on the app's recording toolbar through UI Automation, so the
# test does not depend on where the toolbar was placed.
#
#   recording-toolbar.ps1 -Button StartButton|StopButton|PauseButton|DiscardButton
param([Parameter(Mandatory)][string]$Button, [int]$Timeout = 20)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$auto = [System.Windows.Automation.AutomationElement]
$title = New-Object System.Windows.Automation.PropertyCondition ($auto::NameProperty), 'Snipping Tool Pro 9000 recording'
$id = New-Object System.Windows.Automation.PropertyCondition ($auto::AutomationIdProperty), $Button
$deadline = (Get-Date).AddSeconds($Timeout)
$element = $null
while (-not $element -and (Get-Date) -lt $deadline) {
    $toolbar = $auto::RootElement.FindFirst([System.Windows.Automation.TreeScope]::Children, $title)
    if ($toolbar) { $element = $toolbar.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $id) }
    if (-not $element) { Start-Sleep -Milliseconds 300 }
}
if (-not $element) { "RESULT FAIL no $Button on the recording toolbar"; return }
$element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
$r = $element.Current.BoundingRectangle
"RESULT OK $Button at $([int]$r.X),$([int]$r.Y)"
