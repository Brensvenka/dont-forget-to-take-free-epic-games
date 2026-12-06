#Requires -Version 5.1
<#
.SYNOPSIS
    Follows the container log and opens every new login/checkout link in the default browser.
.DESCRIPTION
    Telegram strips localhost links, and the upstream tool hands the final checkout to a human.
    This watcher removes the copy-paste step: when a log line with a url appears, the link is
    opened in the browser and a tray notification is shown.

    The tray icon has a right-click menu: show logs, pause, stop, or stop and remove from startup.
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

# ---- single instance ----------------------------------------------------------
$created = $false
$mutex = New-Object System.Threading.Mutex($true, 'Local\DontForgetFreeEpicGamesWatcher', [ref]$created)
if (-not $created) { return }   # another watcher is already running

$root      = Split-Path -Parent $PSScriptRoot
$stateFile = Join-Path $root 'config\opened-links.txt'
$seen      = New-Object 'System.Collections.Generic.HashSet[string]'
if (Test-Path $stateFile) { Get-Content $stateFile | ForEach-Object { [void]$seen.Add($_) } }

Add-Type -AssemblyName System.Windows.Forms, System.Drawing

# ---- docker logs as a child process, read without blocking the UI --------------
$script:proc    = $null
$script:readers = @()
$script:paused  = $false
$script:retryAt = [DateTime]::MinValue

function Start-LogProcess {
    $docker = (Get-Command docker -ErrorAction SilentlyContinue).Source
    if (-not $docker) { return }
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName               = $docker
    $psi.Arguments              = "logs -f --tail 200 $Container"
    $psi.UseShellExecute        = $false
    $psi.CreateNoWindow         = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError  = $true
    $script:proc = [System.Diagnostics.Process]::Start($psi)
    $script:readers = @(
        @{ Stream = $script:proc.StandardOutput; Task = $script:proc.StandardOutput.ReadLineAsync() },
        @{ Stream = $script:proc.StandardError;  Task = $script:proc.StandardError.ReadLineAsync() }
    )
}

function Stop-LogProcess {
    if ($script:proc -and -not $script:proc.HasExited) { try { $script:proc.Kill() } catch {} }
    $script:proc = $null
    $script:readers = @()
}

function Invoke-Line([string]$text) {
    $url = Get-LinkFromLine $text
    if ($url -and $seen.Add($url)) {
        Add-Content -Path $stateFile -Value $url
        $kind = if ($url -like 'http://localhost*') { 'Epic login needed' } else { 'Free game ready: confirm the order' }
        Start-Process $url
        $tray.ShowBalloonTip(10000, 'Epic Free Games', $kind, [System.Windows.Forms.ToolTipIcon]::Info)
    }
}

# ---- tray icon and menu --------------------------------------------------------
$tray = New-Object System.Windows.Forms.NotifyIcon
$tray.Icon    = [System.Drawing.SystemIcons]::Information
$tray.Text    = "Don't Forget to Take Free Epic Games (watching)"
$tray.Visible = $true

$menu      = New-Object System.Windows.Forms.ContextMenuStrip
$title     = $menu.Items.Add("Don't Forget to Take Free Epic Games")
$title.Enabled = $false
[void]$menu.Items.Add('-')
$itemLogs  = $menu.Items.Add('Show logs')
$itemPause = $menu.Items.Add('Pause')
[void]$menu.Items.Add('-')
$itemStop  = $menu.Items.Add('Stop watcher (starts again at next sign-in)')
$itemRemove = $menu.Items.Add('Stop and remove from startup')
$tray.ContextMenuStrip = $menu

$itemLogs.add_Click({
    Start-Process powershell -ArgumentList "-NoExit -NoProfile -ExecutionPolicy Bypass -File `"$(Join-Path $PSScriptRoot 'status.ps1')`""
})
$itemPause.add_Click({
    $script:paused = -not $script:paused
    if ($script:paused) {
        Stop-LogProcess
        $itemPause.Text = 'Resume'
        $tray.Text = "Don't Forget to Take Free Epic Games (paused)"
    } else {
        $itemPause.Text = 'Pause'
        $tray.Text = "Don't Forget to Take Free Epic Games (watching)"
        $script:retryAt = [DateTime]::MinValue
    }
})
$itemStop.add_Click({ [System.Windows.Forms.Application]::Exit() })
$itemRemove.add_Click({
    $lnk = Join-Path ([Environment]::GetFolderPath('Startup')) 'EpicFreeGamesWatcher.lnk'
    Remove-Item $lnk -ErrorAction SilentlyContinue
    $tray.ShowBalloonTip(5000, 'Epic Free Games', 'Watcher removed from startup. Run install-watcher.ps1 to add it back.', [System.Windows.Forms.ToolTipIcon]::Info)
    Start-Sleep -Milliseconds 300
    [System.Windows.Forms.Application]::Exit()
})
$tray.add_DoubleClick({ $itemLogs.PerformClick() })

# ---- poll the log reader on the UI thread ---------------------------------------
$timer = New-Object System.Windows.Forms.Timer
$timer.Interval = 1000
$timer.add_Tick({
    if ($script:paused) { return }
    if (-not $script:proc) {
        if ((Get-Date) -ge $script:retryAt) {
            Start-LogProcess
            if (-not $script:proc) { $script:retryAt = (Get-Date).AddSeconds(30) }
        }
        return
    }
    foreach ($r in $script:readers) {
        while ($r.Task -and $r.Task.IsCompleted) {
            $text = $r.Task.Result
            if ($null -eq $text) { $r.Task = $null; break }   # stream closed
            Invoke-Line $text
            $r.Task = $r.Stream.ReadLineAsync()
        }
    }
    if ($script:proc.HasExited -and -not ($script:readers | Where-Object { $_.Task })) {
        # Docker or the container stopped; reattach in 30 s.
        Stop-LogProcess
        $script:retryAt = (Get-Date).AddSeconds(30)
    }
})
$timer.Start()

try {
    [System.Windows.Forms.Application]::Run()
}
finally {
    $timer.Stop()
    Stop-LogProcess
    $tray.Visible = $false
    $tray.Dispose()
    $mutex.ReleaseMutex()
}
