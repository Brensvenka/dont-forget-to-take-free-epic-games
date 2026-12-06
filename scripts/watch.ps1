#Requires -Version 5.1
<#
.SYNOPSIS
    Follows the container log and opens every new login/checkout link in the default browser.
.DESCRIPTION
    Telegram strips localhost links, and the upstream tool hands the final checkout to a human.
    This watcher removes the copy-paste step: when a "Dispatching ... notification" line with a
    url appears, the link is opened in the browser and a tray balloon is shown.
    Already opened links are remembered in config\opened-links.txt (git-ignored), so restarts
    do not reopen old links.
.PARAMETER Container  Container name (default epic-free-games).
.PARAMETER Line       Parse a single log line and print the URL, then exit (for testing).
#>
param(
    [string]$Container = 'epic-free-games',
    [string]$Line
)

$urlPattern = '^\s*url:\s*"(?<url>https?://[^"]+)"'

function Get-LinkFromLine([string]$text) {
    if ($text -match $urlPattern) { return $Matches.url }
    return $null
}

if ($PSBoundParameters.ContainsKey('Line')) {
    Get-LinkFromLine $Line
    return
}

$root      = Split-Path -Parent $PSScriptRoot
$stateFile = Join-Path $root 'config\opened-links.txt'
$seen      = New-Object 'System.Collections.Generic.HashSet[string]'
if (Test-Path $stateFile) { Get-Content $stateFile | ForEach-Object { [void]$seen.Add($_) } }

Add-Type -AssemblyName System.Windows.Forms, System.Drawing
$tray = New-Object System.Windows.Forms.NotifyIcon
$tray.Icon    = [System.Drawing.SystemIcons]::Information
$tray.Text    = 'Epic Free Games watcher'
$tray.Visible = $true

function Show-Balloon([string]$title, [string]$body) {
    $tray.ShowBalloonTip(10000, $title, $body, [System.Windows.Forms.ToolTipIcon]::Info)
}

try {
    while ($true) {
        # docker logs -f exits when the container or Docker stops; loop and reattach.
        docker logs -f --tail 200 $Container 2>&1 | ForEach-Object {
            $text = "$_"
            $url  = Get-LinkFromLine $text
            if ($url -and $seen.Add($url)) {
                Add-Content -Path $stateFile -Value $url
                $kind = if ($url -like 'http://localhost*') { 'Epic girisi gerekli' } else { 'Bedava oyun hazir - siparisi onayla' }
                Start-Process $url
                Show-Balloon 'Epic Free Games' $kind
            }
        }
        Start-Sleep -Seconds 30
    }
}
finally {
    $tray.Dispose()
}
