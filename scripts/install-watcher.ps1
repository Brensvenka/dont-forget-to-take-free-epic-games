#Requires -Version 5.1
<#
.SYNOPSIS  Starts watch.ps1 hidden at every Windows sign-in (Startup-folder shortcut, no admin needed).
.PARAMETER Uninstall  Removes the shortcut and stops the running watcher.
#>
param([switch]$Uninstall)

$startup  = [Environment]::GetFolderPath('Startup')
$lnkPath  = Join-Path $startup 'EpicFreeGamesWatcher.lnk'
$watcher  = Join-Path $PSScriptRoot 'watch.ps1'
$psExe    = Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'

function Stop-Watcher {
    Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" |
        Where-Object { $_.CommandLine -like '*watch.ps1*' } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force }
}

if ($Uninstall) {
    Stop-Watcher
    Remove-Item $lnkPath -ErrorAction SilentlyContinue
    Write-Host 'Watcher removed.' -ForegroundColor Yellow
    return
}

$argLine = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$watcher`""
$shell = New-Object -ComObject WScript.Shell
$lnk = $shell.CreateShortcut($lnkPath)
$lnk.TargetPath       = $psExe
$lnk.Arguments        = $argLine
$lnk.WorkingDirectory = Split-Path -Parent $PSScriptRoot
$lnk.WindowStyle      = 7   # minimized
$lnk.Save()

Stop-Watcher
Start-Process $psExe -ArgumentList $argLine -WindowStyle Hidden
Write-Host "Watcher installed ($lnkPath) and started." -ForegroundColor Green
