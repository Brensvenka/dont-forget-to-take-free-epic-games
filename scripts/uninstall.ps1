#Requires -Version 5.1
<#
.SYNOPSIS
    Removes everything setup installed: watcher, startup entries, container, image,
    and (if you say so) your saved settings and Epic session.
.DESCRIPTION
    Docker Desktop and WSL are left installed, because other programs may use them.
    Uninstall them from Windows Settings > Apps if you no longer need them.
.PARAMETER KeepConfig  Keep config\ (token, Epic session) without asking. Used by setup when upgrading.
.PARAMETER Yes         Do not ask for confirmation.
#>
param([switch]$KeepConfig, [switch]$Yes)

$root      = Split-Path -Parent $PSScriptRoot
$container = 'epic-free-games'
$image     = 'ghcr.io/claabs/epicgames-freegames-node'

function Write-Step([string]$text) { Write-Host "`n>> $text" -ForegroundColor Cyan }

function Invoke-Quiet([string]$exe, [string[]]$arguments) {
    # Windows PowerShell 5.1 can turn redirected stderr into errors; keep it non-fatal.
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { & $exe @arguments *> $null; return ($LASTEXITCODE -eq 0) }
    catch { return $false }
    finally { $ErrorActionPreference = $previous }
}

if (-not $Yes) {
    Write-Host "This removes Don't Forget to Take Free Epic Games from this computer." -ForegroundColor Yellow
    if ((Read-Host 'Continue? (y/n)') -notmatch '^(y|e)') { return }
}

# ---- 1. watcher -------------------------------------------------------------
Write-Step 'Link watcher'
Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" |
    Where-Object { $_.CommandLine -like '*watch.ps1*' } |
    ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
Remove-Item (Join-Path ([Environment]::GetFolderPath('Startup')) 'EpicFreeGamesWatcher.lnk') -ErrorAction SilentlyContinue
Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce' `
    -Name 'DontForgetFreeEpicGamesSetup' -ErrorAction SilentlyContinue
Write-Host 'Watcher stopped and removed from startup.' -ForegroundColor Green

# ---- 2. container and image -------------------------------------------------
Write-Step 'Container'
foreach ($h in @((Join-Path $env:ProgramFiles 'Docker\Docker'), (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop'))) {
    $bin = Join-Path $h 'resources\bin'
    if ((Test-Path $bin) -and ($env:Path -notlike "*$bin*")) { $env:Path += ";$bin" }
}
if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    Write-Host 'Docker is not installed; nothing to remove.'
} elseif (-not (Invoke-Quiet 'docker' @('info'))) {
    Write-Host 'Docker is not running. Start Docker Desktop and run uninstall again to remove the container.' -ForegroundColor Yellow
} else {
    [void](Invoke-Quiet 'docker' @('rm', '-f', $container))
    $images = docker images --format '{{.Repository}}:{{.Tag}}@{{.ID}}' 2>$null | Where-Object { $_ -like "$image*" }
    foreach ($i in $images) { [void](Invoke-Quiet 'docker' @('rmi', '-f', ($i -split '@')[1])) }
    Write-Host 'Container and image removed.' -ForegroundColor Green
}

# ---- 3. settings and Epic session -------------------------------------------
Write-Step 'Saved settings'
$config = Join-Path $root 'config'
$own = Get-ChildItem $config -Force -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -notin @('config.example.json', '.gitkeep') }
if (-not $own) {
    Write-Host 'Nothing saved.'
} elseif ($KeepConfig) {
    Write-Host 'Kept config\ (bot token, Epic session).'
} else {
    $answer = if ($Yes) { 'y' } else { Read-Host 'Delete config\ too? It holds your bot token and Epic session. (y/n)' }
    if ($answer -match '^(y|e)') {
        $own | Remove-Item -Recurse -Force
        Write-Host 'Settings and Epic session deleted.' -ForegroundColor Green
    } else {
        Write-Host 'Kept config\.'
    }
}

Write-Host "`nDone." -ForegroundColor Green
Write-Host 'Docker Desktop and WSL are still installed. Remove them from Settings > Apps if you do not need them.'
Write-Host 'You can delete this folder now.'
