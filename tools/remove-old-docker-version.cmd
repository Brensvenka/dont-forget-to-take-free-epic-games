<# : ---- batch part: relaunch as administrator, then run the PowerShell part below ----
@echo off
setlocal
set "SELF=%~f0"
net session >nul 2>&1
if errorlevel 1 (
    powershell -NoProfile -Command "Start-Process -FilePath $env:SELF -Verb RunAs"
    exit /b
)
powershell -NoProfile -ExecutionPolicy Bypass -Command "iex ((Get-Content -LiteralPath $env:SELF -Raw))"
echo.
pause
exit /b
: ---- PowerShell part ---- #>

# Removes the OLD Docker-based version of "Don't Forget to Take Free Epic Games" completely:
# watcher, startup entries, container, image, Docker Desktop, its WSL data, WSL itself
# (only if nothing else uses it) and the downloaded project folders.

$Host.UI.RawUI.WindowTitle = "Remove old Don't Forget to Take Free Epic Games"
$env:WSL_UTF8 = '1'   # make wsl.exe print readable text

function Step([string]$t) { Write-Host "`n>> $t" -ForegroundColor Cyan }
function Done([string]$t) { Write-Host "   $t" -ForegroundColor Green }
function Quiet([scriptblock]$b) {
    $prev = $ErrorActionPreference; $ErrorActionPreference = 'SilentlyContinue'
    try { & $b *> $null } catch { } finally { $ErrorActionPreference = $prev }
}

Write-Host "This removes the old Docker version of Don't Forget to Take Free Epic Games," -ForegroundColor Yellow
Write-Host "including Docker Desktop and WSL (WSL only if no other Linux is installed)." -ForegroundColor Yellow
if ((Read-Host 'Continue? (y/n)') -notmatch '^(y|e)') { return }

# ---- 1. watcher and startup entries -------------------------------------------
Step 'Link watcher and startup entries'
Get-CimInstance Win32_Process -Filter "Name='powershell.exe'" |
    Where-Object { $_.CommandLine -like '*watch.ps1*' } |
    ForEach-Object { Quiet { Stop-Process -Id $_.ProcessId -Force } }
Quiet { Remove-Item (Join-Path ([Environment]::GetFolderPath('Startup')) 'EpicFreeGamesWatcher.lnk') -Force }
Quiet { Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce' -Name 'DontForgetFreeEpicGamesSetup' }
Quiet { Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'Docker Desktop' }
Done 'done'

# ---- 2. container and image ---------------------------------------------------
Step 'Container and image'
$homes = @((Join-Path $env:ProgramFiles 'Docker\Docker'), (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop'))
$docker = $homes | ForEach-Object { Join-Path $_ 'resources\bin\docker.exe' } | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($docker) {
    Quiet { & $docker rm -f epic-free-games }
    $ids = & $docker images -q ghcr.io/claabs/epicgames-freegames-node 2>$null
    foreach ($id in $ids) { Quiet { & $docker rmi -f $id } }
}
Done 'done'

# ---- 3. Docker Desktop --------------------------------------------------------
Step 'Docker Desktop'
Get-Process 'Docker Desktop', 'com.docker.backend', 'com.docker.build', 'docker' -ErrorAction SilentlyContinue |
    ForEach-Object { Quiet { Stop-Process -Id $_.Id -Force } }
$uninstaller = $homes | ForEach-Object { Join-Path $_ 'Docker Desktop Installer.exe' } | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($uninstaller) {
    Write-Host '   uninstalling (this can take a minute)...'
    Start-Process -FilePath $uninstaller -ArgumentList 'uninstall' -Wait
} elseif (Get-Command winget -ErrorAction SilentlyContinue) {
    Quiet { winget uninstall --id Docker.DockerDesktop --silent }
}
Quiet { wsl --shutdown }
foreach ($d in 'docker-desktop', 'docker-desktop-data') { Quiet { wsl --unregister $d } }
$leftovers = @(
    (Join-Path $env:APPDATA 'Docker'), (Join-Path $env:APPDATA 'Docker Desktop'),
    (Join-Path $env:LOCALAPPDATA 'Docker'), (Join-Path $env:LOCALAPPDATA 'Programs\DockerDesktop'),
    (Join-Path $env:ProgramData 'DockerDesktop'), (Join-Path $env:ProgramFiles 'Docker'),
    (Join-Path $env:USERPROFILE '.docker')
)
foreach ($p in $leftovers) { if (Test-Path $p) { Quiet { Remove-Item $p -Recurse -Force } } }
Done 'Docker Desktop removed'

# ---- 4. WSL (only if nothing else uses it) -------------------------------------
Step 'WSL'
$others = @()
if (Get-Command wsl -ErrorAction SilentlyContinue) {
    $others = @(wsl --list --quiet 2>$null | ForEach-Object { ($_ -replace "`0", '').Trim() } |
        Where-Object { $_ -and $_ -notlike 'docker-desktop*' })
}
if ($others.Count -gt 0) {
    Write-Host "   kept: other Linux installs use it ($($others -join ', '))" -ForegroundColor Yellow
} else {
    Quiet { winget uninstall --id Microsoft.WSL --silent }
    Quiet { dism.exe /online /disable-feature /featurename:Microsoft-Windows-Subsystem-Linux /norestart }
    Quiet { dism.exe /online /disable-feature /featurename:VirtualMachinePlatform /norestart }
    Done 'WSL removed (finishes after a restart)'
}

# ---- 5. downloaded project folders ---------------------------------------------
Step 'Downloaded project folders'
$roots = @('Downloads', 'Desktop', 'Documents', 'projects') |
    ForEach-Object { Join-Path $env:USERPROFILE $_ } | Where-Object { Test-Path $_ }
$found = foreach ($r in $roots) {
    Get-ChildItem $r -Directory -Recurse -Depth 3 -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -like 'dont-forget-to-take-free-epic-games*' -or $_.Name -like 'epic-free-games-auto*' } |
        Where-Object { Test-Path (Join-Path $_.FullName 'docker-compose.yml') }
}
foreach ($f in $found) {
    $target = $f.FullName
    # ZIPs unpack into name-main\name-main: remove the outer folder too.
    if ($f.Parent -and $f.Parent.Name -like 'dont-forget-to-take-free-epic-games*') { $target = $f.Parent.FullName }
    # Never delete a git checkout (someone's working copy of the code): only remove
    # the old Docker files inside it.
    if (Test-Path (Join-Path $target '.git')) {
        foreach ($old in 'docker-compose.yml', 'setup.cmd', 'uninstall.cmd', 'scripts', 'config') {
            $p = Join-Path $target $old
            if (Test-Path $p) { Quiet { Remove-Item $p -Recurse -Force } }
        }
        Done "removed old Docker files from git folder $target (folder kept)"
        continue
    }
    Quiet { Remove-Item $target -Recurse -Force }
    Done "deleted $target"
}
$zips = foreach ($r in $roots) { Get-ChildItem $r -File -Filter 'dont-forget-to-take-free-epic-games*.zip' -ErrorAction SilentlyContinue }
foreach ($z in $zips) { Quiet { Remove-Item $z.FullName -Force }; Done "deleted $($z.FullName)" }
if (-not $found -and -not $zips) { Done 'none found' }

Write-Host "`nAll done." -ForegroundColor Green
if ((Read-Host 'Restart now to finish removing WSL? (y/n)') -match '^(y|e)') { Restart-Computer -Force }
