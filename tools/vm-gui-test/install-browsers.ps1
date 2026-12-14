# Runs in the test VM over SSH (the test user is an administrator there) before the app starts: turns off Edge's
# first-run pages, tips and pop-ups with machine policies, so nothing covers the page being captured, and installs
# Google Chrome from Google's enterprise MSI when it is missing. The VM is restored to its clean checkpoint before
# every run, so this runs each time.
$ErrorActionPreference = 'Stop'
# Windows PowerShell's download progress bar slows large downloads to a crawl.
$ProgressPreference = 'SilentlyContinue'
$edge = 'HKLM:\SOFTWARE\Policies\Microsoft\Edge'
New-Item -Path $edge -Force | Out-Null
$policies = @{
    HideFirstRunExperience = 1; ShowRecommendationsEnabled = 0; SpotlightExperiencesAndRecommendationsEnabled = 0
    PromotionalTabsEnabled = 0; HubsSidebarEnabled = 0; EdgeShoppingAssistantEnabled = 0; StartupBoostEnabled = 0
    DefaultBrowserSettingEnabled = 0; PersonalizationReportingEnabled = 0; SyncDisabled = 1; BrowserSignin = 0
    ShowMicrosoftRewards = 0; EdgeCollectionsEnabled = 0; NewTabPageContentEnabled = 0; TabServicesEnabled = 0
}
foreach ($p in $policies.GetEnumerator()) { New-ItemProperty -Path $edge -Name $p.Key -Value $p.Value -PropertyType DWord -Force | Out-Null }

$chromeKey = 'HKLM:\SOFTWARE\Policies\Google\Chrome'
New-Item -Path $chromeKey -Force | Out-Null
foreach ($p in @{ DefaultBrowserSettingEnabled = 0; PromotionsEnabled = 0; BrowserSignin = 0; SyncDisabled = 1; PrivacySandboxPromptEnabled = 0 }.GetEnumerator()) {
    New-ItemProperty -Path $chromeKey -Name $p.Key -Value $p.Value -PropertyType DWord -Force | Out-Null
}
$chrome = 'C:\Program Files\Google\Chrome\Application\chrome.exe'
if (-not (Test-Path $chrome)) {
    $msi = Join-Path $env:TEMP 'chrome-enterprise.msi'
    Invoke-WebRequest 'https://dl.google.com/dl/chrome/install/googlechromestandaloneenterprise64.msi' -OutFile $msi -UseBasicParsing
    $p = Start-Process msiexec.exe -ArgumentList '/i', "`"$msi`"", '/qn', '/norestart' -Wait -PassThru
    if ($p.ExitCode -ne 0) { "RESULT FAIL Chrome install exit code $($p.ExitCode)"; return }
}
if (Test-Path $chrome) { 'RESULT OK browsers ready' } else { 'RESULT FAIL no Chrome' }
